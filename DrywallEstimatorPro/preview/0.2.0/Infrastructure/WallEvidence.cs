using System.Numerics;

namespace Drywall;

// Where a page has walls, for a known drawing scale. A wall is two ink lines a
// wall thickness apart, or a solid fill, running side by side: any two parallel
// strokes at least a foot long and 0.28 to 0.8 ft apart. Text, hatching, door
// swings, dimension lines and single furniture lines do not qualify. Positions
// along a line are kept every quarter foot, packed 64 to a word.
sealed class WallEvidence
{
    readonly int step, width, height, acrossWords, downWords;
    readonly double foot;
    // across[y] and down[x]: the quarter feet of that pixel row or column on a wall face.
    readonly ulong[] across, down;
    readonly Dictionary<(bool, int, int, int), double> sides = [];

    public WallEvidence(Raster image, double foot, int paper)
    {
        this.foot = foot;
        (width, height) = (image.Width, image.Height);
        step = Math.Max(1, (int)(foot / 4));
        acrossWords = (width / step >> 6) + 1;
        downWords = (height / step >> 6) + 1;
        var rows = new ulong[height * acrossWords];
        var columns = new ulong[width * downWords];
        int shortest = (int)Math.Max(6, foot);
        var above = new int[width];
        var pixels = image.Pixels;
        for (int y = 0; y <= height; y++)
        {
            int start = -1;
            for (int x = 0; x <= width; x++)
            {
                int i = 4 * (y * width + x);
                bool mark = y < height && x < width && paper - pixels[i] - pixels[i + 1] - pixels[i + 2] > 153;
                if (mark && start < 0) start = x;
                if (!mark && start >= 0)
                {
                    if (x - start >= shortest) Set(rows, y * acrossWords, start, x);
                    start = -1;
                }
                if (x == width) continue;
                if (mark) { above[x]++; continue; }
                if (above[x] >= shortest) Set(columns, x * downWords, y - above[x], y);
                above[x] = 0;
            }
        }
        across = Pair(rows, height, acrossWords);
        down = Pair(columns, width, downWords);
    }

    void Set(ulong[] bits, int origin, int from, int to)
    {
        for (int c = (from + step - 1) / step; c * step < to; c++) bits[origin + (c >> 6)] |= 1UL << (c & 63);
    }

    ulong[] Pair(ulong[] ink, int lines, int words)
    {
        var wall = new ulong[ink.Length];
        int near = Math.Max(3, (int)(foot * .28)), far = Math.Max(near, (int)(foot * .8));
        for (int line = 0; line < lines; line++)
        for (int d = near; d <= far && line + d < lines; d++)
        for (int i = 0; i < words; i++)
        {
            ulong both = ink[line * words + i] & ink[(line + d) * words + i];
            if (both == 0) continue;
            wall[line * words + i] |= both;
            wall[(line + d) * words + i] |= both;
        }
        return wall;
    }

    // The longest wall inside a rectangle on one axis, in feet, with door
    // openings up to 4.3 ft closed, and its longest unbroken stretch.
    (double Span, double Solid) Longest(bool horizontal, int from, int to, int first, int last)
    {
        var bits = horizontal ? across : down;
        int words = horizontal ? acrossWords : downWords;
        int inset = (int)foot, c0 = (from + step - 1) / step, c1 = to / step, door = (int)(foot * 4.3 / step);
        int span = 0, solid = 0;
        for (int line = first + inset; line <= last - inset; line++)
        {
            int start = -1, previous = -1, ink = 0, run = 0;
            for (int c = c0; c <= c1; c++)
            {
                ulong rest = bits[line * words + (c >> 6)] >> (c & 63);
                if (rest == 0) { c |= 63; continue; }
                c += BitOperations.TrailingZeroCount(rest);
                if (c > c1) break;
                if (start < 0 || c - previous > door) { start = c; ink = 0; }
                run = c == previous + 1 ? run + 1 : 1;
                previous = c;
                ink++;
                solid = Math.Max(solid, run);
                if (ink * 3 >= c - start + 1) span = Math.Max(span, c - start + 1);
            }
        }
        return (span * step / foot, solid * step / foot);
    }

    // A wall that crosses the rectangle from side to side divides it into rooms.
    public bool Crossed(int left, int right, int top, int bottom) =>
        Longest(true, left, right, top, bottom).Span * foot >= (right - left) * .8 ||
        Longest(false, top, bottom, left, right).Span * foot >= (bottom - top) * .8;

    // Share of one side that lies on a wall face.
    public double Side(bool horizontal, int line, int from, int to)
    {
        if (sides.TryGetValue((horizontal, line, from, to), out double share)) return share;
        var bits = horizontal ? across : down;
        int words = horizontal ? acrossWords : downWords;
        int band = (int)Math.Max(2, foot * .2), total = 0, hits = 0;
        int low = Math.Max(0, line - band), high = Math.Min((horizontal ? height : width) - 1, line + band);
        for (int c = from / step + 1; c <= to / step - 1; c++)
        {
            total++;
            for (int at = low; at <= high; at++)
                if ((bits[at * words + (c >> 6)] >> (c & 63) & 1) != 0) { hits++; break; }
        }
        return sides[(horizontal, line, from, to)] = total == 0 ? 0 : (double)hits / total;
    }

    // Share of a whole outline, by length, that lies on wall faces.
    public double Share(Pt[] corners)
    {
        double on = 0, total = 0;
        for (int i = 0; i < corners.Length; i++)
        {
            double length = corners[i].Distance(corners[(i + 1) % corners.Length]);
            on += length * Edge(corners, i);
            total += length;
        }
        return on / total;
    }

    // Percent of the least supported side that lies on wall faces.
    public int Weakest(Pt[] corners) => (int)(100 * Enumerable.Range(0, corners.Length).Min(i => Edge(corners, i)));

    double Edge(Pt[] corners, int i)
    {
        double unit = width / 1000.0;
        var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
        bool horizontal = Math.Abs(a.Y - b.Y) < Math.Abs(a.X - b.X);
        var (at, from, to) = horizontal ? ((a.Y + b.Y) / 2, a.X, b.X) : ((a.X + b.X) / 2, a.Y, b.Y);
        return Side(horizontal, (int)(at * unit), (int)(Math.Min(from, to) * unit), (int)(Math.Max(from, to) * unit));
    }

    // Flag sides that mostly do not follow a wall, and walls left inside a rectangle.
    public RoomCandidate Check(RoomCandidate room)
    {
        var corners = room.Corners;
        double unit = width / 1000.0;
        var weak = Enumerable.Range(0, corners.Length)
            .Where(i => corners[i].Distance(corners[(i + 1) % corners.Length]) * unit >= foot * 2 && Edge(corners, i) < .5).ToArray();
        var notes = new List<string>();
        if (weak.Length > 0) notes.Add("The edges in orange do not follow a wall. Check them against the plan.");
        if (corners.Length == 4)
        {
            int left = (int)(corners.Min(p => p.X) * unit), right = (int)(corners.Max(p => p.X) * unit);
            int top = (int)(corners.Min(p => p.Y) * unit), bottom = (int)(corners.Max(p => p.Y) * unit);
            double inside = Math.Max(Longest(true, left, right, top, bottom).Solid, Longest(false, top, bottom, left, right).Solid);
            if (inside >= 5) notes.Add($"A wall about {inside:N0} ft long runs inside this outline. It may cover more than one room.");
        }
        return room with { Unconfirmed = weak, Warning = notes.Count == 0 ? null : string.Join(" ", notes) };
    }
}
