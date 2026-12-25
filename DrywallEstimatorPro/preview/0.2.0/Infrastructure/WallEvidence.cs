using System.Numerics;

namespace Drywall;

// Where a page has walls, for a known drawing scale. A wall is two ink lines a
// wall thickness apart, or a solid fill, running side by side: any two parallel
// strokes at least a foot long and 0.28 to 0.8 ft apart. Text, hatching, door
// swings, dimension lines and single furniture lines do not qualify. Thicker
// walls count for the sides of a room, and partitions drawn as one heavy line or
// a pale fill for what runs inside it. Positions along a line are kept every
// quarter foot, packed 64 to a word.
sealed partial class WallEvidence
{
    // Longer than the 5 ft of a tub or shower wall, the usual short walls inside a room.
    public const double LongInside = 5.5;
    // A room is closed by walls apart from its openings. Below this share of
    // the outline on walls it is doubtful however its sides look one by one.
    internal const double LeastShare = .7;
    // One stretch this long without a wall is taken for a door, in feet.
    const double Door = 3, ClosetDoor = 4.3;
    readonly int step, width, height, acrossWords, downWords;
    public double Foot { get; }
    // across[y] and down[x]: the quarter feet of that pixel row or column on a
    // wall face. The side pair adds the faces of walls about a foot thick, the
    // inner pair partitions drawn as one heavy line, the pale pair also those
    // drawn as a pale fill. Shading is pale too, so that is a reason to ask and
    // not to refuse an outline.
    readonly ulong[] across, down, acrossSide, downSide, acrossInner, downInner, acrossPale, downPale;
    readonly Dictionary<(bool, int, int, int), double> sides = [];

    public WallEvidence(Raster image, double foot, int paper)
    {
        Foot = foot;
        (width, height) = (image.Width, image.Height);
        step = Math.Max(1, (int)(foot / 4));
        acrossWords = (width / step >> 6) + 1;
        downWords = (height / step >> 6) + 1;
        var (rows, columns) = Strokes(image, paper - 153);
        (pixels, limit) = (image.Pixels, paper - 153);
        (acrossRepeat, downRepeat) = (Repeated(rows, height, acrossWords), Repeated(columns, width, downWords));
        across = Pair(rows, acrossRepeat, height, acrossWords);
        down = Pair(columns, downRepeat, width, downWords);
        acrossSide = Thick(rows, across, height, acrossWords);
        downSide = Thick(columns, down, width, downWords);
        acrossInner = (ulong[])across.Clone();
        downInner = (ulong[])down.Clone();
        // One stroke nearly two inches thick or more.
        int stroke = Math.Max(3, (int)Math.Ceiling(foot * .15)), wall = Math.Max(3, (int)Math.Ceiling(foot * .28));
        Solid(rows, acrossInner, height, acrossWords, stroke, wall);
        Solid(columns, downInner, width, downWords, stroke, wall);
        // A fill too pale to count as ink, no thicker than a wall: wider ones shade a floor or furniture.
        acrossPale = (ulong[])acrossInner.Clone();
        downPale = (ulong[])downInner.Clone();
        (rows, columns) = Strokes(image, paper - 60);
        Solid(rows, acrossPale, height, acrossWords, wall, (int)(foot * 1.35));
        Solid(columns, downPale, width, downWords, wall, (int)(foot * 1.35));
    }

