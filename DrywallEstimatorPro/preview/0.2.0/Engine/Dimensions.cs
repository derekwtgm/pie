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
    // Words beside the dimension that say it measures something else than a room, wall or ceiling (a window sill).
    public string? Purpose { get; init; }
    public double Span => Bottom - Top;
}

// Section 7: dimension-line recognition. Stages, each kept for diagnostics:
// 1 classify strokes, 2 find terminators, 3 merge collinear vertical lines and split them at
// terminators, 4 attach dimension text, 5 calibrate the scale per region and check consistency,
// 6 read the end labels, 7 classify what each dimension measures.
public static partial class Dimensions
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

    static readonly Regex Tolerance = new(@"^(?:\+\s*/\s*-|±)|(?:\+\s*/\s*-|±)$", RegexOptions.CultureInvariant);
    // A length as lettered on a dimension: feet-inches (8'-0", 9'-1 1/2", 8'6") or millimetres
    // (2438, 2 438, 2438mm). Returns null for anything else. Bare whole numbers are millimetres
    // only from 300 to 30 000, the range of storey and room heights.
    public static decimal? Length(string text)
    {
        // A tolerance (10'-6" +/-, ±2674) does not change the value; the note says it is approximate.
        var s = Tolerance.Replace(Vertical.Normal(text), "").Trim();
        // The same length in feet and in metres (8'-1" [2.46M]) is one value; two that do not agree are none.
        if (Vertical.TwoUnits(s, out var one)) s = one;
        s = Regex.Replace(s, @"^(\d{1,3})'(\d)", "$1'-$2");
        // A dash with nothing after it: the inches are lettered as a separate text, so this is not the whole value.
        if (s.EndsWith('-')) return null;
        // Inches and fraction lettered without a space (8'-111/2"): the last digit is the numerator.
        s = Regex.Replace(s, @"(?<=')(\s*-?\s*\d{1,2})(\d/[248])(?=\s*""?$)", "$1 $2");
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
        return OtherLength(s);
    }

    // Words at the end of a vertical dimension, after the construction OCR candidates
    // (T/O for TIO, U/S for IJ/S). What kind of datum it is, or null.
    public static string? EndKind(string text)
    {
        if (LedEnd(text, out var led)) return led;
        var s = " " + Vertical.Normal(text) + " ";
        foreach (var c in OcrCandidates.Labels(s)) s = c;
        // The upper line of a name lettered on two lines ("SECOND FLOOR TOP" over "PLATE") names no floor.
        if (Regex.IsMatch(s, @" (?:FLOOR|FLR|LEVEL) TOP $")) return null;
        if (Regex.IsMatch(s, @" (?:U/S|UNDERSIDE)(?: OF)? (?:FIN(?:ISHED)? )?(?:CLG|CEILING|GWB|GYP|DRYWALL)| (?:FIN(?:ISHED)? )?(?:CLG|CEILING)(?: LINE| HT| HEIGHT)? ")) return "Ceiling";
        if (Regex.IsMatch(s, @" (?:T/O|TOP OF|TO) (?:WALL )?PLATES?| TOP PLATE| PLATE(?: LINE| HT| HEIGHT)? | BRG ")) return "Plate";
        if (Regex.IsMatch(s, @" (?:U/S|UNDERSIDE|BO|BOTTOM)(?: OF)? (?:ROOF )?(?:JOISTS?|STRUCTURE|STRUCT|DECK|TRUSS(?:ES)?|BEAMS?|FRAMING|SLAB) ")) return "Structure";
        if (Regex.IsMatch(s, @" (?:T/O |TOP OF )?(?:FIN(?:ISHED)? )?(?:FLOOR|FLR|SLAB|SUB-?FLOOR)(?: LEVEL)? | FFL? | (?:T/O |TOP OF )?LEVEL [A-Z]?\d{1,3}[A-Z]? | (?:GROUND|MAIN|FIRST|SECOND|THIRD|FOURTH|UPPER|LOWER|BASEMENT) (?:FLOOR|LEVEL) ")) return "Floor";
        return null;
    }

    // Words lettered with a dimension that say it measures something other than a room, wall or ceiling height.
    static readonly Regex Purpose = new(@"\b(?:WINDOWS?|WDW|DOORS?|OHD|OPENINGS?|SILLS?|HEADS?|HEADERS?|HDR|LINTELS?|GLAZING|STOREFRONT|TRANSOM|GUARDS?|GUARDRAILS?|RAILS?|RAILINGS?|HANDRAILS?|COUNTERS?|COUNTERTOPS?|PARAPETS?|FENCES?|GATES?|CABINETS?|MILLWORK|UPPERS|SHEL(?:F|VES|VING)|VANITY|BACKSPLASH|MIRRORS?|WAINSCOT|TILES?|TUB|SHOWER|CURBS?|FOOTINGS?|STAIRS?|LANDINGS?|SIGNS?|SIGNAGE|CANOPY|AWNING|FASCIA|BANDING|SKIRT|RO|(?:KNEE|PONY|HALF) WALL|BALUSTRADE|BENCH|GRAB BARS?|LOUVERS?|BULKHEADS?|SOFFITS?)\b", RegexOptions.NonBacktracking);
    public static bool OtherPurpose(string text) => Purpose.IsMatch(Vertical.Normal(text));
    static readonly Regex OtherLine = new(@"\b(?:ROOF|PEAK|RIDGE|MID-?POINT|GRADE|PARAPET|EAVES?|GUTTER|FOOTING|HEADER|SILL|CHIMNEY)\b", RegexOptions.NonBacktracking);
    // Lettered with it: turned the same way, on the next line of text on either side of the dimension line, and overlapping it.
    static bool Beside(PlacedText dim, PlacedText words)
    {
        if (dim.W <= 0 || dim.H <= 0 || words.W <= 0 || words.H <= 0 || dim.Turned != words.Turned) return false;
        double letter = Math.Min(dim.W, dim.H), other = Math.Min(words.W, words.H), size = Math.Max(letter, other);
        double across = dim.Turned ? Math.Abs(words.At.X - dim.At.X) : Math.Abs(words.At.Y - dim.At.Y), along = dim.Turned ? Math.Abs(words.At.Y - dim.At.Y) : Math.Abs(words.At.X - dim.At.X);
        double half = (Math.Max(dim.W, dim.H) + Math.Max(words.W, words.H)) / 2;
        return other <= 2 * letter && (across <= 3.2 * size && along < half - .5 * size || across <= .6 * size && along <= half + 1.5 * size);
    }
    // What a dimension is said to measure when that is no room height ("WINDOW SILL HEIGHT"), or null.
    public static string? MeasuresOther(PlacedText dim, IEnumerable<PlacedText> texts) =>
        texts.FirstOrDefault(t => !ReferenceEquals(t, dim) && Beside(dim, t) && OtherPurpose(t.Text))?.Text;

    public static IEnumerable<TextPiece> LetteredWith(TextPiece value, IEnumerable<TextPiece> texts)
    {
        PlacedText Placed(TextPiece t) => new(t.Text, t.At, t.Size, t.W, t.H);
        return texts.Where(t => t.At.Distance(value.At) > .01 && Beside(Placed(value), Placed(t)));
    }

    static readonly Regex TurnedPart = new(@"^(?:\d{1,3}(?:'(?:\s*-)?)?|\d{1,3}'\s*-\s*\d{1,2}|-|/|'|""|\d{1,2}/\d{1,2}""?|\d{1,2}"")$", RegexOptions.CultureInvariant);
    static readonly Regex OpenDash = new(@"\d'\s*-$", RegexOptions.CultureInvariant);
    // A dimension turned on its side whose characters are separate texts ("1", "3' -", "6", "3", "/", "4", the inch
    // mark), read from the bottom up. Without this only the middle of the value would be seen.
    public static List<PlacedText> JoinTurned(IReadOnlyList<PlacedText> texts)
    {
        if (!texts.Any(t => OpenDash.IsMatch(Vertical.Normal(t.Text)))) return texts.ToList();
        var parts = texts.Where(t => t.Text.Trim().Length <= 8 && TurnedPart.IsMatch(Vertical.Normal(t.Text))).ToList();
        var used = new HashSet<PlacedText>(ReferenceEqualityComparer.Instance); var joined = new List<PlacedText>();
        foreach (var seed in texts.Where(t => t.H > t.W && OpenDash.IsMatch(Vertical.Normal(t.Text))))
        {
            double letter = seed.W;
            var column = parts.Where(p => !used.Contains(p) && Math.Abs(p.At.X + p.W / 2 - seed.At.X - seed.W / 2) <= 1.1 * letter && p.W <= 1.3 * letter).OrderByDescending(p => p.At.Y).ToList();
            int at = column.IndexOf(seed), lo = at, hi = at;
            if (at < 0) continue;
            bool Next(PlacedText below, PlacedText above) => below.At.Y - below.H / 2 - (above.At.Y + above.H / 2) <= .8 * letter;
            while (lo > 0 && Next(column[lo - 1], column[lo])) lo--;
            while (hi + 1 < column.Count && Next(column[hi], column[hi + 1])) hi++;
            var run = column.Skip(lo).Take(hi - lo + 1).ToList();
            var text = string.Concat(run.Select(p => p.Text.Trim()));
            // The fraction starts at the digit before the stroke; nothing says where when that is not a halving of an inch.
            if (!Regex.IsMatch(text, @"^\d{1,3}'\s*-\s*\d{1,2}(?:\d/[248])?""$")) continue;
            foreach (var p in run) used.Add(p);
            double top = run.Min(p => p.At.Y - p.H / 2), bottom = run.Max(p => p.At.Y + p.H / 2);
            text = Regex.Replace(text, @"'\s*-\s*(\d{1,2}?)(\d/[248])?""$", m => "'-" + m.Groups[1].Value + (m.Groups[2].Success ? " " + m.Groups[2].Value : "") + "\"");
            joined.Add(new(text, new(seed.At.X, (top + bottom) / 2), seed.Size, letter, bottom - top));
        }
        return texts.Where(t => !used.Contains(t)).Concat(joined).ToList();
    }

    // markers: level markers read on the page, whose value is lettered apart from the name.
    public static (List<VerticalDimension> Found, Diagnostics Stages) Find(int page, IReadOnlyList<Seg> strokes, IReadOnlyList<PlacedText> texts, IReadOnlyList<HeightNote>? markers = null)
    {
        texts = WithFractions(JoinTurned(texts));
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
        foreach (var p in pairs.OrderBy(p => Rounded(lengths[p.Text].T)).ThenBy(p => p.Score).ThenBy(p => p.Span).ThenBy(p => p.Text))
            if (!spanText.ContainsKey(p.Span) && usedText.Add(p.Text)) spanText[p.Span] = p.Text;

        var found = new List<VerticalDimension>();
        foreach (var (si, ti) in spanText.OrderBy(x => x.Key))
        {
            var s = spans[si]; var (t, v) = lengths[ti];
            found.Add(new(page, s.X, s.Top, s.Bottom, v!.Value, t.Text, t.At, s.Ends, s.Line, (s.Bottom - s.Top) / (double)v.Value) { Purpose = MeasuresOther(t, texts) });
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
        // A storey named without the word floor or level (BASEMENT, L2) counts where it is lettered as a level marker.
        HeightNote? Marker(PlacedText t) => markers?.FirstOrDefault(m => m.Datum && m.At is Pt at && at.Distance(t.At) < .5);
        // A sentence or a list entry that mentions a floor or a plate is not the name of a line.
        var words = texts.Where(t => t.Text.Length <= 45 && !t.Text.Contains(',')).Select(t => (T: t, K: EndKind(t.Text) ?? (Marker(t) is { } m && Datums.StoodOn(m) ? "Floor" : null))).Where(x => x.K != null).ToList();
        // A line named as something else (a roof peak, the average grade) nearer to the end than the label is that line.
        var others = texts.Where(t => t.Text.Length <= 45 && EndKind(t.Text) == null && OtherLine.IsMatch(Vertical.Normal(t.Text)) && Marker(t) is not { Surface: "Level" }).ToList();
        // The label at each end, with the elevation its marker gives when the value is lettered apart from the name.
        List<(string Text, PlacedText From, decimal? Value)> Near(double x, double y) => words
            .Where(w => Math.Abs(w.T.At.Y - y) <= Math.Max(1.5 * w.T.Size, 1.2) && Math.Abs(w.T.At.X - x) <= 160
                && !others.Any(o => Math.Abs(o.At.X - x) < Math.Abs(w.T.At.X - x) && Math.Abs(o.At.Y - y) <= Math.Min(Math.Abs(w.T.At.Y - y) + .3, 1.5 * o.Size)))
            .OrderBy(w => Math.Abs(w.T.At.X - x)).Select(w => (Text: w.K + ": " + w.T.Text, From: w.T, Value: Printed(w.T))).Take(3).ToList();
        decimal? Printed(PlacedText t) => Elevation(": " + t.Text) ?? (Marker(t) is { Unit: null } m ? m.Feet : null);
        var ends = new (PlacedText? Top, PlacedText? Bottom)[found.Count];
        for (int i = 0; i < found.Count; i++)
        {
            var f = found[i];
            var near = (Top: Near(f.X, f.Top), Bottom: Near(f.X, f.Bottom));
            List<string> tops = near.Top.Select(x => x.Text).ToList(), bottoms = near.Bottom.Select(x => x.Text).ToList();
            decimal? Elevation(string? label) => near.Top.Concat(near.Bottom).FirstOrDefault(x => x.Text == label).Value;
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
            if (f.Purpose != null && kind != DimensionKind.Unlabelled) { mismatch = $"it is lettered \"{f.Purpose}\""; kind = DimensionKind.Unlabelled; }
            ends[i] = (near.Top.FirstOrDefault(x => x.Text == top).From, near.Bottom.FirstOrDefault(x => x.Text == bottom).From);
            if (kind == DimensionKind.FloorToStructure && NoRoomHeight(f, ends[i].Top!, ends[i].Bottom!, words.Where(w => w.K == "Floor").Select(w => w.T), Marker) is { } why) { mismatch = why; kind = DimensionKind.Unlabelled; }
            if (kind != DimensionKind.Unlabelled && OtherEnds(f, ends[i].Top!, ends[i].Bottom!, t => Marker(t) ?? OwnValue(f, t, markers)) is { } other) { mismatch = other; kind = DimensionKind.Unlabelled; }
            found[i] = f with { TopLabel = top, BottomLabel = bottom, Kind = kind, Note = mismatch ?? f.Note };
        }
        // Two dimensions between the same two labels with different values: at most one of them runs from line to
        // line. Where the levels print their elevations, the wrong one has been refused above; elsewhere neither is used.
        var claims = Enumerable.Range(0, found.Count).Where(i => found[i].Kind is DimensionKind.FloorToCeiling or DimensionKind.FloorToPlate).GroupBy(i => (ends[i].Top, ends[i].Bottom)).ToList();
        foreach (var claim in claims.Where(g => !Agrees(g.Max(i => found[i].Feet), g.Min(i => found[i].Feet))))
            foreach (int i in claim)
                found[i] = found[i] with { Kind = DimensionKind.Unlabelled, Note = "another dimension between the same two labels gives a different value" };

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
    // height, floor to plate a wall height, floor to an underside the height below that structure, floor to floor a
    // storey. Read by "Dimension line".
    public const string Method = "Dimension line";
    public static IEnumerable<HeightNote> Notes(int page, string sheet, IEnumerable<VerticalDimension> found) => found
        .Where(f => f.Kind != DimensionKind.Unlabelled && f.Scale != "Inconsistent")
        .Select(f => CeilingNotes.Of(new HeightNote(page, f.Kind switch { DimensionKind.FloorToCeiling => "Ceiling", DimensionKind.FloorToPlate => "Plate", DimensionKind.FloorToStructure => "Structure AFF", _ => "Floor to floor" },
            decimal.Round(f.Feet, 4), $"{f.Text} ({f.BottomLabel} to {f.TopLabel})", sheet)
        { At = f.TextAt, Method = Method, Approximate = Tolerance.IsMatch(Vertical.Normal(f.Text)) }, f.TopLabel));

    // Room heights dimensioned storey over storey on a section: on one dimension line, room heights
    // stand apart by no more than a floor's thickness and at least one of them starts at a named floor. The ends
    // carry no words of their own. Window and door heights leave more than a floor between them, and a
    // dimension lettered as something else is never taken.
    // The ends are found at the edges of the ticks, so on small scales dimensions that touch seem up to .8 ft apart.
    const double ThinnestFloor = .9, ThickestFloor = 1.75;
    public static IEnumerable<HeightNote> Stacked(int page, string sheet, IReadOnlyList<VerticalDimension> found)
    {
        // Storeys dimensioned floor to floor touch each other: a dimension against another one is not taken as a room height.
        bool Touched(VerticalDimension f) => found.Any(o => !ReferenceEquals(o, f) && Math.Abs(o.X - f.X) <= .5 && o.Feet >= 6.5m && (Math.Abs(o.Bottom - f.Top) < ThinnestFloor * f.UnitsPerFoot || Math.Abs(o.Top - f.Bottom) < ThinnestFloor * f.UnitsPerFoot));
        var rooms = found.Where(f => f.Feet is >= 6.5m and <= 14 && f.Scale == "Consistent" && f.Purpose == null && !Touched(f)).OrderBy(f => f.X).ThenBy(f => f.Top).ToList();
        var used = new HashSet<VerticalDimension>(ReferenceEqualityComparer.Instance);
        foreach (var first in rooms)
        {
            if (!used.Add(first)) continue;
            var stack = new List<VerticalDimension> { first };
            foreach (var next in rooms.Where(r => !used.Contains(r) && Math.Abs(r.X - first.X) <= .5).OrderBy(r => r.Top))
                if ((next.Top - stack[^1].Bottom) / next.UnitsPerFoot is >= ThinnestFloor and <= ThickestFloor) { stack.Add(next); used.Add(next); }
            if (stack.Count < 2 || !stack.Any(f => f.BottomLabel?.StartsWith("Floor", StringComparison.Ordinal) == true)) continue;
            // Levels lettered at both ends of one of them: this line gives storeys from floor to floor, whatever is at the other ends.
            if (stack.Any(f => f.Kind == DimensionKind.FloorToFloor)) continue;
            foreach (var f in stack.Where(f => f.Kind == DimensionKind.Unlabelled && f.TopLabel == null))
                yield return new(page, "Ceiling", decimal.Round(f.Feet, 4), $"{f.Text} (floor to ceiling, one of {stack.Count} storeys dimensioned one over another)", sheet)
                { At = f.TextAt, Method = Method, Approximate = Tolerance.IsMatch(Vertical.Normal(f.Text)) };
        }
    }

    // The text stands on a horizontal dimension line: a line close under or over it (or through it), with a tick or
    // an arrowhead on that line on each side of the text.
    public static bool OnDimensionLine(TextPiece t, IReadOnlyList<Seg> horizontal, IReadOnlyList<Seg> slanted)
    {
        double h = Math.Max(t.H, t.Size);
        foreach (var y in horizontal.Where(s => Math.Abs(s.Mid.Y - t.At.Y) <= 1.6 * h && Math.Min(s.A.X, s.B.X) <= t.At.X + t.W && Math.Max(s.A.X, s.B.X) >= t.At.X - t.W).Select(s => s.Mid.Y).Distinct())
        {
            var ends = slanted.Where(d => Math.Abs(d.Mid.Y - y) <= .35 * d.Length + .15).Select(d => d.Mid.X).ToList();
            if (ends.Any(x => x < t.At.X && x > t.At.X - 200) && ends.Any(x => x > t.At.X && x < t.At.X + 200)) return true;
        }
        return false;
    }
    public static (List<Seg> Horizontal, List<Seg> Slanted) HorizontalLines(IReadOnlyList<Seg> strokes) =>
        (strokes.Where(s => IsHorizontal(s) && s.Length >= 1).ToList(), strokes.Where(s => s.Length is >= TickMin and <= TickMax && !IsHorizontal(s) && !IsVertical(s)).ToList());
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


// Ceiling heights tagged on a reflected ceiling plan: the finish over the height (GB over 3000, EX GWB over ±2440)
// or a height marked as one by its own sign (±9'-0", @ 2700, 8'-0" A.F.F.). Plain numbers are not taken: on the same
// sheets they are grid and fixture dimensions, room numbers and door sizes.
public static class CeilingTags
{
    static readonly Regex Title = new(@"\bRCP\b|\bCEILING PLANS?\b", RegexOptions.CultureInvariant), Reference = new(@"\b(?:SEE|REFER|PER|NOTES?)\b", RegexOptions.CultureInvariant);
    static readonly Regex Height = new(@"^(?<mark>\+\s*/\s*-|±|\+|@)?\s*(?:(?<ft>\d{1,2})'\s*-\s*(?<in>\d{1,2})(?:\s+(?<n>\d)/(?<d>[248]))?""|(?<mm>\d{4})(?<unit>\s?MM)?)\s*(?<after>\+\s*/\s*-|±|AFF)?$", RegexOptions.CultureInvariant);
    static readonly Regex Around = new(@"^(?:(?:EXISTING|EXIST|EXG|EX|XST'?G|NEW|PROPOSED|PAINTED|PTD) )+|(?: CEILING| CLG)$|(?<=[A-Z]{2})-?\d{1,2}[A-Z]?$| - [A-Z]$", RegexOptions.CultureInvariant);
    // What is hung or set at a height on the same sheets (PENDANT LIGHT over 7'-0" AFF, JOISTS @ 2400): that height is its own.
    static readonly Regex Fixture = new(@"\b(?:LIGHTS?|LIGHTING|LTG|FIXTURES?|PENDANTS?|SCONCES?|LUMINAIRES?|LAMPS?|CHANDELIERS?|EXIT|SIGNS?|SIGNAGE|SPRINKLERS?|HEADS?|DIFFUSERS?|GRILLES?|REGISTERS?|SPEAKERS?|CAMERAS?|SENSORS?|DETECTORS?|THERMOSTATS?|FANS?|HEATERS?|TRACKS?|CURTAINS?|DRAPERY|BLINDS?|VALANCE|MIRRORS?|SCREENS?|PROJECTORS?|DUCTS?|PIPES?|CONDUITS?|BEAMS?|HEADERS?|LINTELS?|JOISTS?|DOORS?|WINDOWS?|OPENINGS?|SILLS?|GLAZING|CABINETS?|MILLWORK|UPPERS|SHEL(?:F|VES|VING)|RAILS?|TILES?|PARTITIONS?|SPAC(?:ED|ING)|OC|O/C|CENTRES?|CENTERS?|MTD|MOUNT(?:ED|ING)?|HUNG|HANGERS?)\b", RegexOptions.NonBacktracking);
    // A type code (C1, GWB-1) means what the set's own legend says; without a legend entry its height is never applied.
    static readonly Regex Code = new(@"^(?:C-?\d{1,2}|[A-Z]{2,5}-\d{1,2}[A-Z]?)$", RegexOptions.CultureInvariant);
    internal static bool Hung(string line) => Fixture.IsMatch(line);
    // Other is the material when the text names one that is not drywall (CONC., WOOD): a ceiling, but not one to board.
    internal static string? Finish(string text, out string? other)
    {
        other = null;
        var s = Vertical.Normal(text).Trim('.', ',', '*', ' ');
        for (int i = 0; i < 3; i++) s = Around.Replace(s, "").Trim();
        if (Regex.IsMatch(s, @"^(?:GB|GWB|GYP(?:SUM)?(?: ?(?:BD|BOARD))?|DRYWALL|DW|PLASTER|C-?\d{1,2})$")) return "Ceiling"; // C1: a ceiling type of the sheet's own list
        if (Regex.IsMatch(s, @"^(?:CONC(?:RETE)?(?: CAP)?|SLAB|PLY(?:WOOD)?|WOOD|WD|METAL|MTL)$")) { other = CeilingNotes.Other(s); return "Ceiling"; }
        // The underside of a bare deck or structure: no ceiling at all.
        if (Regex.IsMatch(s, @"^(?:(?:MTL|METAL|STEEL|EXPOSED|EXP) DECK|(?:EXPOSED|EXP|OPEN TO) STRUCT(?:URE)?|EXPOSED)$")) return "Structure AFF";
        if (Regex.IsMatch(s, @"^(?:ACT|ATC|ACP|ACS|APC|APS|AP|T-?BAR|ACOUSTIC(?: TILE| PANEL)?)$")) return "Acoustic";
        // Named with other words (GWB SOFFIT, SUSPENDED T-BAR): still a bulkhead or an acoustic ceiling, never the drywall ceiling.
        if (s.Length > 30) return null;
        return Regex.IsMatch(s, @"\b(?:B'?HD|BH|B/H|BULKHEAD|DROPPED|SOFFIT)\b") ? "Bulkhead" : Regex.IsMatch(s, @"\b(?:ACT|T-?BAR|ACOUSTIC)\b") ? "Acoustic" : null;
    }
    // A sheet titled as a ceiling plan in lettering larger than its ordinary text.
    public static bool Sheet(IReadOnlyList<TextPiece> lines)
    {
        if (!lines.Any(l => l.Text.Length <= 70 && Title.IsMatch(Vertical.Normal(l.Text)))) return false;
        var sizes = lines.Select(l => l.Size).Order().ToArray();
        return lines.Any(l => l.Text.Length <= 70 && l.Size >= 1.2 * sizes[sizes.Length / 2] && Vertical.Normal(l.Text) is var t && Title.IsMatch(t) && !Reference.IsMatch(t));
    }
    public static IEnumerable<HeightNote> Read(int page, string sheet, IReadOnlyList<TextPiece> lines, IReadOnlyList<HeightNote> known, Func<IReadOnlyList<Seg>> strokes, bool codes = false)
    {
        (List<Seg> Horizontal, List<Seg> Slanted)? drawn = null;
        HashSet<Pt>? placed = null;
        List<(RoomMark Room, TextPiece Height)>? stacked = null;
        List<Seg>? filled = null;
        // The linework of a page takes time to read: once is enough for all its tags.
        IReadOnlyList<Seg>? all = null;
        IReadOnlyList<Seg> Lines() => all ??= strokes();
        foreach (var l in lines)
            if (CeilingNotes.Read(page, Vertical.Normal(l.Text), sheet, l.Text.Trim(), true) is { } tag && !known.Any(n => n.Page == page && n.At == l.At) && !CeilingNotes.Explained(tag, l, lines)) yield return At(tag with { At = l.At }, tag.Surface is "Ceiling" or "Acoustic" ? PointsAt(l, null, Lines()) : null);
        foreach (var v in Vertical.JoinFractions(lines))
        {
            if (v.Text.Length > 16 || v.H <= 0 || v.W <= v.H || Height.Match(Vertical.Normal(v.Text)) is not { Success: true } m) continue;
            decimal feet = Feet(m);
            if (feet is < 6.5m or > 20) continue;
            // The finish is the text right over the height, centred on it or starting at the same edge.
            double h = v.H;
            var over = lines.Where(t => v.At.Y - t.At.Y > .7 * h && v.At.Y - t.At.Y < 2.6 * h && t.W > 0
                && (Math.Abs(t.At.X - v.At.X) <= 1.2 * h || Math.Abs(t.At.X - t.W / 2 - v.At.X + v.W / 2) <= 1.2 * h)).OrderBy(t => v.At.Y - t.At.Y).FirstOrDefault();
            string? other = null, surface = over == null ? null : Finish(over.Text, out other);
            string mark = m.Groups["mark"].Value, after = m.Groups["after"].Value;
            // A plus alone is a level sign on metric drawings (+4879); over feet and inches it is a height above the floor.
            bool marked = mark.Length > 0 && !(mark == "+" && m.Groups["mm"].Success) || after.Length > 0 || m.Groups["unit"].Success;
            // Any other code over the height: only the set's own list of ceiling types can say what it is. Codes asks for these as well.
            string? type = codes && surface == null && over != null ? CeilingNotes.TypeCode(over.Text) : null;
            // A height under a room's number, or beside the round mark with two black quarters that stands for a level: on a ceiling plan both are the ceiling's.
            var under = surface == null ? (stacked ??= RoomLinks.Stacked(lines, IsHeight, false)).FirstOrDefault(r => r.Height.At == v.At).Room : null;
            bool quartered = surface == null && under == null && !marked && Quartered(v, filled ??= Lines().Where(s => s.Filled).ToList());
            // Or in a box of its own. Four digits alone in a box can be the number of a room.
            bool boxed = surface == null && under == null && !quartered && (m.Groups["ft"].Success || m.Groups["unit"].Success) && RoomLinks.Boxed(v, Lines());
            marked |= quartered || boxed;
            bool coded = surface == null && !marked && under == null && !(placed ??= CeilingNotes.Placed(lines, t => t.Text.Length <= 16 && t.H > 0 && t.W > t.H && Height.IsMatch(Vertical.Normal(t.Text)))).Contains(v.At);
            if (coded && type == null) continue;
            // The sample in a legend says what the two lines of such a mark are.
            if (under != null && lines.Any(t => t.At.X > v.At.X && t.At.X - v.At.X <= 30 * h && Math.Abs(t.At.Y - v.At.Y) <= h && Regex.IsMatch(Vertical.Normal(t.Text), @"^(?:CEILING|CLG) (?:HEIGHT|HT)"))) continue;
            if (surface == null && Dimensions.LetteredWith(v, lines).Any(t => Fixture.IsMatch(Vertical.Normal(t.Text)))) continue;
            // Nothing but a height is printed with A.F.F.: the lines of a ceiling grid behind it are no dimension lines.
            if (surface == null && under == null && !quartered && !boxed && after != "AFF" && Dimensions.OnDimensionLine(v, (drawn ??= Dimensions.HorizontalLines(Lines())).Horizontal, drawn.Value.Slanted)) continue;
            if (known.Any(n => n.Page == page && Math.Abs(n.Feet - feet) < .001m && n.At is Pt at && at.Distance(v.At) <= 4 * h)) continue;
            var note = new HeightNote(page, coded ? "Finish tag" : surface ?? "Ceiling", feet, (under != null ? under + " " : surface == null && !coded ? "ceiling plan tag " : over!.Text.Trim() + " ") + v.Text.Trim(), sheet)
            {
                At = v.At, Mark = under, Unit = m.Groups["mm"].Success && !m.Groups["unit"].Success ? Vertical.MillimetresInferred : null,
                Tag = surface != null && Vertical.Normal(over!.Text) is var code && Code.IsMatch(code) ? code : type,
                Approximate = mark is not ("" or "+" or "@") || after is not ("" or "AFF"),
                Finish = surface == null ? CeilingNotes.NotKnown : other
            };
            if (!CeilingNotes.Explained(note, v, lines)) yield return At(note, note.Surface is "Ceiling" or "Acoustic" ? PointsAt(v, over, Lines()) : null);
        }
    }
    // On any other plan: a height under the name and the number of a room, the same way at three rooms or more (CUST. over 108 over 9'-0").
    public static IEnumerable<HeightNote> UnderRooms(int page, string sheet, IReadOnlyList<TextPiece> lines, IReadOnlyList<HeightNote> known)
    {
        foreach (var (room, v) in RoomLinks.Stacked(lines, IsHeight, true))
        {
            var m = Height.Match(Vertical.Normal(v.Text));
            if (known.Any(n => n.At is Pt at && at.Distance(v.At) <= 4 * v.H)) continue;
            yield return new HeightNote(page, "Ceiling", Feet(m), room + " " + v.Text.Trim(), sheet)
            {
                At = v.At, Mark = room, Unit = m.Groups["mm"].Success && !m.Groups["unit"].Success ? Vertical.MillimetresInferred : null,
                Approximate = m.Groups["mark"].Value is not ("" or "+" or "@") || m.Groups["after"].Value is not ("" or "AFF"), Finish = CeilingNotes.NotKnown
            };
        }
    }
    static decimal Feet(Match m) => m.Groups["mm"].Success ? int.Parse(m.Groups["mm"].Value, CultureInfo.InvariantCulture) / 304.8m
        : int.Parse(m.Groups["ft"].Value, CultureInfo.InvariantCulture) + (int.Parse(m.Groups["in"].Value, CultureInfo.InvariantCulture)
            + (m.Groups["n"].Success ? decimal.Parse(m.Groups["n"].Value, CultureInfo.InvariantCulture) / int.Parse(m.Groups["d"].Value, CultureInfo.InvariantCulture) : 0)) / 12;
    // 9'-0" or 2700 by itself, from 7 ft (1981 mm) up to 20 ft.
    static bool IsHeight(TextPiece t) => t.Text.Length <= 16 && Height.Match(Vertical.Normal(t.Text)) is { Success: true } m && m.Groups["mark"].Value != "+"
        && (m.Groups["mm"].Success ? int.Parse(m.Groups["mm"].Value, CultureInfo.InvariantCulture) is >= 1981 and <= 6096 : int.Parse(m.Groups["ft"].Value, CultureInfo.InvariantCulture) is >= 7 and < 20);
    // The sign for a level: a circle with two opposite quarters filled in, their corners at its middle. Four filled lines of one length run
    // from there, left, right, up and down. The starting point of a ceiling grid is drawn alike, but has no height beside it.
    static bool Quartered(TextPiece v, IReadOnlyList<Seg> strokes)
    {
        double h = v.H;
        var near = strokes.Where(s => s.Length <= 2.5 * h && Math.Abs(s.Mid.X - v.At.X) <= v.W / 2 + 4 * h && Math.Abs(s.Mid.Y - v.At.Y) <= 4 * h && (Math.Abs(s.Dx) <= .05 * h || Math.Abs(s.Dy) <= .05 * h)).ToList();
        foreach (var middle in near.SelectMany(s => new[] { s.A, s.B }).Distinct())
        {
            if (Math.Abs(middle.X - v.At.X) > v.W / 2 + 3 * h || Math.Abs(middle.Y - v.At.Y) > 3 * h) continue;
            // Some programs fill the quarters strip by strip: the side is then a chain of short lines.
            double Arm(int x, int y)
            {
                var end = middle;
                for (int i = 0; i < 40; i++)
                {
                    var next = near.SelectMany(s => new[] { (From: s.A, To: s.B), (From: s.B, To: s.A) }).Where(e => e.From.Distance(end) <= .06 * h
                        && (x == 0 ? Math.Abs(e.To.X - middle.X) <= .06 * h && (e.To.Y - end.Y) * y > .02 * h : Math.Abs(e.To.Y - middle.Y) <= .06 * h && (e.To.X - end.X) * x > .02 * h)).Select(e => (Pt?)e.To).MaxBy(t => t!.Value.Distance(end));
                    if (next is not Pt far) break;
                    end = far;
                }
                return end.Distance(middle);
            }
            var arms = new[] { Arm(1, 0), Arm(-1, 0), Arm(0, 1), Arm(0, -1) };
            if (arms.Min() >= .4 * h && arms.Max() <= 1.2 * arms.Min()) return true;
        }
        return false;
    }
    // Only a drywall height is doubted for its line (Pointed). Where the line of another tag ends is kept as well: it says which room the tag is for.
    static HeightNote At(HeightNote n, Pt? end) => end == null ? n : n with { Pointed = Drywall(n), PointsAt = end };
    static bool Drywall(HeightNote n) => n.Surface == "Ceiling" && n.Finish == null;
    // GWB 2100 as one text, read by its words (CeilingNotes.CeilingBoard): the same tag as GWB over 2100, so its arrow counts the same.
    public static bool Board(HeightNote n) => Drywall(n) && n.At != null && CeilingNotes.BoardAlone(Vertical.Normal(n.Line));
    public static bool Led(HeightNote n) => Board(n) || n.Surface == "Acoustic" && n.HasValue && n.At != null;
    public static HeightNote Arrow(HeightNote n, IReadOnlyList<TextPiece> lines, IReadOnlyList<Seg> strokes) => lines.FirstOrDefault(l => l.At == n.At) is { } piece ? At(n, PointsAt(piece, null, strokes)) : n;
    // True when a line starts at the tag, straight or with one bend, and ends in a filled arrowhead or a filled dot somewhere else.
    // The result is where it ends.
    static Pt? PointsAt(TextPiece value, TextPiece? over, IReadOnlyList<Seg> strokes)
    {
        double h = value.H;
        if (h <= 0) return null;
        var parts = over == null ? new[] { value } : [value, over];
        // The outline drawn around a tag stands a little off its lettering.
        double left = parts.Min(p => p.At.X - p.W / 2) - 3 * h, right = parts.Max(p => p.At.X + p.W / 2) + 3 * h, top = parts.Min(p => p.At.Y - p.H / 2) - h, bottom = parts.Max(p => p.At.Y + p.H / 2) + h;
        double Off(Pt p) => Math.Max(Math.Max(left - p.X, p.X - right), Math.Max(top - p.Y, p.Y - bottom));
        // A narrow filled triangle in line with the end of the line, which stops at its tip or at the middle of its short side.
        // The stipple of a drywall ceiling is made of small filled triangles too: those lie any way.
        bool Head(Pt from, Pt end)
        {
            double run = from.Distance(end);
            // A leader reaches a place nearby. A line across the sheet only happens to pass the tag.
            if (Off(end) < .5 * h || run < h || run > 40 * h) return false;
            // A round dot on the end of a level or upright line is given as the one slanted stroke across it, joined to nothing (Linework).
            if (strokes.Any(s => s.Filled && s.Mid.Distance(end) <= .2 * h && s.Length >= .3 * h && s.Length <= 1.5 * h && Math.Abs(s.Dx + s.Dy) <= .02 * s.Length
                // The starting point of a ceiling grid is a circle with two filled quarters, whose sides meet in its middle.
                && !strokes.Any(o => o.Filled && Math.Min(o.A.Distance(s.Mid), o.B.Distance(s.Mid)) <= .2 * s.Length)
                && !strokes.Any(o => o != s && o.Filled && new[] { o.A, o.B }.Any(p => p.Distance(s.A) <= .02 || p.Distance(s.B) <= .02)))) return true;
            var by = strokes.Where(s => s.Filled && s.Length <= 2 * h && Math.Min(s.A.Distance(end), s.B.Distance(end)) <= 2.1 * h).Distinct().ToList();
            // Some programs draw only two sides of the triangle, and the filling closes it: the third side is added.
            bool Free(Pt p) => by.Count(s => s.A == p || s.B == p) == 1;
            by.AddRange(by.SelectMany(a => by.Where(b => a.B == b.A && a.A != b.B && Free(a.A) && Free(b.B)).Select(b => new Seg(a.A, b.B, true))).ToList());
            var sides = by.Where(s => s.Length > .5 * h && s.Length <= 2 * h).SelectMany(s => new[] { (Tip: s.A, Back: s.B), (Tip: s.B, Back: s.A) }).ToList();
            foreach (var (tip, one) in sides)
                foreach (var (_, two) in sides.Where(t => t.Tip.Distance(tip) <= .05 * h && t.Back.Distance(one) is var wide && wide > .1 * h && wide <= .7 * tip.Distance(one)))
                {
                    var back = new Pt((one.X + two.X) / 2, (one.Y + two.Y) / 2);
                    double length = back.Distance(tip);
                    if (Math.Min(tip.Distance(end), back.Distance(end)) <= .1 * h && ((tip.X - back.X) * (end.X - from.X) + (tip.Y - back.Y) * (end.Y - from.Y)) / (length * run) > .97) return true;
                }
            return false;
        }
        // A leader makes for the lettering. A wall line or a hatch line beside the tag runs past it.
        bool Aims(Pt near, Pt far)
        {
            double run = near.Distance(far), x = (near.X - far.X) / run, y = (near.Y - far.Y) / run;
            for (double on = 0; on <= right - left; on += .25 * h)
                if (new Pt(near.X + on * x, near.Y + on * y) is var p && parts.Any(t => Math.Abs(p.X - t.At.X) <= t.W / 2 && Math.Abs(p.Y - t.At.Y) <= t.H)) return true;
            return false;
        }
        IEnumerable<(Pt Near, Pt Far)> From(Func<Pt, bool> near) => strokes.Where(s => !s.Filled && s.Length > .4 * h).SelectMany(s => new[] { (s.A, s.B), (s.B, s.A) }).Where(e => near(e.Item1));
        foreach (var (at, far) in From(p => Off(p) <= 0))
            if (Aims(at, far) && (Head(at, far) ? far : From(p => p.Distance(far) <= .2 * h).Where(e => Head(far, e.Far)).Select(e => (Pt?)e.Far).FirstOrDefault()) is Pt end) return end;
        return null;
    }
}
