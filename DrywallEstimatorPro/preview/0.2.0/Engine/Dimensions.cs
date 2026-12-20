using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// One straight stroke from a drawing's vector content, in page units (1,000 across).
// Filled is set for strokes of filled shapes (arrowheads are usually filled triangles).
public record Seg(Pt A, Pt B, bool Filled = false)
{
    public double Length => A.Distance(B);
    public double Dx => B.X - A.X;
    public double Dy => B.Y - A.Y;
    public Pt Mid => new((A.X + B.X) / 2, (A.Y + B.Y) / 2);
}

// A dimension text placed on the page. W and H are its box size: a box taller than it is wide is
// text turned on its side, which is how vertical dimensions are normally lettered.
public record PlacedText(string Text, Pt At, double Size, double W, double H)
{
    public bool Turned => H > W * 1.2;
}

// What a vertical dimension measures, from the words at its two ends.
public static class DimensionKind
{
    public const string FloorToCeiling = "Floor to ceiling", FloorToPlate = "Floor to plate", FloorToFloor = "Floor to floor",
        FloorToStructure = "Floor to structure", Unlabelled = "Unlabelled";
}

// A vertical dimension found in the linework: a vertical dimension line between two
// terminators (ticks or arrowheads), its stated value, the scale it implies, and what its ends are.
public record VerticalDimension(int Page, double X, double Top, double Bottom, decimal Feet, string Text, Pt TextAt,
    string Terminators, int Chain, double UnitsPerFoot)
{
    public string? TopLabel { get; init; }
    public string? BottomLabel { get; init; }
    public string Kind { get; init; } = DimensionKind.Unlabelled;
    // Consistent: its scale agrees with the other dimensions of its drawing region.
    // Inconsistent: it does not (a dimension marked not to scale, an overridden value, or a misread). Never adjusted.
    public string Scale { get; init; } = "Unchecked";
    public string? Note { get; init; }
    public double Span => Bottom - Top;
}

// Section 7: dimension-line recognition. Stages, each kept for diagnostics:
// 1 classify strokes, 2 find terminators, 3 merge collinear vertical lines and split them at
// terminators, 4 attach dimension text, 5 calibrate the scale per region and check consistency,
// 6 read the end labels, 7 classify what each dimension measures.
public static class Dimensions
{
    public record Diagnostics(int Strokes, int Vertical, int Ticks, int Arrows, int Lines, int Spans, int WithText, int Consistent, int Inconsistent, int Labelled);

    const double Axis = 0.02;           // |dx|/length at most this for a vertical stroke (about 1.1 degrees)
    const double TickMin = .25, TickMax = 4.5;

    static bool IsVertical(Seg s) => s.Length > 0 && Math.Abs(s.Dx) <= Axis * s.Length;
    static bool IsHorizontal(Seg s) => s.Length > 0 && Math.Abs(s.Dy) <= Axis * s.Length;
    static bool IsDiagonal(Seg s)
    {
        if (s.Length is < TickMin or > TickMax) return false;
        double a = Math.Abs(Math.Atan2(s.Dy, s.Dx) * 180 / Math.PI) % 180;
        return a is >= 25 and <= 65 or >= 115 and <= 155;
    }

