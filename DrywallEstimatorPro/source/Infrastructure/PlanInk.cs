namespace Drywall;

// Ink that lies over a plan and is no part of the building: dimension lines
// and coloured mark-ups. Both cross rooms as long straight lines and would be
// taken for walls.
public sealed class PlanInk
{
    // A line beside a printed size: its strokes and the places along it where ticks, arrowheads or dots stand.
    sealed record Line(List<Seg> Strokes, double[] Marks);
    // A printed size in feet, where along the lines it stands, and the lines beside it, the nearest first.
    sealed record Size(double Feet, double At, List<Line> Lines);
    readonly List<Size> upright, level;

    // Strokes and words of one page. The scale is not needed yet, so this can be kept for the page.
    public PlanInk(IReadOnlyList<Seg> strokes, IReadOnlyList<TextPiece> words) =>
        // Level lines are read from the page turned on its side.
        (upright, level) = (Sizes(strokes, words), Sizes(strokes.Select(s => s with { A = Turn(s.A), B = Turn(s.B) }).ToList(),
            words.Select(w => w with { At = Turn(w.At), W = w.H, H = w.W }).ToList()));

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Blueprint, Dictionary<int, PlanInk?>> pages = [];

    // The lines of a page with its sizes, read once, or null where they cannot be read.
    // Rooms are then found with every line on the page.
    public static PlanInk? Of(Blueprint? plan, int page)
    {
        if (plan == null) return null;
        var known = pages.GetOrCreateValue(plan);
        lock (known)
        {
            if (known.TryGetValue(page, out var ink)) return ink;
            try { ink = new(plan.Strokes(page).Strokes, plan.Pieces(page).Lines); }
            catch (ArgumentException) { /* No such page. */ }
            return known[page] = ink;
        }
    }

    static Pt Turn(Pt p) => new(p.Y, p.X);

    static List<Size> Sizes(IReadOnlyList<Seg> strokes, IReadOnlyList<TextPiece> words)
    {
        var lines = strokes.Where(s => Math.Abs(s.Dy) >= 2 && Math.Abs(s.Dx) <= .02 * Math.Abs(s.Dy)).ToLookup(s => (int)Math.Floor(s.Mid.X));
        var slanted = strokes.Where(s => s.Length is >= .25 and <= 12 && Math.Min(Math.Abs(s.Dx), Math.Abs(s.Dy)) > .2 * s.Length).ToList();
        // A tick is centred on its line, an arrowhead and a tick drawn as two halves end on it.
        var marks = slanted.SelectMany(s => new[] { s.Mid, s.A, s.B }).ToLookup(p => (int)Math.Floor(p.X));
        var sizes = new List<Size>();
        foreach (var w in words)
        {
            if (w.H <= w.W || Dimensions.Length(w.Text) is not { } feet) continue;
            double reach = 3 * Math.Max(w.Size, .8) + w.W / 2;
            var beside = Enumerable.Range((int)Math.Floor(w.At.X - reach), 2 * (int)Math.Ceiling(reach) + 1).SelectMany(k => lines[k])
                .Where(s => Math.Abs(s.Mid.X - w.At.X) <= reach).ToLookup(s => (int)Math.Round(s.Mid.X * 5));
            var near = beside.Select(g => g.Key / 5.0).OrderBy(x => Math.Abs(x - w.At.X)).Select(x => new Line([.. beside[(int)Math.Round(x * 5)]],
                [.. Enumerable.Range((int)Math.Floor(x) - 1, 3).SelectMany(k => marks[k]).Where(p => Math.Abs(p.X - x) <= .25).Select(p => p.Y).Distinct()])).Where(l => l.Marks.Length > 1).ToList();
            if (near.Count > 0) sizes.Add(new((double)feet, w.At.Y, near));
        }
        return sizes;
    }

