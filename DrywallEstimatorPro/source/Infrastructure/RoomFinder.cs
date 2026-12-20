namespace Drywall;

public record RoomCandidate(Pt[] Corners, int Support)
{
    public int[] Unconfirmed { get; init; } = [];
}

public static class RoomFinder
{
    // Cast parallel rays from a clear interior patch. Prefer a repeated boundary
    // over isolated text, then check the full length of all four proposed sides.
    public static RoomCandidate Find(Raster image, Pt seed)
    {
        int w = image.Width, h = image.Height;
        int x = (int)(seed.X * w / 1000), y = (int)(seed.Y * h / (1000 * image.Ratio));
        bool Dark(int u, int v)
        {
            int i = 4 * (v * w + u);
            return image.Pixels[i] + image.Pixels[i + 1] + image.Pixels[i + 2] < 510;
        }
        Rules.Require(x > 0 && x < w - 1 && y > 0 && y < h - 1 && !Dark(x, y), "Click an empty part of the room.");
        int tolerance = Math.Max(2, w / 1500);
        int Edge(bool horizontal, int step)
        {
            var hits = new List<int>();
            for (int k = -8; k <= 8; k++)
            {
                int cross = (horizontal ? y : x) + k * Math.Max(1, w / 180);
                if (cross < 0 || cross >= (horizontal ? h : w)) continue;
                bool Ink(int pos) => horizontal ? Dark(pos, cross) : Dark(cross, pos);
                int limit = horizontal ? w : h;
                int pos = horizontal ? x : y;
                if (Ink(pos)) continue;
                while (pos >= 0 && pos < limit && !Ink(pos)) pos += step;
                if (pos < 0 || pos >= limit) continue;
                int start = pos;
                while (pos >= 0 && pos < limit && Ink(pos)) pos += step;
                if (Math.Abs(pos - start) <= Math.Max(8, w / 40))
                    hits.Add((start + pos - step) / 2);
            }
            var best = hits.Select(a => hits.Where(b => Math.Abs(a - b) <= tolerance).ToArray())
                .OrderByDescending(group => group.Length).FirstOrDefault();
            Rules.Require(best is { Length: >= 5 }, "No consistent rectangular boundary. Try a clear patch or trace manually.");
            return (int)Math.Round(best!.Average());
        }
        int left = Edge(true, -1), right = Edge(true, 1), top = Edge(false, -1), bottom = Edge(false, 1);
        Rules.Require(right - left >= 12 && bottom - top >= 12, "Boundary too small. Trace manually.");
        int Support(bool horizontal, int line, int from, int to)
        {
            int supported = 0;
            for (int i = 0; i < 100; i++)
            {
                int along = from + (int)((to - from) * (i + .5) / 100);
                for (int j = Math.Max(0, line - tolerance); j <= Math.Min((horizontal ? h : w) - 1, line + tolerance); j++)
                {
                    if (!(horizontal ? Dark(along, j) : Dark(j, along))) continue;
                    supported++;
                    break;
                }
            }
            return supported;
        }
        int support = new[] { Support(true, top, left, right), Support(true, bottom, left, right),
            Support(false, left, top, bottom), Support(false, right, top, bottom) }.Min();
        Rules.Require(support >= 60, "One or more edges are unclear. Try another location or trace manually.");
        Pt PointAt(int u, int v) => new((u + .5) * 1000 / w, (v + .5) * 1000 * image.Ratio / h);
        return new([PointAt(left, top), PointAt(right, top), PointAt(right, bottom), PointAt(left, bottom)], support);
    }
}