    // A length as lettered on a dimension: feet-inches (8'-0", 9'-1 1/2", 8'6") or millimetres
    // (2438, 2 438, 2438mm). Returns null for anything else. Bare whole numbers are millimetres
    // only from 300 to 30 000, the range of storey and room heights.
    public static decimal? Length(string text)
    {
        var s = Vertical.Normal(text).Replace(" ", " ");
        s = Regex.Replace(s, @"^(\d{1,3})'(\d)", "$1'-$2");
        var m = Regex.Match(s, @"^(\d{1,3})'\s*-?\s*(?:(\d{1,2})(?:\s+(\d{1,2})/(\d{1,2}))?|(\d{1,2})/(\d{1,2}))?\s*""?$");
        if (m.Success)
        {
            decimal ft = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), inch = 0;
            if (m.Groups[2].Success) inch = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            if (m.Groups[3].Success) { var d = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture); if (d == 0) return null; inch += (decimal)int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) / d; }
            if (m.Groups[5].Success) { var d = int.Parse(m.Groups[6].Value, CultureInfo.InvariantCulture); if (d == 0) return null; inch += (decimal)int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture) / d; }
            if (inch >= 12) return null;
            var v = ft + inch / 12;
            return v > 0 ? v : null;
        }
        m = Regex.Match(s, @"^(\d{1,2}) ?(\d{3})(?: ?MM)?$");
        if (m.Success)
        {
            var mm = int.Parse(m.Groups[1].Value + m.Groups[2].Value, CultureInfo.InvariantCulture);
            return mm is >= 300 and <= 30000 ? decimal.Round(mm / 304.8m, 6) : null;
        }
        m = Regex.Match(s, @"^(\d{3})(?: ?MM)$");
        if (m.Success) return decimal.Round(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 304.8m, 6);
        return null;
    }

    // Words at the end of a vertical dimension, after the construction OCR candidates
    // (T/O for TIO, U/S for IJ/S). What kind of datum it is, or null.
    public static string? EndKind(string text)
    {
        var s = " " + Vertical.Normal(text) + " ";
        foreach (var c in OcrCandidates.Labels(s)) s = c;
        if (Regex.IsMatch(s, @" (?:U/S|UNDERSIDE)(?: OF)? (?:FIN(?:ISHED)? )?(?:CLG|CEILING|GWB|GYP|DRYWALL)| (?:FIN(?:ISHED)? )?(?:CLG|CEILING)(?: LINE| HT| HEIGHT)? ")) return "Ceiling";
        if (Regex.IsMatch(s, @" (?:T/O|TOP OF|TO) (?:WALL )?PLATES?| TOP PLATE| PLATE(?: LINE| HT| HEIGHT)? | BRG ")) return "Plate";
        if (Regex.IsMatch(s, @" (?:U/S|UNDERSIDE|BO|BOTTOM)(?: OF)? (?:ROOF )?(?:JOISTS?|STRUCTURE|STRUCT|DECK|TRUSS(?:ES)?|BEAMS?|FRAMING|SLAB) ")) return "Structure";
        if (Regex.IsMatch(s, @" (?:T/O |TOP OF )?(?:FIN(?:ISHED)? )?(?:FLOOR|FLR|SLAB|SUB-?FLOOR)(?: LEVEL)? | FFL? | (?:T/O |TOP OF )?LEVEL [A-Z]?\d{1,3}[A-Z]? | (?:GROUND|MAIN|FIRST|SECOND|THIRD|FOURTH|UPPER|LOWER|BASEMENT) (?:FLOOR|LEVEL) ")) return "Floor";
        return null;
    }

    public static (List<VerticalDimension> Found, Diagnostics Stages) Find(int page, IReadOnlyList<Seg> strokes, IReadOnlyList<PlacedText> texts)
    {
        // 1 Classify strokes.
        var vertical = strokes.Where(IsVertical).ToList();
        var horizontal = strokes.Where(s => IsHorizontal(s) && s.Length >= 1).ToList();
        var diagonal = strokes.Where(IsDiagonal).ToList();
        var shortStrokes = strokes.Where(s => s.Length is > 0 and <= TickMax && !IsVertical(s) && !IsHorizontal(s)).ToList();

        // 3 Merge collinear vertical strokes into lines (same x within 0.3 units, touching or overlapping).
        var lines = new List<(double X, double Top, double Bottom)>();
        var sorted = vertical.Select(s => (X: (s.A.X + s.B.X) / 2, Top: Math.Min(s.A.Y, s.B.Y), Bottom: Math.Max(s.A.Y, s.B.Y)))
            .Where(s => s.Bottom - s.Top >= 2).OrderBy(s => s.X).ThenBy(s => s.Top).ToList();
        for (int i = 0; i < sorted.Count;)
        {
            // One column: strokes within 0.3 units of the first one's x.
            int j = i; while (j < sorted.Count && sorted[j].X - sorted[i].X <= .3) j++;
            foreach (var g in sorted.Skip(i).Take(j - i).OrderBy(s => s.Top))
            {
                if (lines.Count > 0 && lines[^1].X == sorted[i].X && g.Top <= lines[^1].Bottom + .5) lines[^1] = (lines[^1].X, lines[^1].Top, Math.Max(lines[^1].Bottom, g.Bottom));
                else lines.Add((sorted[i].X, g.Top, g.Bottom));
            }
            i = j;
        }

        // 2 Terminators on each line: a tick (short diagonal centred on the line) or an arrowhead
        // (two or more short slanted strokes meeting at a point on the line).
        int ticks = 0, arrows = 0;
        var diagByX = diagonal.OrderBy(d => d.Mid.X).ToArray(); var diagX = diagByX.Select(d => d.Mid.X).ToArray();
        var tips = shortStrokes.SelectMany(s => new[] { s.A, s.B }).OrderBy(p => p.X).ToArray(); var tipX = tips.Select(p => p.X).ToArray();

        var spans = new List<(double X, double Top, double Bottom, string Ends, int Line)>();
        for (int li = 0; li < lines.Count; li++)
        {
            var (x, top, bottom) = lines[li];
            var marks = new List<(double Y, string Kind)>();
            for (int k = Lower(diagX, x - 2); k < diagX.Length && diagX[k] <= x + 2; k++)
            {
                var d = diagByX[k];
                if (Math.Abs(d.Mid.X - x) <= .35 * d.Length + .15 && d.Mid.Y >= top - .5 && d.Mid.Y <= bottom + .5) marks.Add((d.Mid.Y, "tick"));
            }
            foreach (var tip in tips.Skip(Lower(tipX, x - .2)).TakeWhile(p => p.X <= x + .2).Where(p => p.Y >= top - .5 && p.Y <= bottom + .5)
                         .GroupBy(p => Math.Round(p.Y * 2) / 2).Where(g => g.Count() >= 2))
                marks.Add((tip.Average(p => p.Y), "arrow"));
            marks = marks.OrderBy(m => m.Y).Aggregate(new List<(double Y, string Kind)>(), (acc, m) =>
            {
                if (acc.Count > 0 && m.Y - acc[^1].Y < .6) { if (m.Kind == "tick") acc[^1] = (acc[^1].Y, "tick"); }
                else acc.Add(m);
                return acc;
            });
            ticks += marks.Count(m => m.Kind == "tick"); arrows += marks.Count(m => m.Kind == "arrow");
            for (int k = 0; k + 1 < marks.Count; k++)
                if (marks[k + 1].Y - marks[k].Y >= 2) spans.Add((x, marks[k].Y, marks[k + 1].Y, marks[k].Kind + "/" + marks[k + 1].Kind, li));
        }

        // 4 Attach dimension text: a length beside the span (within three text heights of the line)
        // whose centre lies inside it. Each text belongs to one span: the nearest.
        var lengths = texts.Select(t => (T: t, V: Length(t.Text))).Where(x => x.V != null).ToList();
        var pairs = new List<(int Span, int Text, double Score)>();
        var byX = Enumerable.Range(0, lengths.Count).OrderBy(i => lengths[i].T.At.X).ToArray(); var textX = byX.Select(i => lengths[i].T.At.X).ToArray();
        for (int si = 0; si < spans.Count; si++)
            for (int k = Lower(textX, spans[si].X - 60); k < textX.Length && textX[k] <= spans[si].X + 60; k++)
            {
                int ti = byX[k];
                var (t, _) = lengths[ti]; var s = spans[si];
                double size = Math.Max(t.Size, .8), off = Math.Abs(t.At.X - s.X);
                if (off > 3 * size + Math.Max(t.W, t.H) / 2 || t.At.Y < s.Top + .3 || t.At.Y > s.Bottom - .3) continue;
                double mid = Math.Abs(t.At.Y - (s.Top + s.Bottom) / 2) / (s.Bottom - s.Top);
                pairs.Add((si, ti, off / size + mid * 4 + (t.Turned ? 0 : 1)));
            }
        var spanText = new Dictionary<int, int>(); var usedText = new HashSet<int>();
        foreach (var p in pairs.OrderBy(p => p.Score).ThenBy(p => p.Span).ThenBy(p => p.Text))
            if (!spanText.ContainsKey(p.Span) && usedText.Add(p.Text)) spanText[p.Span] = p.Text;

        var found = new List<VerticalDimension>();
        foreach (var (si, ti) in spanText.OrderBy(x => x.Key))
        {
            var s = spans[si]; var (t, v) = lengths[ti];
            found.Add(new(page, s.X, s.Top, s.Bottom, v!.Value, t.Text, t.At, s.Ends, s.Line, (s.Bottom - s.Top) / (double)v.Value));
        }

        // 5 Scale per region. Dimensions within 150 units of each other belong to one drawing region.
        // A dimension is consistent when its units per foot is within 3% of the region's median
        // and at least one other dimension there agrees; it is never forced to agree.
        var region = Regions(found);
        for (int i = 0; i < found.Count; i++)
        {
            var peers = found.Where((_, j) => region[j] == region[i] && j != i).Select(f => f.UnitsPerFoot).ToList();
            if (peers.Count == 0) { found[i] = found[i] with { Scale = "Unchecked", Note = "only dimension in its drawing region" }; continue; }
            var all = peers.Append(found[i].UnitsPerFoot).Order().ToList();
            double median = all[all.Count / 2];
            bool agrees = Math.Abs(found[i].UnitsPerFoot / median - 1) <= .03 && peers.Any(p => Math.Abs(p / found[i].UnitsPerFoot - 1) <= .03);
            found[i] = found[i] with
            {
                Scale = agrees ? "Consistent" : "Inconsistent",
                Note = agrees ? null : $"measures {found[i].UnitsPerFoot:0.##} units per ft where the drawing around it measures {median:0.##}: not to scale, overridden, or misread"
            };
        }

        // 6 End labels: datum words level with each end, to either side within 160 units, nearest first.
        var words = texts.Select(t => (T: t, K: EndKind(t.Text))).Where(x => x.K != null).ToList();
        List<string> Labels(double x, double y) => words
            .Where(w => Math.Abs(w.T.At.Y - y) <= Math.Max(1.5 * w.T.Size, 1.2) && Math.Abs(w.T.At.X - x) <= 160)
            .OrderBy(w => Math.Abs(w.T.At.X - x)).Select(w => w.K + ": " + w.T.Text).Take(3).ToList();
        for (int i = 0; i < found.Count; i++)
        {
            var f = found[i];
            List<string> tops = Labels(f.X, f.Top), bottoms = Labels(f.X, f.Bottom);
            string? top = tops.FirstOrDefault(), bottom = bottoms.FirstOrDefault();
            string? mismatch = null;
            // 6b Where the end labels print their own elevations, those must differ by the dimension's
            // value. The nearest pair that agrees is used; if the nearest labels disagree and no nearby
            // pair agrees, the dimension is left unlabelled.
            if (Elevation(top) is decimal t0 && Elevation(bottom) is decimal b0 && !Agrees(t0 - b0, f.Feet))
            {
                var pair = (from tl in tops from bl in bottoms
                            where Elevation(tl) is decimal t && Elevation(bl) is decimal b && Agrees(t - b, f.Feet)
                            select (tl, bl)).FirstOrDefault();
                if (pair.tl != null) (top, bottom) = (pair.tl, pair.bl);
                else
                {
                    mismatch = $"its end labels' elevations differ by {t0 - b0:0.##} ft, not {f.Text}: the labels were not used";
                    top = bottom = null;
                }
            }
            // 7 Kind.
            string kind = (bottom?.Split(':')[0], top?.Split(':')[0]) switch
            {
                ("Floor", "Ceiling") => DimensionKind.FloorToCeiling,
                ("Floor", "Plate") => DimensionKind.FloorToPlate,
                ("Floor", "Floor") => DimensionKind.FloorToFloor,
                ("Floor", "Structure") => DimensionKind.FloorToStructure,
                _ => DimensionKind.Unlabelled
            };
            found[i] = f with { TopLabel = top, BottomLabel = bottom, Kind = kind, Note = mismatch ?? f.Note };
        }

        // Chains: on one dimension line the parts must add up to an overall dimension drawn beside
        // them when there is one; a mismatch is reported, not corrected.
        var diag = new Diagnostics(strokes.Count, vertical.Count, ticks, arrows, lines.Count, spans.Count, found.Count,
            found.Count(f => f.Scale == "Consistent"), found.Count(f => f.Scale == "Inconsistent"), found.Count(f => f.Kind != DimensionKind.Unlabelled));
        return (found, diag);
    }

    // The elevation printed in an end label ("Floor: Upper Floor 60.05'"), in feet; null when the label
    // prints none or its unit (metres or feet) is not settled.
    static decimal? Elevation(string? label)
    {
        if (label == null) return null;
        var text = label[(label.IndexOf(':') + 1)..];
        var n = Vertical.Read(0, text).FirstOrDefault(x => x.HasValue && x.Rise == null);
        if (n == null || n.Unit is Vertical.MetresOrFeet or Vertical.ElevationUnconfirmed) return null;
        return n.Feet;
    }
    // Within an inch, or 1% of the dimension.
    static bool Agrees(decimal difference, decimal feet) => Math.Abs(difference - feet) <= Math.Max(1m / 12, feet / 100);

    // First index whose value is at least x, in an ascending array.
    static int Lower(double[] xs, double x)
    {
        int lo = 0, hi = xs.Length;
        while (lo < hi) { int mid = (lo + hi) / 2; if (xs[mid] < x) lo = mid + 1; else hi = mid; }
        return lo;
    }

    static int[] Regions(List<VerticalDimension> found)
    {
        var region = Enumerable.Range(0, found.Count).ToArray();
        int Find(int i) => region[i] == i ? i : region[i] = Find(region[i]);
        for (int i = 0; i < found.Count; i++)
            for (int j = i + 1; j < found.Count; j++)
            {
                var a = found[i]; var b = found[j];
                double gapY = Math.Max(0, Math.Max(a.Top, b.Top) - Math.Min(a.Bottom, b.Bottom));
                if (Math.Abs(a.X - b.X) <= 150 && gapY <= 150) region[Find(i)] = Find(j);
            }
        return Enumerable.Range(0, found.Count).Select(Find).ToArray();
    }

    // Parts on one line that together span an overall dimension beside them: the stated values must add up.
    public static List<string> ChainChecks(IReadOnlyList<VerticalDimension> found)
    {
        var notes = new List<string>();
        foreach (var overall in found)
        {
            var parts = found.Where(p => p != overall && Math.Abs(p.X - overall.X) is > .5 and <= 40 && p.Top >= overall.Top - .6 && p.Bottom <= overall.Bottom + .6)
                .GroupBy(p => p.Chain).Select(g => g.OrderBy(p => p.Top).ToList())
                .FirstOrDefault(g => g.Count >= 2 && Math.Abs(g[0].Top - overall.Top) <= .6 && Math.Abs(g[^1].Bottom - overall.Bottom) <= .6);
            if (parts == null) continue;
            decimal sum = parts.Sum(p => p.Feet);
            notes.Add(Math.Abs(sum - overall.Feet) <= 1m / 48
                ? $"chain adds up: {string.Join(" + ", parts.Select(p => p.Text))} = {overall.Text}"
                : $"chain does not add up: {string.Join(" + ", parts.Select(p => p.Text))} = {sum * 12:0.##} in, overall {overall.Text}");
        }
        return notes;
    }

    // Height notes from labelled, scale-consistent dimensions: floor to ceiling sets a ceiling
    // height, floor to plate a wall height, floor to floor a storey. Read by "Dimension line".
    public const string Method = "Dimension line";
    public static IEnumerable<HeightNote> Notes(int page, string sheet, IEnumerable<VerticalDimension> found) => found
        .Where(f => f.Kind is DimensionKind.FloorToCeiling or DimensionKind.FloorToPlate or DimensionKind.FloorToFloor && f.Scale != "Inconsistent")
        .Select(f => new HeightNote(page, f.Kind switch { DimensionKind.FloorToCeiling => "Ceiling", DimensionKind.FloorToPlate => "Plate", _ => "Floor to floor" },
            decimal.Round(f.Feet, 4), $"{f.Text} ({f.BottomLabel} to {f.TopLabel})", sheet)
        { At = f.TextAt, Method = Method });
}