    // Horizontal and vertical strokes at least a foot long, darker than a limit.
    (ulong[] Rows, ulong[] Columns) Strokes(Raster image, int limit)
    {
        var rows = new ulong[height * acrossWords];
        var columns = new ulong[width * downWords];
        int shortest = (int)Math.Max(6, Foot);
        var above = new int[width];
        var pixels = image.Pixels;
        for (int y = 0; y <= height; y++)
        {
            int start = -1;
            for (int x = 0; x <= width; x++)
            {
                int i = 4 * (y * width + x);
                bool mark = y < height && x < width && pixels[i] + pixels[i + 1] + pixels[i + 2] < limit;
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
        return (rows, columns);
    }

    void Set(ulong[] bits, int origin, int from, int to)
    {
        for (int c = (from + step - 1) / step; c * step < to; c++) bits[origin + (c >> 6)] |= 1UL << (c & 63);
    }

    ulong[] Pair(ulong[] ink, ulong[] repeat, int lines, int words)
    {
        var wall = new ulong[ink.Length];
        int near = Math.Max(3, (int)(Foot * .28)), far = Math.Max(near, (int)(Foot * .8));
        for (int line = 0; line < lines; line++)
        for (int d = near; d <= far && line + d < lines; d++)
        for (int i = 0; i < words; i++)
        {
            ulong both = ink[line * words + i] & ink[(line + d) * words + i];
            // Two neighbours in a row of equally spaced lines are tiles, boards or treads.
            if (both != 0) both &= ~(repeat[line * words + i] & repeat[(line + d) * words + i]);
            if (both == 0) continue;
            wall[line * words + i] |= both;
            wall[(line + d) * words + i] |= both;
        }
        return wall;
    }

    // Adds walls 0.8 to 1.35 ft thick drawn as two lines. Shelves, stair treads
    // and dimension strings are drawn that far apart too, so nothing may run
    // between the lines or repeat beyond them at the same distance, neither may
    // be a face of a thinner wall, and they keep company for three feet.
    ulong[] Thick(ulong[] ink, ulong[] walls, int lines, int words)
    {
        var all = (ulong[])walls.Clone();
        int thin = (int)(Foot * .8), wide = (int)(Foot * 1.35), least = Math.Max(1, (int)(3 * Foot / step));
        var pairs = new ulong[Math.Max(0, wide - thin)][];
        ulong Ink(int line, int i) => line < 0 || line >= lines ? 0 : ink[line * words + i];
        for (int line = 0; line < lines; line++)
        {
            for (int i = 0; i < words; i++)
            {
                ulong face = ink[line * words + i] & ~walls[line * words + i];
                for (int d = 3; d <= wide && line + d < lines && face != 0; d++)
                {
                    ulong other = ink[(line + d) * words + i];
                    if (other == 0) continue;
                    ulong both = face & other & ~walls[(line + d) * words + i];
                    face &= ~other;
                    if (d <= thin || both == 0) continue;
                    for (int e = -2; e <= 2; e++) both &= ~(Ink(line - d + e, i) | Ink(line + 2 * d + e, i));
                    if (both != 0) (pairs[d - thin - 1] ??= new ulong[words])[i] = both;
                }
            }
            for (int k = 0; k < pairs.Length; k++)
            {
                if (pairs[k] is not { } row) continue;
                pairs[k] = null!;
                int start = -1;
                for (int c = 0; c <= words * 64; c++)
                {
                    if (c < words * 64 && (row[c >> 6] >> (c & 63) & 1) != 0) { if (start < 0) start = c; continue; }
                    if (start >= 0 && c - start >= least)
                        for (int j = start; j < c; j++)
                        {
                            all[line * words + (j >> 6)] |= 1UL << (j & 63);
                            all[(line + thin + 1 + k) * words + (j >> 6)] |= 1UL << (j & 63);
                        }
                    start = -1;
                }
            }
        }
        return all;
    }

    // Adds solid bands between two thicknesses, in pixels.
    void Solid(ulong[] ink, ulong[] walls, int lines, int words, int thinnest, int thickest)
    {
        for (int i = 0; i < words; i++)
        for (int line = 0; line < lines; line++)
        {
            // Lines are taken where a band begins, so each band is measured once.
            ulong left = ink[line * words + i] & ~(line == 0 ? 0 : ink[(line - 1) * words + i]);
            for (int d = 1; left != 0; d++)
            {
                ulong on = line + d < lines ? ink[(line + d) * words + i] : 0, ends = left & ~on;
                if (ends != 0 && d >= thinnest && d <= thickest)
                    for (int j = 0; j < d; j++) walls[(line + j) * words + i] |= ends;
                left &= on;
                if (d > thickest) break;
            }
        }
    }

    // The longest wall inside a rectangle on one axis, in feet, with door
    // openings up to 4.3 ft closed.
    double Longest(bool horizontal, int from, int to, int first, int last)
    {
        var bits = horizontal ? acrossInner : downInner;
        int words = horizontal ? acrossWords : downWords;
        int inset = (int)Foot, c0 = (from + step - 1) / step, c1 = to / step, door = (int)(Foot * 4.3 / step);
        int span = 0;
        for (int line = first + inset; line <= last - inset; line++)
        {
            int start = -1, previous = -1, ink = 0;
            for (int c = c0; c <= c1; c++)
            {
                ulong rest = bits[line * words + (c >> 6)] >> (c & 63);
                if (rest == 0) { c |= 63; continue; }
                c += BitOperations.TrailingZeroCount(rest);
                if (c > c1) break;
                if (start < 0 || c - previous > door) { start = c; ink = 0; }
                previous = c;
                ink++;
                if (ink * 3 >= c - start + 1) span = Math.Max(span, c - start + 1);
            }
        }
        return span * step / Foot;
    }

    // A wall that crosses the rectangle from side to side divides it into rooms.
    public bool Crossed(int left, int right, int top, int bottom) =>
        Longest(true, left, right, top, bottom) * Foot >= (right - left) * .8 ||
        Longest(false, top, bottom, left, right) * Foot >= (bottom - top) * .8;

    // The longest unbroken wall inside an outline of any shape, in feet, at
    // least a foot from the sides running the same way.
    public double Inside(Pt[] corners)
    {
        double unit = width / 1000.0;
        int longest = 0;
        foreach (bool horizontal in new[] { true, false })
        {
            var bits = horizontal ? acrossPale : downPale;
            int words = horizontal ? acrossWords : downWords;
            // Along the lines in quarter feet, across them in pixels.
            var p = corners.Select(c => horizontal ? (Along: c.X * unit / step, Line: c.Y * unit) : (Along: c.Y * unit / step, Line: c.X * unit)).ToArray();
            var edges = p.Select((a, i) => (A: a, B: p[(i + 1) % p.Length])).ToArray();
            int first = Math.Max(0, (int)p.Min(c => c.Line)), last = Math.Min((horizontal ? height : width) - 1, (int)p.Max(c => c.Line));
            for (int line = first; line <= last; line++)
            {
                double at = line + .5;
                // The rim of a tub or the edge of a counter the outline was moved past is no wall.
                var rims = moved.Where(m => m.Horizontal == horizontal && line >= m.Low && line <= m.High).ToArray();
                var cuts = edges.Where(e => e.A.Line > at != e.B.Line > at)
                    .Select(e => e.A.Along + (at - e.A.Line) * (e.B.Along - e.A.Along) / (e.B.Line - e.A.Line)).Order().ToArray();
                var beside = edges.Where(e => Math.Abs(e.A.Along - e.B.Along) * step > Math.Abs(e.A.Line - e.B.Line)
                    && Math.Abs((e.A.Line + e.B.Line) / 2 - at) < Foot).ToArray();
                for (int k = 0; k + 1 < cuts.Length; k += 2)
                {
                    int run = 0;
                    for (int c = (int)Math.Ceiling(cuts[k]); c <= (int)cuts[k + 1]; c++)
                    {
                        bool wall = (bits[line * words + (c >> 6)] >> (c & 63) & 1) != 0
                            && !beside.Any(e => c + .5 >= Math.Min(e.A.Along, e.B.Along) && c + .5 <= Math.Max(e.A.Along, e.B.Along))
                            && !rims.Any(m => c * step >= m.From - step && c * step <= m.To + step);
                        run = wall ? run + 1 : 0;
                        longest = Math.Max(longest, run);
                    }
                }
            }
        }
        return longest * step / Foot;
    }

    // Quarter feet of one side, how many of them lie on a wall face and the longest run that does not.
    (int Total, int Walls, int Bare) Along(bool horizontal, int line, int from, int to, bool drawn = false)
    {
        var bits = horizontal ? acrossSide : downSide;
        int words = horizontal ? acrossWords : downWords;
        int band = (int)Math.Max(2, Foot * .2), total = 0, walls = 0, run = 0, bare = 0;
        int low = Math.Max(0, line - band), high = Math.Min((horizontal ? height : width) - 1, line + band);
        if (!drawn && (fronts.Contains((horizontal, line, from, to)) || ends.Contains((horizontal, line, from, to)))) return (1, 1, 0);
        for (int c = from / step + 1; c <= to / step - 1; c++)
        {
            total++;
            bool wall = false;
            for (int at = low; at <= high && !wall; at++) wall = (bits[at * words + (c >> 6)] >> (c & 63) & 1) != 0;
            if (wall) { walls++; run = 0; }
            else bare = Math.Max(bare, ++run);
        }
        return (total, walls, bare);
    }

    // Whether one point of a line lies on a wall face.
    public bool On(bool horizontal, int line, int at)
    {
        var bits = horizontal ? across : down;
        int words = horizontal ? acrossWords : downWords;
        for (int k = -1; k <= 1; k++) if (Bit(bits, words, line + k, at / step)) return true;
        return false;
    }

    // Share of one side that lies on a wall face.
    public double Side(bool horizontal, int line, int from, int to)
    {
        if (sides.TryGetValue((horizontal, line, from, to), out double share)) return share;
        var (total, walls, _) = Along(horizontal, line, from, to);
        return sides[(horizontal, line, from, to)] = total == 0 ? 0 : (double)walls / total;
    }

    // Whether a side follows a wall apart from one door: of what the door
    // leaves, no more than the given share may be without a wall.
    bool Follows(bool horizontal, int line, int from, int to, double open, double widest = Door)
    {
        var (total, walls, bare) = Along(horizontal, line, from, to);
        double quarter = step / Foot, door = Math.Min(bare * quarter, widest);
        double rest = total * quarter - door;
        return walls > total * .1 && (rest < 1 || (total - walls) * quarter - door <= rest * open);
    }

    // A corner of a rectangle walled off from the rest: a closet, a bathroom or
    // the missing corner of an L-shaped room. Returns where its two walls meet,
    // on the faces towards the room, or null. (x0, y0) is that corner of the
    // rectangle, (x1, y1) the opposite one and (u, v) the click, which stays
    // outside. Under 10 sq ft it is a duct, a shower or an appliance.
    public (int X, int Y)? Corner(int x0, int y0, int x1, int y1, int u, int v)
    {
        var columns = Attached(false, y0, y1, x0, x1);
        var rows = Attached(true, x0, x1, y0, y1);
        (int X, int Y)? best = null;
        double largest = 10 * Foot * Foot;
        foreach (int x in columns)
        foreach (int y in rows)
        {
            bool within = Math.Abs(u - x0) < Math.Abs(x - x0) + Foot / 2 && Math.Abs(v - y0) < Math.Abs(y - y0) + Foot / 2;
            double area = Math.Abs((double)(x - x0) * (y - y0));
            if (within || area <= largest) continue;
            // One of its two walls may have the door.
            bool Closed(double upright, double level) => Follows(false, x, Math.Min(y0, y), Math.Max(y0, y), .25, upright)
                && Follows(true, y, Math.Min(x0, x), Math.Max(x0, x), .25, level);
            if (!Closed(0, ClosetDoor) && !Closed(ClosetDoor, 0)) continue;
            largest = area;
            best = (x, y);
        }
        return best;
    }

    // Wall faces that start at one side of a rectangle and run into it, at least
    // two feet from the side beside them and 2.5 ft from the one opposite. Of a
    // stroke or fill only the last line, the one towards the room, is given.
    List<int> Attached(bool horizontal, int edge, int opposite, int near, int far)
    {
        var bits = horizontal ? across : down;
        int words = horizontal ? acrossWords : downWords;
        int inward = Math.Sign(opposite - edge), turn = Math.Sign(far - near), last = Math.Abs(far - near) - (int)(Foot * 2.5);
        var found = new List<int>();
        for (int d = (int)(Foot * 2); d <= last; d++)
        {
            int line = near + turn * d;
            for (int k = 1; k <= 5; k++)
            {
                int c = edge / step + inward * k;
                if (c < 0 || c >= words * 64 || (bits[line * words + (c >> 6)] >> (c & 63) & 1) == 0) continue;
                if (found.Count > 0 && found[^1] == line - turn) found[^1] = line; else found.Add(line);
                break;
            }
        }
        return found;
    }

    // Share of a whole outline, by length, that lies on wall faces.
    public double Share(Pt[] corners)
    {
        double on = 0, total = 0;
        for (int i = 0; i < corners.Length; i++)
        {
            if (Place(corners, i) is not { } e) continue;
            double length = corners[i].Distance(corners[(i + 1) % corners.Length]);
            on += length * Side(e.Horizontal, e.Line, e.From, e.To);
            total += length;
        }
        return total == 0 ? 0 : on / total;
    }

    // Percent of the least supported side that lies on wall faces, closet doors left out.
    public int Weakest(Pt[] corners) => (int)(100 * Enumerable.Range(0, corners.Length)
        .Min(i => Place(corners, i) is { } e && Along(e.Horizontal, e.Line, e.From, e.To, true) is { Total: > 0 } side ? (double)side.Walls / side.Total : 1));

    // One side in pixels. Walls are only looked up across and down the page, so a slanted side has no place here.
    (bool Horizontal, int Line, int From, int To)? Place(Pt[] corners, int i)
    {
        double unit = width / 1000.0;
        var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
        double dx = Math.Abs(a.X - b.X), dy = Math.Abs(a.Y - b.Y);
        if (Math.Min(dx, dy) > .1 * Math.Max(dx, dy)) return null;
        var (at, from, to) = dy < dx ? ((a.Y + b.Y) / 2, a.X, b.X) : ((a.X + b.X) / 2, a.Y, b.Y);
        return (dy < dx, (int)(at * unit), (int)(Math.Min(from, to) * unit), (int)(Math.Max(from, to) * unit));
    }

    internal const string Orange = "The edges in orange do not follow a wall. Check them against the plan.";
    // Flag sides that mostly do not follow a wall, and walls left inside the outline.
    public RoomCandidate Check(RoomCandidate room)
    {
        var corners = room.Corners;
        double unit = width / 1000.0;
        var weak = Enumerable.Range(0, corners.Length)
            .Where(i => corners[i].Distance(corners[(i + 1) % corners.Length]) * unit >= Foot * 2
                && Place(corners, i) is { } e && !Follows(e.Horizontal, e.Line, e.From, e.To, .4)).ToArray();
        var notes = new List<string>();
        if (weak.Length > 0) notes.Add(Orange);
        else if (Share(corners) < LeastShare) notes.Add($"Only {100 * Share(corners):N0}% of this outline follows walls. Check every edge.");
        double inside = Inside(corners);
        if (inside >= LongInside) notes.Add($"A wall about {inside:N0} ft long runs inside this outline. It may cover more than one room.");
        return room with { Unconfirmed = weak, Warning = notes.Count == 0 ? null : string.Join(" ", notes) };
    }
}