    // The strokes that are dimension lines at a scale in page units per foot: two
    // marks on them stand as far apart as the size printed between them says.
    public List<Seg> DimensionLines(double foot)
    {
        var found = new HashSet<Seg>();
        foreach (var (sizes, turned) in new[] { (upright, false), (level, true) })
        foreach (var size in sizes)
        {
            // An inch or two percent off is rounding.
            double span = size.Feet * foot, slack = Math.Max(foot / 12, .02 * span);
            foreach (var line in size.Lines)
            {
                (double From, double To)? between = null;
                foreach (double from in line.Marks.Where(m => m < size.At && m > size.At - span - slack))
                foreach (double to in line.Marks)
                    if (to > size.At && Math.Abs(to - from - span) <= slack) between = (from, to);
                if (between is not { } ends) continue;
                double Shared(Seg s) => Math.Min(Math.Max(s.A.Y, s.B.Y), ends.To) - Math.Max(Math.Min(s.A.Y, s.B.Y), ends.From);
                var strokes = line.Strokes.Where(s => Shared(s) >= 1).ToList();
                // The line may be broken off for the size. The box around the size is not the line.
                if (strokes.Count == 0 || strokes.Max(s => Math.Max(s.A.Y, s.B.Y)) - ends.To < -.2 * span || ends.From - strokes.Min(s => Math.Min(s.A.Y, s.B.Y)) < -.2 * span) continue;
                foreach (var s in strokes) found.Add(turned ? new(Turn(s.A), Turn(s.B)) : new(s.A, s.B));
                break;
            }
        }
        return [.. found];
    }

    // The page without that ink, for finding walls on it, or the page itself when there is none.
    // Foot is pixels per foot, limit the sum of the three colours below which a pixel is ink.
    internal static Raster Clean(Raster image, Pt click, double foot, int limit, PlanInk? ink)
    {
        var colours = Colours(image, foot, limit);
        return Clean(image, foot, limit, ink, colours, MarkUps(image, colours, click, foot));
    }

    // The same with the colours that only mark up the plan already known.
    internal static Raster Clean(Raster image, double foot, int limit, PlanInk? ink, byte[]? colours, int over)
    {
        byte[]? pixels = null;
        if (colours != null && over != 0)
        {
            pixels = (byte[])image.Pixels.Clone();
            for (int i = 0; i < colours.Length; i++)
                if (colours[i] is > 0 and <= Black && (over & 1 << colours[i] - 1) != 0) pixels.AsSpan(4 * i, 3).Fill(255);
        }
        double unit = image.Width / 1000.0;
        foreach (var line in ink?.DimensionLines(foot / unit) ?? [])
            Rub(pixels ??= (byte[])image.Pixels.Clone(), image.Width, image.Height, line, unit, foot, limit);
        return pixels == null ? image : image with { Pixels = pixels };
    }

    // Below this share of its strokes in pairs a wall apart a colour draws no walls. Pipes, wires and
    // notes are single lines; coloured walls have two faces or a fill.
    const double MarkUp = .3;
    // Colours are judged this many feet around the click: borders, logos and legends elsewhere on the sheet say nothing about the plan.
    const double Around = 40;

    // Red, yellow, green, cyan, blue and magenta are 0 to 5, black and grey this.
    const int Black = 6;
    static int Shortest(double foot) => (int)Math.Max(6, foot);

    // Per pixel 0 for paper, or one more than its colour, or null when no colour has enough ink for three strokes.
    internal static byte[]? Colours(Raster image, double foot, int limit)
    {
        var pixels = image.Pixels;
        var colour = new byte[image.Width * image.Height];
        var ink = new int[Black + 1];
        for (int i = 0, p = 0; i < colour.Length; i++, p += 4)
        {
            int b = pixels[p], g = pixels[p + 1], r = pixels[p + 2], sum = r + g + b;
            if (sum >= limit) continue;
            int high = Math.Max(r, Math.Max(g, b)), spread = high - Math.Min(r, Math.Min(g, b)), c = Black;
            // Mixed with white at the edge of a stroke a colour keeps this ratio. Scanned and dark inks stay below it.
            if (spread >= 40 && spread * 4 >= 765 - sum)
            {
                double hue = high == r ? (g - b) / (double)spread : high == g ? 2 + (b - r) / (double)spread : 4 + (r - g) / (double)spread;
                c = ((int)Math.Floor(hue + .5) + 6) % 6;
            }
            colour[i] = (byte)(c + 1);
            ink[c]++;
        }
        return ink.Take(Black).Max() < 3 * Shortest(foot) ? null : colour;
    }

