namespace Drywall;

public static class GuidedRoom
{
    public static Pt[] Resize(Pt[] box, Calibration scale, decimal first, decimal second, double ratio)
    {
        Rules.Require(box.Length == 4 && first > 0 && second > 0, "Enter both printed dimensions or leave both blank.");
        var a = box[0];
        double dx = (double)((box[1].X == a.X ? second : first) / scale.Factor) * Math.Sign(box[2].X - a.X);
        double dy = (double)((box[1].X == a.X ? first : second) / scale.Factor) * Math.Sign(box[2].Y - a.Y);
        var result = box.Select(p => new Pt(p.X == a.X ? a.X : a.X + dx, p.Y == a.Y ? a.Y : a.Y + dy)).ToArray();
        Rules.Require(result.All(p => p.Y <= 1000 * ratio), "Revised outline extends outside the page.");
        Geometry.Measure(result, true, scale);
        return result;
    }

    // Search parallel to each sketched edge in a calibrated four-inch band.
    // For solid wall fills use the room-facing edge of the strongest run.
    public static RoomCandidate Fit(Raster image, Pt[] sketch, Calibration scale, Pt[]? vertices = null)
    {
        int count = sketch.Length;
        Rules.Require(count is >= 4 and <= 100 && count % 2 == 0, "Mark every right-angle corner once (4 to 100 points).");
        Geometry.Measure(sketch, true, scale);
        var points = sketch.Select(p => new Pt(p.X * image.Width / 1000,
            p.Y * image.Height / (1000 * image.Ratio))).ToArray();
        double signed = 0;
        var horizontal = new bool[count];
        for (int i = 0; i < count; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % count];
            signed += a.X * b.Y - a.Y * b.X;
            double dx = Math.Abs(b.X - a.X), dy = Math.Abs(b.Y - a.Y);
            Rules.Require(Math.Max(dx, dy) >= 12 && Math.Min(dx, dy) <= .25 * Math.Max(dx, dy),
                "Use horizontal and vertical walls. Zoom in and mark each turn accurately.");
            horizontal[i] = dx > dy;
        }
        int radius = (int)Math.Clamp(image.Width / (3000.0 * (double)scale.Factor), 2, 80);
        var positions = new double[count];
        var weak = new List<int>();
        int weakest = 100;
        for (int i = 0; i < count; i++)
        {
            bool row = horizontal[i];
            Rules.Require(row != horizontal[(i + 1) % count], "Mark only corners where the wall changes direction.");
            var a = points[i];
            var b = points[(i + 1) % count];
            double start = row ? a.X : a.Y, end = row ? b.X : b.Y;
            int inward = Math.Sign(signed) * Math.Sign(end - start) * (row ? 1 : -1);
            int centre = (int)Math.Floor(row ? (a.Y + b.Y) / 2 : (a.X + b.X) / 2);
            int Support(int line)
            {
                if (line < 0 || line >= (row ? image.Height : image.Width)) return 0;
                int hits = 0;
                for (int j = 0; j < 100; j++)
                {
                    int along = (int)(start + (end - start) * (.04 + .92 * (j + .5) / 100));
                    if (along < 0 || along >= (row ? image.Width : image.Height)) continue;
                    int offset = 4 * (row ? line * image.Width + along : along * image.Width + line);
                    var pixels = image.Pixels;
                    if (pixels[offset] + pixels[offset + 1] + pixels[offset + 2] < 510) hits++;
                }
                return hits;
            }
            int best = centre, score = 0;
            foreach (int line in Enumerable.Range(centre - radius, radius * 2 + 1))
            {
                int hits = Support(line);
                if (hits - Math.Abs(line - centre) * .5 > score - Math.Abs(best - centre) * .5)
                {
                    best = line;
                    score = hits;
                }
            }
            if (score < 60) weak.Add(i);
            if (score < 40)
            {
                Rules.Require(weak.Count <= count / 2, "Too few clear walls. Adjust the sketch or trace manually.");
                positions[i] = row ? (a.Y + b.Y) / 2 : (a.X + b.X) / 2;
                weakest = Math.Min(weakest, score);
                continue;
            }
            int lo = best, hi = best;
            while (lo > centre - radius && Support(lo - 1) >= score * .75) lo--;
            while (hi < centre + radius && Support(hi + 1) >= score * .75) hi++;
            Rules.Require(lo != centre - radius || hi != centre + radius, $"Edge {i + 1} is inside a solid fill. Click closer to the room.");
            double thickness = (hi - lo + 1) * 1000.0 * (double)scale.Factor / image.Width;
            double face = thickness <= 2.0 / 12 ? (lo + hi + 1) / 2.0 : inward > 0 ? hi + 1 : lo;
            positions[i] = face;
            // Use a vector coordinate only when both ends support the same line.
            if (vertices is { Length: > 0 })
            {
                double Cross(Pt p) => row ? p.Y * image.Height / (1000 * image.Ratio) : p.X * image.Width / 1000;
                double Along(Pt p) => row ? p.X * image.Width / 1000 : p.Y * image.Height / (1000 * image.Ratio);
                var candidates = vertices.Where(p => Math.Abs(Cross(p) - face) <= 3 &&
                    (Math.Abs(Along(p) - start) <= radius || Math.Abs(Along(p) - end) <= radius));
                var pair = candidates.GroupBy(Cross).Where(g => g.Any(p => Math.Abs(Along(p) - start) <= radius)
                    && g.Any(p => Math.Abs(Along(p) - end) <= radius))
                    .OrderBy(g => Math.Abs(g.Key - face)).FirstOrDefault();
                if (pair != null) positions[i] = pair.Key;
            }
            weakest = Math.Min(weakest, score);
        }
        var corners = new Pt[count];
        for (int i = 0; i < count; i++)
        {
            int previous = (i + count - 1) % count;
            double x = positions[horizontal[i] ? previous : i];
            double y = positions[horizontal[i] ? i : previous];
            corners[i] = new Pt(x * 1000 / image.Width, y * 1000 * image.Ratio / image.Height);
            var next = points[(i + 1) % count];
            double original = horizontal[i] ? next.X - points[i].X : next.Y - points[i].Y;
            Rules.Require(Math.Sign(original) == Math.Sign(positions[(i + 1) % count] - positions[previous]),
                "A short edge collapsed. Zoom in or trace manually.");
        }
        Geometry.Measure(corners, true, scale);
        Rules.Require(weak.Count <= count / 2, "Too few clear walls. Adjust the sketch or trace manually.");
        return new(corners, weakest) { Unconfirmed = weak.ToArray() };
    }
}
