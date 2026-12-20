namespace Drywall;

public record RoomCandidate(Pt[] Corners, int Support)
{
    public int[] Unconfirmed { get; init; } = [];
}

public static class RoomFinder
{
    // Cost of choosing, and of passing over, a wall line, a heavy single line
    // and a light line. An outline that passes over more than three wall lines
    // has left the room and is refused.
    static readonly double[] Choice = [0, 1, 1.5], Skip = [3, .3, .1];
    const double MaxCost = 9.5, Heavy = 1.5, Light = .4;
    // Cast parallel rays from the clicked point and record every ink line they
    // cross, not only the first. A line repeated at one position across many
    // rays is a candidate side. Walls are drawn as double lines or fills and
    // heavier than furniture, fixtures, dimension strings and labels, so the
    // outline is the combination of candidate sides, each covered by ink along
    // at least 60% of its length, that uses wall lines and passes over as few
    // wall lines as possible. Light lines are used only when no outline can be
    // made from heavy lines. The drawing scale is not known here, so every
    // threshold is in pixels of the rendered page.
    public static RoomCandidate Find(Raster image, Pt seed)
    {
        int w = image.Width, h = image.Height;
        int x = (int)(seed.X * w / 1000), y = (int)(seed.Y * h / (1000 * image.Ratio));
        int Sum(int u, int v)
        {
            int i = 4 * (v * w + u);
            return image.Pixels[i] + image.Pixels[i + 1] + image.Pixels[i + 2];
        }
        bool Dark(int u, int v) => Sum(u, v) < 510;
        Rules.Require(x > 0 && x < w - 1 && y > 0 && y < h - 1, "Click an empty part of the room.");
        if (Dark(x, y))
        {
            // A click on a hairline (dimension or grid line) moves to the clear pixel beside it.
            int reach = Math.Max(2, w / 1000);
            var clear = Enumerable.Range(1, reach).SelectMany(d => new[] { (x + d, y), (x - d, y), (x, y + d), (x, y - d) })
                .Where(p => p.Item1 > 0 && p.Item1 < w - 1 && p.Item2 > 0 && p.Item2 < h - 1 && !Dark(p.Item1, p.Item2)).Take(1).ToArray();
            Rules.Require(clear.Length == 1, "Click an empty part of the room.");
            (x, y) = clear[0];
        }
        // Ink is measured against the paper colour at the click, so tinted
        // rooms and grey wall fills are handled like black on white.
        int paper = Math.Max(Sum(x, y), 600);
        double Ink(int u, int v) => Math.Max(0, paper - Sum(u, v)) / 765.0;
        bool Mark(int u, int v) => Ink(u, v) > .2;
        int tolerance = Math.Max(2, w / 1500);
        int widest = Math.Max(8, w / 40);
        int pair = Math.Max(6, w / 200);
        // Heavy lines first; light lines only where the drawing has no heavy
        // lines near the click.
        var found = Choose(Heavy);
        if (found is not { } f0 || f0.Cost > MaxCost) found = Choose(Light);
        if (found is { } f1 && f1.Cost > MaxCost) found = null;
        Rules.Require(found != null, "No consistent rectangular boundary. Try a clear patch or trace manually.");
        var (l, r, t, b, k, _) = found!.Value;
        var (l2, r2, t2, b2) = (Face(false, l, 1, t, b), Face(false, r, -1, t, b), Face(true, t, 1, l, r), Face(true, b, -1, l, r));
        if (r2 - l2 >= 12 && b2 - t2 >= 12)
        {
            (l, r, t, b) = (l2, r2, t2, b2);
            k = Math.Min(Math.Min(Support(false, l, t, b), Support(false, r, t, b)), Math.Min(Support(true, t, l, r), Support(true, b, l, r)));
        }
        return Candidate((l, r, t, b, k));

        // Move a side to the face of its wall nearest the room: to a separate
        // face line just inside the chosen line (a window or a double wall), or
        // to the dark outline of a grey filled wall. A uniform stroke keeps its
        // centre.
        int Face(bool horizontal, int line, int inward, int from, int to)
        {
            int band = Math.Max(3, pair * 3 / 5);
            int size = horizontal ? h : w;
            (int Cover, double Ink) Profile(int at)
            {
                int covered = 0; double ink = 0;
                for (int i = 0; i < 100; i++)
                {
                    int along = from + (int)((to - from) * (i + .5) / 100);
                    double v = horizontal ? Ink(along, at) : Ink(at, along);
                    if (v > .2) covered++;
                    ink += v;
                }
                return (covered, ink / 100);
            }
            var cover = new int[2 * band + 1];
            var ink = new double[2 * band + 1];
            for (int o = -band; o <= band; o++)
            {
                int at = line - inward * o;
                if (at < 0 || at >= size) continue;
                (cover[o + band], ink[o + band]) = Profile(at);
            }
            int first = Array.FindIndex(cover, c => c >= 60);
            if (first < 0) return line;
            int last = first;
            while (last + 1 < cover.Length && cover[last + 1] >= 60) last++;
            int Position(int a, int c) => line - inward * ((a + c) / 2 - band);
            if (last < band) return Position(first, last);
            double peak = 0;
            for (int i = first; i <= last; i++) peak = Math.Max(peak, ink[i]);
            int edge = first;
            while (edge + 1 <= last && ink[edge + 1] >= peak / 2) edge++;
            if (edge >= last) return line;
            double rest = 0;
            for (int i = edge + 1; i <= last; i++) rest += ink[i];
            rest /= last - edge;
            return rest < peak / 2 && ink[first] >= peak / 2 ? Position(first, edge) : line;
        }

        RoomCandidate Candidate((int Left, int Right, int Top, int Bottom, int Support) r)
        {
            Pt PointAt(int u, int v) => new((u + .5) * 1000 / w, (v + .5) * 1000 * image.Ratio / h);
            return new([PointAt(r.Left, r.Top), PointAt(r.Right, r.Top), PointAt(r.Right, r.Bottom), PointAt(r.Left, r.Bottom)], r.Support);
        }

        // Ink lines crossed by one ray, in order of distance from the start:
        // centre, total ink weight (pixels of full black) and whether a second
        // line or a solid fill backs it within a wall thickness.
        List<(int Pos, double Weight, bool Wall)> Crossings(bool horizontal, int cross, int step, int limit)
        {
            var runs = new List<(int Start, int End, double Weight)>();
            int size = horizontal ? w : h;
            int pos = horizontal ? x : y;
            int end = Math.Clamp(pos + step * limit, 0, size - 1);
            while (pos != end)
            {
                int u = horizontal ? pos : cross, v = horizontal ? cross : pos;
                if (!Mark(u, v)) { pos += step; continue; }
                int start = pos;
                double weight = 0;
                while (pos != end && Mark(horizontal ? pos : cross, horizontal ? cross : pos))
                {
                    weight += Ink(horizontal ? pos : cross, horizontal ? cross : pos);
                    pos += step;
                }
                runs.Add((start, pos - step, weight));
                if (Math.Abs(pos - start) > widest) break;
            }
            var found = new List<(int, double, bool)>();
            for (int i = 0; i < runs.Count; i++)
            {
                var r = runs[i];
                int length = Math.Abs(r.End - r.Start) + 1;
                bool solid = length > widest || r.Weight >= 3.5;
                bool backed = i + 1 < runs.Count && Math.Abs(runs[i + 1].Start - r.End) <= pair && runs[i + 1].Weight >= Light;
                found.Add((length > widest ? r.Start : (r.Start + r.End) / 2, r.Weight, solid || backed));
            }
            return found;
        }

        // Positions where at least a quarter of the rays cross a line, nearest
        // first. Class 0 is a wall line (backed by a second face or a fill),
        // 1 a heavy single line, 2 a light line.
        List<(int Pos, int Kind)> Lines(bool horizontal, int step, double weight)
        {
            const int rays = 25;
            int limit = Math.Max(w, h);
            var hits = new List<(int Pos, int Ray, bool Wall, double Weight)>();
            int counted = 0;
            for (int k = 0; k < rays; k++)
            {
                int cross = (horizontal ? y : x) + (k - rays / 2) * Math.Max(1, w / 300);
                if (cross <= 0 || cross >= (horizontal ? h : w) - 1) continue;
                counted++;
                foreach (var c in Crossings(horizontal, cross, step, limit))
                    if (c.Weight >= weight) hits.Add((c.Pos, k, c.Wall, c.Weight));
            }
            int origin = horizontal ? x : y;
            var lines = new List<(int Pos, int Kind)>();
            foreach (var group in Cluster(hits.OrderBy(t => Math.Abs(t.Pos - origin)).ToList()))
            {
                int count = group.Select(t => t.Ray).Distinct().Count();
                if (count < Math.Max(4, counted / 4)) continue;
                int at = (int)Math.Round(group.Average(t => t.Pos));
                if ((step < 0 ? at >= origin : at <= origin) || lines.Any(l => l.Pos == at)) continue;
                int kind = group.Count(t => t.Wall) * 2 >= group.Count ? 0 : group.Average(t => t.Weight) >= 1.5 ? 1 : 2;
                lines.Add((at, kind));
            }
            return lines.OrderBy(l => Math.Abs(l.Pos - origin)).Take(10).ToList();
        }

        IEnumerable<List<(int Pos, int Ray, bool Wall, double Weight)>> Cluster(List<(int Pos, int Ray, bool Wall, double Weight)> hits)
        {
            var used = new bool[hits.Count];
            for (int i = 0; i < hits.Count; i++)
            {
                if (used[i]) continue;
                var group = new List<(int Pos, int Ray, bool Wall, double Weight)>();
                for (int j = i; j < hits.Count; j++)
                    if (!used[j] && Math.Abs(hits[j].Pos - hits[i].Pos) <= tolerance) { used[j] = true; group.Add(hits[j]); }
                yield return group;
            }
        }

        int Support(bool horizontal, int line, int from, int to)
        {
            int supported = 0;
            for (int i = 0; i < 100; i++)
            {
                int along = from + (int)((to - from) * (i + .5) / 100);
                for (int j = Math.Max(0, line - tolerance); j <= Math.Min((horizontal ? h : w) - 1, line + tolerance); j++)
                {
                    if (!(horizontal ? Mark(along, j) : Mark(j, along))) continue;
                    supported++;
                    break;
                }
            }
            return supported;
        }

        // Try the nearest few lines on each side together. A valid outline has
        // ink along at least 60% of every side. Prefer outlines whose sides are
        // wall lines (backed by a second face or a fill) and that do not pass
        // over a wall line, which would mean leaving the room. Lighter lines
        // passed over are furniture, fixtures, labels or dimension strings.
        (int Left, int Right, int Top, int Bottom, int Support, double Cost)? Choose(double weight)
        {
            var sides = new[] { Lines(true, -1, weight), Lines(true, 1, weight), Lines(false, -1, weight), Lines(false, 1, weight) };
            if (sides.Any(s => s.Count == 0)) return null;
            var cache = new Dictionary<(int, int, int, int), int>();
            int Cached(int side, int line, int from, int to)
            {
                if (!cache.TryGetValue((side, line, from, to), out int value))
                    cache[(side, line, from, to)] = value = Support(side >= 2, line, from, to);
                return value;
            }
            double Cost(int side, int index)
            {
                double cost = Choice[sides[side][index].Kind];
                for (int i = 0; i < index; i++) cost += Skip[sides[side][i].Kind];
                return cost;
            }
            (int, int, int, int, int, double)? best = null;
            double lowest = double.MaxValue;
            for (int a = 0; a < sides[0].Count; a++)
            for (int b = 0; b < sides[1].Count; b++)
            {
                int left = sides[0][a].Pos, right = sides[1][b].Pos;
                if (right - left < 12) continue;
                for (int c = 0; c < sides[2].Count; c++)
                for (int d = 0; d < sides[3].Count; d++)
                {
                    int top = sides[2][c].Pos, bottom = sides[3][d].Pos;
                    if (bottom - top < 12) continue;
                    double cost = Cost(0, a) + Cost(1, b) + Cost(2, c) + Cost(3, d);
                    if (cost >= lowest) continue;
                    int support = Math.Min(Math.Min(Cached(0, left, top, bottom), Cached(1, right, top, bottom)),
                        Math.Min(Cached(2, top, left, right), Cached(3, bottom, left, right)));
                    if (support < 60) continue;
                    lowest = cost;
                    best = (left, right, top, bottom, support, cost);
                }
            }
            return best;
        }
    }
}