    // The colours that only mark up a plan with black or grey walls around a point, one bit for each.
    internal static int MarkUps(Raster image, byte[]? colour, Pt click, double foot)
    {
        if (colour == null) return 0;
        int width = image.Width, height = image.Height, shortest = Shortest(foot), quarter = Math.Max(1, (int)(foot / 4));
        int near = Math.Max(3, (int)(foot * .28)), far = Math.Max(near, (int)(foot * .8));
        // Quarter feet of strokes at least a foot long in each colour, and how many have company a wall apart in the same colour.
        var strokes = new int[Black + 1];
        var walls = new int[Black + 1];
        (int From, int To) Reach(double at, int size) => (Math.Max(0, (int)(at * width / 1000 - Around * foot)), Math.Min(size, (int)(at * width / 1000 + Around * foot)));
        foreach (bool level in new[] { true, false })
        {
            int along = level ? width : height, across = level ? height : width, one = level ? 1 : width, line = level ? width : 1;
            var (left, right) = Reach(level ? click.X : click.Y, along);
            var (top, bottom) = Reach(level ? click.Y : click.X, across);
            for (int v = top; v < bottom; v++)
            for (int u = left; u < right;)
            {
                byte c = colour[v * line + u * one];
                int start = u++;
                while (u < right && colour[v * line + u * one] == c) u++;
                if (c == 0 || u - start < shortest) continue;
                bool Beside(int at, int d) => v + d >= 0 && v + d < across && colour[(v + d) * line + at * one] == c
                    && colour[(v + d) * line + Math.Max(start, at - quarter) * one] == c && colour[(v + d) * line + Math.Min(u - 1, at + quarter) * one] == c;
                for (int at = start + quarter / 2; at < u; at += quarter)
                {
                    strokes[c - 1]++;
                    for (int d = near; d <= far; d++)
                        if (Beside(at, d) || Beside(at, -d)) { walls[c - 1]++; break; }
                }
            }
        }
        // Nearly all walls must be black or grey: on a plan drawn in one colour that colour is the plan.
        return Enumerable.Range(0, Black).Where(c => strokes[c] > 0 && walls[c] < MarkUp * strokes[c] && walls[Black] > 2 * walls[c]).Sum(c => 1 << c);
    }

    // Takes one straight thin line off the page. Where a wall or another line crosses it the ink stays.
    static void Rub(byte[] pixels, int width, int height, Seg line, double unit, double foot, int limit)
    {
        bool level = Math.Abs(line.Dy) < Math.Abs(line.Dx);
        var (a, b) = level ? (line.A, line.B) : (Turn(line.A), Turn(line.B));
        if (a.X > b.X) (a, b) = (b, a);
        int along = level ? width : height, across = level ? height : width, thin = (int)Math.Max(4, foot * .12);
        int At(int u, int v) => 4 * (level ? v * width + u : u * width + v);
        bool Ink(int u, int v) => v >= 0 && v < across && pixels[At(u, v)] + pixels[At(u, v) + 1] + pixels[At(u, v) + 2] < limit;
        for (int u = Math.Max(0, (int)(a.X * unit)); u <= Math.Min(along - 1, (int)(b.X * unit)); u++)
        {
            int v = (int)((a.Y + (b.Y - a.Y) * Math.Clamp((u / unit - a.X) / (b.X - a.X), 0, 1)) * unit);
            int on = new[] { v, v - 1, v + 1, v - 2, v + 2 }.FirstOrDefault(k => Ink(u, k), -1);
            if (on < 0) continue;
            int first = on, last = on;
            while (last - first <= thin && Ink(u, first - 1)) first--;
            while (last - first <= thin && Ink(u, last + 1)) last++;
            if (last - first >= thin) continue;
            for (int k = Math.Max(0, first - 1); k <= Math.Min(across - 1, last + 1); k++)
                (pixels[At(u, k)], pixels[At(u, k) + 1], pixels[At(u, k) + 2]) = (255, 255, 255);
        }
    }
}