// Section 8: construction-specific OCR correction candidates. The raw text is always kept; a
// candidate is only a suggestion, shown beside the reading and never confirmed by itself.
public static class OcrCandidates
{
    static readonly (Regex From, string To, string Why)[] Rules =
    [
        (new(@"\bTI[O0]\b", RegexOptions.CultureInvariant), "T/O", "TIO read for T/O"),
        (new(@"\bT[I1l]O\b", RegexOptions.CultureInvariant), "T/O", "T1O read for T/O"),
        (new(@"\bI[JU]/S\b|\bIJS\b", RegexOptions.CultureInvariant), "U/S", "IJ/S read for U/S"),
        (new(@"\bU[I1l]S\b", RegexOptions.CultureInvariant), "U/S", "UIS read for U/S"),
        (new(@"^(\d{1,3})-([0-9O])(\d?)'?$", RegexOptions.CultureInvariant), "$1'-$2$3\"", "missing foot mark"),
        (new(@"^(\d{1,3})'(\d{1,2})$", RegexOptions.CultureInvariant), "$1'-$2\"", "missing dash and inch mark"),
        (new(@"^(\d{1,3})'-?([0-9O]{1,2})$", RegexOptions.CultureInvariant), "$1'-$2\"", "missing inch mark"),
        (new(@"^(\d{1,3})-(\d{1,2})""$", RegexOptions.CultureInvariant), "$1'-$2\"", "missing foot mark"),
        (new(@"^(?=[\dO]{4}$)(?=.*O)(?=.*\d).*$", RegexOptions.CultureInvariant), "$0", "letter O read for zero in a door or window size"),
        (new(@"^(\d{2,3})(\d)'-(\d)""?$", RegexOptions.CultureInvariant), "$1'-$2\"", "inch mark read as a digit"),
    ];

    public record Candidate(string Raw, string Suggested, string Why);

    // Every candidate for one text, in rule order; the raw text is not among them.
    public static List<Candidate> For(string raw)
    {
        var list = new List<Candidate>();
        string s = raw.Trim();
        foreach (var (from, to, why) in Rules)
        {
            if (!from.IsMatch(s)) continue;
            var next = from.Replace(s, to);
            // Letter O inside a number is a zero.
            next = Regex.Replace(next, @"(?<=\d|')O|O(?=\d|"")", "0");
            if (next != s && list.All(c => c.Suggested != next)) list.Add(new(raw, next, why));
        }
        return list;
    }

    // Label candidates only (T/O, U/S); used to read datum words. The input itself comes first.
    public static IEnumerable<string> Labels(string s)
    {
        yield return s;
        var t = Regex.Replace(s, @"\bTI[O0]\b|\bT[I1l]O\b", "T/O");
        t = Regex.Replace(t, @"\bI[JU]/S\b|\bIJS\b|\bU[I1l]S\b", "U/S");
        if (t != s) yield return t;
    }
}
