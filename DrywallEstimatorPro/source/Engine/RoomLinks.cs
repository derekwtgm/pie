using System.Text.RegularExpressions;
namespace Drywall;

// A room as a sheet marks it: its number with its name over, under or beside it (WOMEN over 203), or a name alone.
public sealed record RoomMark(string? Number, string Name, Pt At, double Size)
{
    public override string ToString() => $"{Number} {Name}".Trim();
}

// Brings a ceiling height printed on another sheet (a ceiling plan, a room finish schedule) to the room it is for: by the room's number and
// name, or by laying the two sheets over one another. What cannot be told apart gives no height, and the row says why.
public static class RoomLinks
{
    static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    // 203, M102, 104A, B-12, 1.05, 2-114. 2438mm is a height, 145SF an area.
    static readonly Regex Digits = new(@"^(?!\d+ ?(?:MM|SF|SM)$)(?:(?:ROOM|RM|#) ?)?(?<n>[A-Z]{0,2}-?\d{2,4}[A-Z]{0,2}(?:[.-]\d{1,3}[A-Z]?)?|\d{1,2}[.-]\d{2,3}[A-Z]?)$", RegexOptions.CultureInvariant, Limit);
    static readonly Regex Both = new(@"^(?:(?<n>[A-Z]?-?\d{3}[A-Z]?)(?: ?- ?| )(?<name>[A-Z].*)|(?<name>[A-Z].*?)(?: ?- ?| #?)(?<n>[A-Z]?\d{3}[A-Z]?))$", RegexOptions.CultureInvariant, Limit);
    static readonly Regex Letters = new(@"^(?=(?:.*[A-Z]){2})[A-Z][A-Z0-9 .,'&/()#+-]{1,34}$", RegexOptions.CultureInvariant, Limit);
    // Words on a plan that name no room: what a detail mark, a dimension, a note or a title block says beside its number.
    static readonly Regex NoRoom = new(@"\b(?:TYP|TYPICAL|SIM|SIMILAR|UP|DN|DOWN|EQ|SEE|SCALE|NOTES?|ELEV(?:ATION)?|DWG|DRAWINGS?|SHEET|DETAILS?|SECTIONS?|PLANS?|REF|REV|REVISIONS?|DATE|PROJECT|JOB|NO|WALLS?|DOORS?|WINDOWS?|RATED|HOURS?|HRS?|SF|SQ|SQFT|CLG|CEILINGS?|AFF|GWB|GYP|ACT|" +
        @"BY|FE|FEC|FD|EXIT|AREA OF|OF|TO|FROM|THE|ALIGN|MATCH|LINE|OPENING|VERIFY|NEW|REMOVE|EXISTING TO|PHONE|FAX|SUITE \d+|AVE(?:NUE)?|STREET|ST|ROAD|RD|OPEN|FFE|FF|TOS|TOC|MIN|MAX|CLR|CLEAR|HIGH|WIDE|LONG|PAINT|TILE|CARPET|CONC(?:RETE)?|WOOD|STUDS?|O/C|OC|OCC(?:UPANTS?)?|LOAD|FORM|BOX|FLOOR|LEVEL|BLDG|BUILDING)\b|\d{3}|, [A-Z]{2}\b", RegexOptions.CultureInvariant, Limit);
    // Names that say by themselves that a room is meant, so that they count without a number too (house plans).
    static readonly Regex Alone = new(@"^(?:(?:PRIMARY|PRINCIPAL|MASTER|M|GUEST|MAIN|UPPER|LOWER|REAR|FRONT|GREAT|MENS?|WOMENS?|STAFF|PUBLIC|HALF|FULL|OPEN|FORMAL) )?(?:BED ?(?:ROOM|RM)|BDRM|BATH ?(?:ROOM|RM)?|BATH|EN ?-?SUITE|WASH ?ROOM|POWDER(?: (?:ROOM|RM))?|PWDR|PDWR|KITCHEN(?:ETTE)?|LIVING(?: (?:ROOM|RM))?|DINING(?: (?:ROOM|RM))?|FAMILY(?: (?:ROOM|RM))?|GREAT(?: (?:ROOM|RM))|OFFICE|STUDY|DEN|LIBRARY|LAUNDRY(?: (?:ROOM|RM))?|GARAGE|FOYER|ENTRY|MUD ?(?:ROOM|RM)|PANTRY|HALL(?:WAY)?|CORRIDOR|LOBBY|VESTIBULE|STORAGE|MECH(?:ANICAL)?(?: (?:ROOM|RM))?|CLOSET|WIC|W I C|RECEPTION|WAITING|TOILET|MEN|WOMEN|BREAK ?(?:ROOM|RM)|CONFERENCE|NOOK|LOFT|BONUS(?: ROOM)?|REC(?:REATION)?(?: ROOM)?|GYM|SITTING(?: ROOM)?)(?: ?#?\d{1,2})?$", RegexOptions.CultureInvariant, Limit);

    static double Left(TextPiece t) => t.At.X - t.W / 2;
    static bool Level(TextPiece t) => t.W > 0 && t.H > 0 && t.W >= .8 * t.H;
    static string Name(string text) => Vertical.Normal(text).Trim('.', ',', '-', ' ', '(', ')');
    static bool Room(string name) => Letters.IsMatch(name) && !NoRoom.IsMatch(name);
    static bool Centred(TextPiece a, TextPiece b, double h) => Math.Abs(a.At.X - b.At.X) <= 1.2 * h || Math.Abs(Left(a) - Left(b)) <= .8 * h;

    // The numbered rooms of a page, and the names that stand alone. Lettering is compared by its height: the width of a thin letter says nothing.
    public static List<RoomMark> Marks(IReadOnlyList<TextPiece> lines)
    {
        var result = new List<RoomMark>();
        var texts = lines.Where(l => Level(l) && l.Text.Length <= 40).Select(l => (Piece: l, Text: Name(l.Text))).ToList();
        var names = texts.Where(t => Room(t.Text)).OrderBy(t => t.Piece.At.Y).ToList();
        var used = new HashSet<TextPiece>();
        foreach (var (piece, text) in texts)
        {
            if (Digits.Match(text) is not { Success: true } m)
            {
                if (Both.Match(text) is { Success: true } b && Room(Name(b.Groups["name"].Value))) { used.Add(piece); result.Add(new(b.Groups["n"].Value, Name(b.Groups["name"].Value), piece.At, piece.H)); }
                continue;
            }
            // The name stands right over the number or right under it, on one line or on several. The nearer one counts.
            double h = piece.H;
            (TextPiece Piece, string Text)? Next(TextPiece from, int way, double most) => names.Where(n => n.Piece != from && (n.Piece.At.Y - from.At.Y) * way is var off && off > .6 * h && off <= most * h
                && n.Piece.H >= .6 * h && n.Piece.H <= 2 * h && Centred(n.Piece, from, h)).OrderBy(n => Math.Abs(n.Piece.At.Y - from.At.Y)).Select(n => ((TextPiece, string)?)n).FirstOrDefault();
            var over = Next(piece, -1, 3.6); var under = Next(piece, 1, 2.6);
            int up = over is { } o && (under is not { } u || piece.At.Y - o.Piece.At.Y <= u.Piece.At.Y - piece.At.Y + .2 * h) ? -1 : 1;
            if ((up < 0 ? over : under) is not { } first) continue;
            // OFFICE over 101 over 145: the number next to the name is the room's, the other its area or how many people it holds.
            if (texts.Any(t => (t.Piece.At.Y - first.Piece.At.Y) * -up > .3 * h && (piece.At.Y - t.Piece.At.Y) * -up > .3 * h && Digits.IsMatch(t.Text) && Centred(t.Piece, piece, h))) continue;
            var parts = new List<(TextPiece Piece, string Text)> { first };
            while (parts.Count < 3 && Next(parts[^1].Piece, up, 2.4) is { } more && Math.Abs(more.Piece.H - first.Piece.H) <= .25 * first.Piece.H) parts.Add(more);
            foreach (var p in parts) used.Add(p.Piece);
            if (up < 0) parts.Reverse();
            result.Add(new(m.Groups["n"].Value, string.Join(" ", parts.Select(p => p.Text)), piece.At, h));
        }
        result.AddRange(names.Where(n => !used.Contains(n.Piece) && Alone.IsMatch(n.Text)).Select(n => new RoomMark(null, n.Text, n.Piece.At, n.Piece.H)));
        return result;
    }

    // The room a line of a schedule is for, from the cells under its room headings.
    internal static RoomMark? Mark(IReadOnlyList<string> cells, TextPiece at)
    {
        string? number = null; var names = new List<string>();
        foreach (var text in cells.Select(Name))
            if (Digits.Match(text) is { Success: true } m && number == null) number = m.Groups["n"].Value;
            else if (Both.Match(text) is { Success: true } b && number == null) { number = b.Groups["n"].Value; names.Add(Name(b.Groups["name"].Value)); }
            else if (text.Count(char.IsLetter) >= 2) names.Add(text);
        return number == null && names.Count == 0 ? null : new(number, string.Join(" ", names), at.At, at.H);
    }

    // Heights lettered under a room's number (M102 over 8'-6", or 103 over 9'-0" with boxes for the finishes between them). One such pair can be
    // anything. Three rooms marked alike are the drawing's way of giving its ceiling heights.
    public static List<(RoomMark Room, TextPiece Height)> Stacked(IReadOnlyList<TextPiece> lines, Func<TextPiece, bool> height, bool named)
    {
        var result = new List<(RoomMark, TextPiece)>();
        var heights = lines.Where(l => Level(l) && height(l)).ToList();
        if (heights.Count < 3) return result;
        var numbers = lines.Where(l => Level(l) && l.Text.Length <= 12 && Digits.IsMatch(Name(l.Text))).ToList();
        var marks = Marks(lines).Where(m => m.Number != null).ToList();
        foreach (var v in heights)
        {
            double h = v.H;
            var over = lines.Where(n => n != v && Level(n) && v.At.Y - n.At.Y is var off && off > .7 * h && off <= 4.5 * h && Math.Abs(n.At.X - v.At.X) <= (n.W + v.W) / 2).MaxBy(n => n.At.Y);
            if (over == null || !numbers.Contains(over) || Math.Abs(over.At.X - v.At.X) > 1.2 * h || Math.Abs(over.H - v.H) > .35 * h) continue;
            var mark = marks.FirstOrDefault(m => m.At == over.At);
            // P12 over 8'-0" is a lamp and how high it hangs. Without a name, two digits are no room.
            if (mark == null && (named || over.Text.Count(char.IsDigit) < 3)) continue;
            result.Add((mark ?? new(Digits.Match(Name(over.Text)).Groups["n"].Value, "", over.At, over.H), v));
        }
        // One height over another is a column of a schedule.
        result.RemoveAll(r => heights.Any(t => t != r.Item2 && Math.Abs(t.At.X - r.Item2.At.X) <= 1.2 * r.Item2.H && Math.Abs(t.At.Y - r.Item2.At.Y) <= 4 * r.Item2.H));
        // The same way at three rooms or more.
        return result.Where(r => result.Where(o => Math.Abs(o.Item2.At.Y - o.Item1.At.Y - r.Item2.At.Y + r.Item1.At.Y) <= .3 * r.Item2.H).Select(o => o.Item1.Number).Distinct().Count() >= 3).ToList();
    }

    // One page as far as rooms can be told by it. The words come from the drawing; Strokes is asked only where a number stands without a name.
    public sealed class Sheet(int page, IReadOnlyList<TextPiece> lines, string? level, Func<IReadOnlyList<Seg>>? strokes = null)
    {
        public int Page => page;
        public IReadOnlyList<TextPiece> Lines => lines;
        public IReadOnlyList<Seg> Strokes => drawn ??= strokes?.Invoke() ?? [];
        IReadOnlyList<Seg>? drawn;
        public List<RoomMark> Marks => marks ??= RoomLinks.Marks(lines);
        List<RoomMark>? marks;
        public List<GridLine> Grid => grid ??= Bubbles(lines);
        List<GridLine>? grid;
        public bool CeilingPlan => ceiling ??= CeilingTags.Sheet(lines);
        bool? ceiling;
        List<string> Titles => titles ??= [.. Large(lines)];
        List<string>? titles;
        public string[] Storeys => storeys ??= [.. (level == null ? Titles.SelectMany(t => StoreyName.Matches(t).Select(m => m.Value)) : [level]).Select(Storey).Distinct()];
        string[]? storeys;
        string[] Buildings => buildings ??= [.. Titles.SelectMany(t => HeightResolver.Identity(t).Units).Distinct()];
        string[]? buildings;
        // Existing and demolition plans show ceilings that will not be there. A sheet that shows the new work as well counts as new.
        public string Phase => phase ??= Titles.Where(OfPlan).ToList() is { Count: > 0 } plans && plans.All(t => Old.IsMatch(t) && !New.IsMatch(t)) ? plans.All(t => Demolition.IsMatch(t)) ? "demolition" : "existing" : "new";
        string? phase;
        // The floor plan and the ceiling plan of one storey, drawn on one sheet for the same work.
        public bool Both => CeilingPlan && Storeys.Length <= 1 && Buildings.Length <= 1 && !Titles.Any(t => OfPlan(t) && Old.IsMatch(t) && !New.IsMatch(t));
        // What the titles say must not disagree. A sheet that says nothing disagrees with none.
        public bool Agrees(Sheet other) => (Storeys.Length == 0 || other.Storeys.Length == 0 || Storeys.Intersect(other.Storeys).Any())
            && (Buildings.Length == 0 || other.Buildings.Length == 0 || Buildings.Intersect(other.Buildings).Any()) && Phase == other.Phase;
    }
    static readonly Regex StoreyName = new(@"\b(?:BASEMENT|CELLAR|(?:GROUND|MAIN|FIRST|SECOND|THIRD|FOURTH|FIFTH|SIXTH|UPPER|LOWER|\d{1,2}(?:ST|ND|RD|TH)) (?:FLOOR|LEVEL|STOREY|STORY)|(?:LEVEL|FLOOR) \d{1,2})\b", RegexOptions.CultureInvariant, Limit);
    static readonly Regex PlanWord = new(@"\b(?:PLANS?|RCP(?:'?S)?)\b", RegexOptions.CultureInvariant), Old = new(@"\b(?:EXISTING|EXIST|EX|DEMO(?:LITION)?|REMOVALS?|AS-BUILT)\b", RegexOptions.CultureInvariant),
        New = new(@"\b(?:NEW|PROPOSED|CONSTRUCTION|RENOVATION)\b", RegexOptions.CultureInvariant), Demolition = new(@"\b(?:DEMO(?:LITION)?|REMOVALS?)\b", RegexOptions.CultureInvariant);
    // FIRST FLOOR - DEMOLITION is the title of a plan too.
    static bool OfPlan(string title) => PlanWord.IsMatch(title) || StoreyName.IsMatch(title);
    // FIRST FLOOR, 1ST FLOOR and LEVEL 1 are one storey. MAIN and GROUND stay names of their own: they can be the first floor or the one below it.
    static string Storey(string name)
    {
        var words = Vertical.Normal(name).Split(' ');
        int nth = Array.IndexOf(["", "FIRST", "SECOND", "THIRD", "FOURTH", "FIFTH", "SIXTH"], words[0]);
        var number = nth > 0 ? nth.ToString() : Regex.Match(name, @"\d{1,2}").Value;
        return number.Length > 0 ? "LEVEL " + number.TrimStart('0') : words[0];
    }
    // Titles: lettering well above the ordinary text of the sheet.
    static IEnumerable<string> Large(IReadOnlyList<TextPiece> lines)
    {
        var heights = lines.Where(l => l.W > l.H && l.H > 0).Select(l => l.H).Order().ToArray();
        return heights.Length == 0 ? [] : lines.Where(l => l.W > l.H && l.Text.Length <= 70 && l.H >= 1.2 * heights[heights.Length / 2]).Select(l => Vertical.Normal(l.Text)).Where(t => !Elsewhere.IsMatch(t));
    }
    static readonly Regex Elsewhere = new(@"\b(?:SEE|REFER|PER|NOTES?|KEY)\b", RegexOptions.CultureInvariant), Bubble = new(@"^(?:[A-Z]{1,2}|\d{1,2}|[A-Z]?\.?\d{1,2}|[A-Z0-9]{1,2}\.\d)$", RegexOptions.CultureInvariant);
    // The marks of the building's grid: letters or small numbers, three or more different ones in a row across the sheet or in a column up it.
    public sealed record GridLine(bool Across, IReadOnlyList<(string Label, double At)> Marks);
    static List<GridLine> Bubbles(IReadOnlyList<TextPiece> lines)
    {
        // The letters and numbers along the border divide the sheet, not the building.
        double low = lines.Count == 0 ? 0 : lines.Max(l => l.At.Y);
        var small = lines.Where(l => l.H > 0 && l.At.X is > 25 and < 975 && l.At.Y > 22 && l.At.Y < low - 22 && l.Text.Length <= 4 && Bubble.IsMatch(Vertical.Normal(l.Text))).Select(l => (Label: Vertical.Normal(l.Text), l.At)).ToList();
        var result = new List<GridLine>();
        foreach (bool across in new[] { true, false })
            foreach (var row in small.GroupBy(l => Math.Round((across ? l.At.Y : l.At.X) * 2)))
            {
                var marks = row.Select(l => (l.Label, At: across ? l.At.X : l.At.Y)).ToList();
                // A label twice in one line is no grid mark: those are key notes and light types.
                marks = marks.GroupBy(m => m.Label).Where(g => g.Count() == 1).Select(g => g.First()).ToList();
                if (marks.Count >= 3 && marks.Max(m => m.At) - marks.Min(m => m.At) >= 60) result.Add(new(across, marks));
            }
        return result;
    }

    // One sheet laid over another: how a place on the first is found on the second. Shared are the places on the first that both show.
    // Exact is set when the walls drawn on both sheets fall on one another too.
    public sealed record Overlay(double Scale, double X, double Y, IReadOnlyList<Pt> Shared)
    {
        public bool Exact { get; init; }
        public Pt Back(Pt there) => new((there.X - X) / Scale, (there.Y - Y) / Scale);
        // Outside the marks that both sheets show, another plan on the same sheet may begin.
        public bool Covers(Pt p)
        {
            double wide = Shared.Max(s => s.X) - Shared.Min(s => s.X), high = Shared.Max(s => s.Y) - Shared.Min(s => s.Y), off = 30 + .1 * Math.Max(wide, high);
            return p.X >= Shared.Min(s => s.X) - off && p.X <= Shared.Max(s => s.X) + off && p.Y >= Shared.Min(s => s.Y) - off && p.Y <= Shared.Max(s => s.Y) + off;
        }
    }
    // A room's name is often lettered a little beside the place it has on the other sheet, to keep clear of the lights.
    const double Near = 7;
    public static List<Overlay> Lay(Sheet plan, Sheet other)
    {
        var pairs = new List<(Pt A, Pt B, bool Numbered)>();
        // Two plans on one sheet: every room stands at two places, well apart.
        bool one = plan.Page == other.Page;
        foreach (var here in plan.Marks.GroupBy(m => m.Number ?? m.Name))
        {
            var there = other.Marks.Where(m => m.Number == null == (here.First().Number == null) && (m.Number ?? m.Name) == here.Key).ToList();
            if (here.Count() * there.Count <= 16) pairs.AddRange(here.SelectMany(a => there.Where(b => (a.Number == null || Same(a.Name, b.Name)) && (!one || a.At.Distance(b.At) >= 60)).Select(b => (a.At, b.At, a.Number != null))));
        }
        if (pairs.Count < 2) return [];
        // Rooms with the number of a room on the other sheet, but another name.
        var renamed = plan.Marks.Where(m => m.Number != null && m.Name != "").GroupBy(m => m.Number).Where(g => g.Count() == 1).Select(g => g.First())
            .SelectMany(m => other.Marks.Where(o => o.Number == m.Number).ToList() is [{ Name: not "" } only] && !Same(m.Name, only.Name) ? new[] { (A: m.At, B: only.At, true) } : []).ToList();
        if (pairs.Count > 500) pairs = pairs.Take(500).ToList();
        var result = new List<Overlay>();
        while (result.Count < 4 && ((result.Count == 0 ? ByGrid(plan, other, pairs) : null) ?? ByNames(pairs)) is { } best)
        {
            // More rooms at their places with another name than with the same one: the sheets show two states of the building, before the work and after.
            int agree = pairs.Where(p => p.Numbered && best.Used.Contains(p.A)).Select(p => p.A).Distinct().Count(), differ = renamed.Count(p => Off(p, best.Overlay.Scale, best.Overlay.X, best.Overlay.Y) <= 60);
            if (differ <= agree || differ < 3) result.Add(Fitted(best.Overlay, plan, other));
            pairs.RemoveAll(p => best.Used.Contains(p.A));
        }
        return result;
    }
    static double Middle(IEnumerable<double> values) { var v = values.Order().ToArray(); return v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) / 2; }
    static double Off((Pt A, Pt B, bool Numbered) p, double s, double x, double y) => new Pt(p.A.X * s + x, p.A.Y * s + y).Distance(p.B);
    // The marks of a grid stand at the same distances on both sheets, though the row of marks itself can be nearer to the building on one of
    // them: a row says how far the sheet is moved across, a column how far up. Every storey has the same grid, so two numbered rooms have to
    // bear it out. Their names can stand well beside the room, with a line to it.
    static (Overlay Overlay, HashSet<Pt> Used)? ByGrid(Sheet plan, Sheet other, List<(Pt A, Pt B, bool Numbered)> pairs)
    {
        (int Count, double S, double Shift, double From, double To) Line(bool across, double? scale)
        {
            (int Count, double S, double Shift, double From, double To) best = default;
            foreach (var a in plan.Grid.Where(g => g.Across == across))
                foreach (var b in other.Grid.Where(g => g.Across == across))
                {
                    var same = a.Marks.Join(b.Marks, m => m.Label, m => m.Label, (m, n) => (Here: m.At, There: n.At)).ToList();
                    if (same.Count < 3 || same.Count < best.Count) continue;
                    for (int i = 0; i < same.Count; i++)
                        for (int j = i + 1; j < same.Count; j++)
                        {
                            double wide = same[j].Here - same[i].Here, s = (same[j].There - same[i].There) / wide;
                            if (Math.Abs(wide) < 40 || s is < .24 or > 4.1 || scale is double t && Math.Abs(s - t) > .02 * t) continue;
                            double shift = same[i].There - s * same[i].Here;
                            var on = same.Where(m => Math.Abs(m.Here * s + shift - m.There) <= 1).ToList();
                            if (on.Count >= 3 && on.Count > best.Count) best = (on.Count, s, Middle(on.Select(m => m.There - s * m.Here)), on.Min(m => m.Here), on.Max(m => m.Here));
                        }
                }
            return best;
        }
        var x = Line(true, null); var y = Line(false, x.Count >= 3 ? x.S : null);
        if (x.Count < 3 || y.Count < 3) return null;
        var used = pairs.Where(p => p.Numbered && Off(p, x.S, x.Shift, y.Shift) <= 60).ToList();
        if (used.Select(p => p.A).Distinct().Count() < 2) return null;
        return (new(x.S, x.Shift, y.Shift, [new(x.From, y.From), new(x.To, y.To)]) { Exact = true }, used.Select(p => p.A).ToHashSet());
    }
    static (Overlay Overlay, HashSet<Pt> Used)? ByNames(List<(Pt A, Pt B, bool Numbered)> pairs)
    {
        double most = 0;
        (double S, double X, double Y) way = default;
        void Try(double s, double x, double y, double extra)
        {
            double sum = extra + pairs.Sum(p => Math.Max(0, 1 - Off(p, s, x, y) / Near));
            if (sum > most + 1e-9) { most = sum; way = (s, x, y); }
        }
        // Most sets draw both plans at one scale: only a clearly better fit speaks for another.
        foreach (var p in pairs) Try(1, p.B.X - p.A.X, p.B.Y - p.A.Y, 1);
        for (int i = 0; i < pairs.Count; i++)
            for (int j = i + 1; j < pairs.Count; j++)
            {
                var (a, b) = (pairs[i], pairs[j]);
                double wide = a.A.Distance(b.A), there = a.B.Distance(b.B);
                if (wide < 60 || there < 20) continue;
                double s = there / wide;
                if (s is < .25 or > 4 || Math.Abs((b.B.X - a.B.X) - s * (b.A.X - a.A.X)) > Near || Math.Abs((b.B.Y - a.B.Y) - s * (b.A.Y - a.A.Y)) > Near) continue;
                Try(s, (a.B.X + b.B.X - s * (a.A.X + b.A.X)) / 2, (a.B.Y + b.B.Y - s * (a.A.Y + b.A.Y)) / 2, 0);
            }
        if (most <= 0) return null;
        var used = pairs.Where(p => Off(p, way.S, way.X, way.Y) < Near).ToList();
        // Three rooms that agree, and not all in one corner of the sheet.
        if (used.Select(p => p.A).Distinct().Count() < 3 || used.Max(p => used.Max(q => p.A.Distance(q.A))) < 60) return null;
        return (new(way.S, Middle(used.Select(p => p.B.X - way.S * p.A.X)), Middle(used.Select(p => p.B.Y - way.S * p.A.Y)), used.Select(p => p.A).Distinct().ToList()), used.Select(p => p.A).ToHashSet());
    }

    // The ratios between the scales plans are drawn at (1/8" and 1/4", 3/16" and 1/4", 1:100 and 1:50).
    static readonly double[] Ratios = [.25, 1d / 3, .375, .5, 2d / 3, .75, 1, 4d / 3, 1.5, 2, 8d / 3, 3, 4];
    // Room names bring one sheet to within a few feet of the other. The walls do the rest: their long level and upright lines stand at the
    // same places on both sheets. The lines of each sheet are counted by place, which gives the likely shifts across and up the sheet; the
    // pair at which most of the length of the walls falls on a line of the other sheet is taken, when no other pair comes near it.
    static Overlay Fitted(Overlay o, Sheet plan, Sheet other)
    {
        const double Bin = .25; const int Reach = 72, Few = 6;
        double left = o.Shared.Min(p => p.X) - 40, right = o.Shared.Max(p => p.X) + 40, top = o.Shared.Min(p => p.Y) - 40, bottom = o.Shared.Max(p => p.Y) + 40;
        // At is the place across the line, From and To its ends.
        List<(double At, double From, double To)> Lines(IReadOnlyList<Seg> strokes, bool upright, double x0, double x1, double y0, double y1, double least) => strokes
            .Where(s => (upright ? Math.Abs(s.Dx) : Math.Abs(s.Dy)) <= .05 && s.Length >= least && s.Mid.X >= x0 && s.Mid.X <= x1 && s.Mid.Y >= y0 && s.Mid.Y <= y1)
            .Select(s => upright ? (s.Mid.X, Math.Min(s.A.Y, s.B.Y), Math.Max(s.A.Y, s.B.Y)) : (s.Mid.Y, Math.Min(s.A.X, s.B.X), Math.Max(s.A.X, s.B.X))).Distinct().ToList();
        var here = new[] { true, false }.Select(u => Lines(plan.Strokes, u, left, right, top, bottom, 6)).ToArray();
        if (here.Any(l => l.Count < 12)) return o;
        var tried = new List<(double S, double X, double Y, double Share)>();
        double middleX = (left + right) / 2, middleY = (top + bottom) / 2;
        foreach (double s in Ratios.Where(r => Math.Abs(r - o.Scale) <= .06 * r).Append(o.Scale).Distinct())
        {
            // Another scale turns about the middle of the marks, not about the corner of the sheet.
            double x = o.X + (o.Scale - s) * middleX, y = o.Y + (o.Scale - s) * middleY;
            var there = new[] { true, false }.Select(u => Lines(other.Strokes, u, left * s + x - 20, right * s + x + 20, top * s + y - 20, bottom * s + y + 20, 3 * s)
                .GroupBy(l => (int)Math.Round(l.At / Bin)).ToDictionary(g => g.Key, g => g.ToList())).ToArray();
            double[] Likely(int way, double shift)
            {
                var weight = there[way].ToDictionary(g => g.Key, g => Math.Min(g.Value.Sum(l => l.To - l.From), 60 * s));
                var mine = here[way].GroupBy(l => (int)Math.Round((l.At * s + shift) / Bin)).Select(g => (g.Key, Weight: Math.Min(g.Sum(l => l.To - l.From) * s, 60 * s))).ToList();
                return Enumerable.Range(-Reach, 2 * Reach + 1).Select(d => (Shift: shift + d * Bin, Score: mine.Sum(m => Math.Min(m.Weight, weight.GetValueOrDefault(m.Key + d) + .6 * (weight.GetValueOrDefault(m.Key + d - 1) + weight.GetValueOrDefault(m.Key + d + 1))))))
                    .OrderByDescending(v => v.Score).ThenBy(v => v.Shift).Take(Few).Select(v => v.Shift).ToArray();
            }
            double Share(int way, double across, double along)
            {
                double on = 0, all = 0;
                foreach (var (at, from, to) in here[way])
                {
                    double place = at * s + across, a = from * s + along, b = to * s + along, most = 0;
                    all += b - a;
                    for (int k = (int)Math.Round(place / Bin) - 2; k <= (int)Math.Round(place / Bin) + 2; k++)
                        if (there[way].TryGetValue(k, out var lines))
                            foreach (var l in lines) if (Math.Abs(l.At - place) <= .4) most = Math.Max(most, Math.Min(b, l.To) - Math.Max(a, l.From));
                    on += most;
                }
                return on / all;
            }
            foreach (double dx in Likely(0, x))
                foreach (double dy in Likely(1, y))
                    tried.Add((s, dx, dy, (Share(0, dx, dy) + Share(1, dy, dx)) / 2));
        }
        if (tried.Count == 0) return o;
        var best = tried.MaxBy(t => t.Share);
        // A shift by the thickness of a wall lays half of the lines on others: that is the same place. One further off is another place.
        double second = tried.Where(t => Math.Abs(t.S * middleX + t.X - best.S * middleX - best.X) > 3 || Math.Abs(t.S * middleY + t.Y - best.S * middleY - best.Y) > 3).Select(t => t.Share).DefaultIfEmpty().Max();
        return best.Share >= .4 && best.Share >= 1.15 * second ? o with { Scale = best.S, X = best.X, Y = best.Y, Exact = true } : o;
    }

    // Two spellings of one name: WOMEN and WOMEN'S RR, STOR. and STORAGE, PUBLIC T. and PUBLIC TOILET. Numbers in the names must be the same.
    public static bool Same(string a, string b)
    {
        static string[] Words(string s) => [.. Regex.Split(s.Replace("'S", "S"), "[^A-Z0-9]+").Where(w => w is not ("" or "ROOM" or "RM"))];
        var x = Words(a); var y = Words(b);
        if (string.Concat(x) == string.Concat(y)) return true;
        if (x.Length > y.Length) (x, y) = (y, x);
        string Number(string[] w) => string.Join(" ", w.Where(t => t.All(char.IsDigit)));
        if (Number(x).Length > 0 && Number(y).Length > 0 && Number(x) != Number(y)) return false;
        var letters = x.Where(t => !t.All(char.IsDigit)).ToArray();
        return letters.Length > 0 && letters.All(t => y.Any(o => o.StartsWith(t, StringComparison.Ordinal) || t.StartsWith(o, StringComparison.Ordinal) && o.Length >= 3));
    }

    // A height on another sheet that is for this room. How says what brought them together.
    public const string ByNumber = "number", ByName = "name", ByPlace = "place", ForAll = "whole sheet";
    /// <summary>Said of a height that stands beside the room, with a line that ends in it. Such a line often points at a strip or a soffit, not at the whole ceiling.</summary>
    public const string Outside = "printed outside this room with a line into it";
    public sealed record Linked(HeightNote Note, string How, string Words)
    {
        public bool CeilingPlan { get; init; }
    }
    // Unsure says, in words for the contractor, why a height that looked right was not taken.
    public sealed record Found(IReadOnlyList<Linked> Links, IReadOnlyList<string> Unsure)
    {
        // Bulkheads another sheet prints at the room's place. They give no height, but they are drywall to be measured.
        public IReadOnlyList<Linked> Bulkheads { get; init; } = [];
        /// <summary>The storey was found on this page or on the ceiling plan, not on both, so nothing shows that they are the same one.</summary>
        public bool OneStorey { get; init; }
        // The page and the size of a grid of tiles drawn at the room's place, in words, or null.
        public string? Tiles { get; init; }
    }

    // A height with a wood finish, or with a code the drawings do not explain, is never offered. It says that the room has another ceiling as well.
    static bool Counts(HeightNote n) => n.At != null && (n.Surface is "Ceiling" or "Acoustic" or "Bulkhead" or "Other finish" or "Finish tag" && n.HasValue || n.Surface is "Vault" or "Ceiling varies" or "Open to above" or "Open to below");
    static bool Table(HeightNote n) => n.Mark != null && n.Line.Contains(": ", StringComparison.Ordinal);
    static bool Free(Pt p, IReadOnlyList<Pt> outline)
    {
        if (!HeightResolver.Inside(p, outline)) return false;
        for (int i = 0; i < outline.Count; i++) if (HeightResolver.ToSegment(p, outline[i], outline[(i + 1) % outline.Count]) < 1) return false;
        return true;
    }

    // The heights of other sheets for every measurement. Sheet gives the words of a page, or null when it has none,
    // and lay the places where two sheets lie over one another (Lay, or its results kept).
    public static Dictionary<Guid, Found> Link(IReadOnlyList<Trace> traces, IReadOnlyList<HeightNote> notes, Func<int, Sheet?> sheet, Func<Sheet, Sheet, List<Overlay>>? lay = null, Func<int, double?>? feet = null)
    {
        var result = new Dictionary<Guid, Found>();
        var usable = notes.Where(n => Counts(n) && n.Method != OcrText.Suggested).ToList();
        if (usable.Count == 0) return result;
        var sheets = new Dictionary<int, Sheet?>();
        Sheet? Of(int page) { if (!sheets.TryGetValue(page, out var s)) sheets[page] = s = sheet(page); return s; }
        foreach (var page in traces.GroupBy(t => t.Page).OrderBy(g => g.Key))
        {
            if (Of(page.Key) is not { } plan) continue;
            var own = page.ToList();
            var laid = new Dictionary<int, List<Overlay>>();
            var others = usable.Where(n => Of(n.Page) is { } s && s.Agrees(plan)).ToList();
            // A wall and the ceiling of a room have one outline: it is worked out once.
            var rooms = own.ToDictionary(t => t.Id, t => HeightResolver.Rooms(t, own));
            var outlines = rooms.Values.SelectMany(r => r).DistinctBy(Key).ToList();
            var found = outlines.ToDictionary(Key, o => Room(o, outlines, plan, others, p => { if (!laid.TryGetValue(p, out var l)) laid[p] = l = (lay ?? Lay)(plan, Of(p)!); return l; }, Of, feet?.Invoke(page.Key)));
            foreach (var t in own)
            {
                var all = rooms[t.Id].Select(o => found[Key(o)]).ToList();
                // A wall between two rooms needs the height of both.
                if (all.Count == 0 || all.All(f => f.Links.Count + f.Unsure.Count + f.Bulkheads.Count == 0)) continue;
                var unsure = all.SelectMany(f => f.Unsure).ToList();
                if (all.Any(f => f.Links.Count > 0) && all.Any(f => f.Links.Count + f.Unsure.Count == 0)) unsure.Add("This wall also belongs to a room for which no height was found.");
                result[t.Id] = new(all.SelectMany(f => f.Links).DistinctBy(l => l.Note).ToList(), unsure.Distinct().ToList())
                    { Bulkheads = all.SelectMany(f => f.Bulkheads).DistinctBy(l => l.Note).ToList(), Tiles = all.Select(f => f.Tiles).FirstOrDefault(g => g != null), OneStorey = all.Any(f => f.OneStorey) };
            }
        }
        return result;
    }
    static string Key(IReadOnlyList<Pt> outline) => string.Join(" ", outline.Skip(outline.Count > 1 && outline[0].Distance(outline[^1]) <= 6 ? 1 : 0).Select(p => $"{p.X:0.0},{p.Y:0.0}"));

    static Found Room(IReadOnlyList<Pt> outline, List<Pt[]> outlines, Sheet plan, List<HeightNote> notes, Func<int, List<Overlay>> lay, Func<int, Sheet?> sheet, double? feet)
    {
        var links = new List<Linked>(); var unsure = new List<string>();
        var bulkheads = new List<Linked>(); string? tiles = null;
        double size = HeightResolver.Area(outline);
        // What stands in a smaller measured room inside this one is that room's.
        bool Here(Pt p) => Free(p, outline) && !outlines.Any(o => HeightResolver.Area(o) < size * .999 && HeightResolver.Inside(p, o));
        var marks = plan.Marks.Where(m => Here(m.At)).ToList();
        var numbered = marks.Where(m => m.Number != null).DistinctBy(m => (m.Number, m.Name)).ToList();
        var marked = notes.Where(n => n.Mark != null && n.Surface != "Bulkhead" && (n.Page != plan.Page || !HeightResolver.Inside(n.At!.Value, outline))).ToList();
        if (numbered.Count == 0 && marked.Any(n => n.Mark!.Number != null))
        {
            // A number without a name can be a door's or a detail's. In a box of its own it is the room's, unless the plan shows a room of that
            // number elsewhere: then it is the door to that room. A name in the outline has to agree like that of a numbered room.
            var numbers = marked.Select(n => n.Mark!.Number).OfType<string>().ToHashSet();
            var alone = plan.Lines.Where(l => Level(l) && l.Text.Length <= 12 && numbers.Contains(Name(l.Text)) && Boxed(l, plan.Strokes)).ToLookup(l => Here(l.At));
            var names = marks.Select(m => m.Name).Distinct().ToList();
            if (alone[true].DistinctBy(l => Name(l.Text)).ToList() is [var box] && names.Count <= 1 && !alone[false].Any(l => Name(l.Text) == Name(box.Text)) && !plan.Marks.Any(m => m.Number == Name(box.Text)))
                numbered.Add(new(Name(box.Text), names.FirstOrDefault() ?? "", box.At, box.H));
        }
        foreach (var m in numbered)
        {
            var hits = marked.Where(n => n.Mark!.Number == m.Number).ToList();
            var same = hits.Where(n => m.Name == "" || n.Mark!.Name == "" || Same(m.Name, n.Mark.Name)).ToList();
            if (hits.Count > 0 && same.Count == 0)
                unsure.Add($"Room {hits[0].Mark} on page {hits[0].Page} has the number of this room, {m}, but another name.");
            // The number stands for two rooms: on this sheet, on the other, or in the two buildings of one set.
            else if (same.Count > 0 && (plan.Marks.Any(o => o.Number == m.Number && !Same(o.Name, m.Name) && m.Name != "") || same.Any(n => n.Mark!.Name == "" || m.Name == "") && Names(m.Number!, notes, sheet).Count > 1))
                unsure.Add($"Room number {m.Number} is given to more than one room on these drawings.");
            else links.AddRange(same.Select(n => new Linked(n, ByNumber, n.Mark!.Name == "" && m.Name != "" ? $"room {m} (the app read only the number there, no name)" : $"room {n.Mark}")));
        }
        // OS nCP 10 beside rooms E101 and E102 is the mark of a sensor or a light: one or two figures are no room where the rooms have three.
        int figures = links.Count == 0 ? 0 : links.Min(l => l.Note.Mark!.Number!.Count(char.IsDigit));
        if (links.Count > 0 && numbered.Where(m => !links.Any(l => l.Note.Mark!.Number == m.Number) && (figures < 3 || m.Number!.Count(char.IsDigit) >= 3)).ToList() is { Count: > 0 } without)
            unsure.Add($"This outline also holds room {without[0]}, for which no height was found.");
        // Names alone, as house plans give them: one room of that name on the plan and one line of that name in the schedule.
        if (numbered.Count == 0 && marks.Select(m => m.Name).Distinct().ToList() is [var name] && plan.Marks.Count(m => m.Name == name) == 1)
            foreach (var table in marked.Where(n => n.Mark!.Name == name && sheet(n.Page)!.Storeys.Intersect(plan.Storeys).Any()).GroupBy(n => n.Page))
                if (table.Count() == 1) links.Add(new(table.First(), ByName, $"room {table.First().Mark}"));
        // The place on another sheet, once the two lie over one another.
        var middle = new Pt((outline.Min(p => p.X) + outline.Max(p => p.X)) / 2, (outline.Min(p => p.Y) + outline.Max(p => p.Y)) / 2);
        // Only a ceiling plan is asked. CLG on any other plan can be the place of a smoke detector, and the feet beside it the size of the room.
        foreach (var page in notes.Where(n => !Table(n) && (n.Page == plan.Page ? plan.Both : sheet(n.Page)!.CeilingPlan)).GroupBy(n => n.Page).OrderBy(g => g.Key))
        {
            var over = lay(page.Key).Where(o => o.Exact && o.Covers(middle)).MinBy(o => page.Key == plan.Page ? o.Shared.Min(s => s.Distance(middle)) : 0);
            if (over == null) continue;
            // Another room's number at this place: the sheets do not fit here after all.
            var there = sheet(page.Key)!.Marks.Where(m => m.Number != null && Here(over.Back(m.At))).ToList();
            if (numbered.Count > 0 && there.Count > 0 && !there.Any(m => numbered.Any(n => n.Number == m.Number))) continue;
            if (tiles == null && feet is double foot && Tiles(outline, over, sheet(page.Key)!.Strokes, foot / over.Scale) is string grid)
                tiles = $"The ceiling plan on page {page.Key} shows a grid of about {grid} there, as for ceiling tiles.";
            // A tag with a line to another place is the height of that place.
            var tags = page.Where(n => !n.General && (n.Pointed ? n.PointsAt : n.PointsAt ?? n.At) is Pt at && Here(over.Back(at))).ToList();
            bulkheads.AddRange(tags.Where(n => n.Surface == "Bulkhead").Select(n => new Linked(n, ByPlace, "at the same place as this room")));
            tags.RemoveAll(n => n.Surface == "Bulkhead");
            if (tags.Count > 0) links.AddRange(tags.Where(n => !links.Any(l => l.Note == n)).Select(n => new Linked(n, ByPlace, Here(over.Back(n.At!.Value)) ? "at the same place as this room" : Outside)));
            else if (page.Key != plan.Page) links.AddRange(page.Where(n => n.General && n.Room == null && n.Surface == "Ceiling").Select(n => new Linked(n, ForAll, "in a note for the whole sheet")));
        }
        // A note for a whole sheet gives way to one in the room.
        if (links.Any(l => l.How != ForAll)) links.RemoveAll(l => l.How == ForAll);
        return new(links.OrderBy(l => l.Note.Page).ThenBy(l => l.Note.At!.Value.Y).ThenBy(l => l.Note.At!.Value.X).ThenBy(l => l.Note.Feet)
            .Select(l => l with { CeilingPlan = sheet(l.Note.Page)!.CeilingPlan }).ToList(), unsure)
            { Bulkheads = bulkheads.OrderBy(l => l.Note.Page).ThenBy(l => l.Note.At!.Value.Y).ThenBy(l => l.Note.At!.Value.X).ThenBy(l => l.Note.Feet).ToList(), Tiles = tiles,
              OneStorey = links.Any(l => l.How is ByPlace or ForAll && (sheet(l.Note.Page)!.Storeys.Length == 0) != (plan.Storeys.Length == 0)) };
    }

    // Ceiling tiles are drawn as lines right across the room, both ways, 2 ft or 4 ft apart (600 or 1200 mm). Joists run one way only,
    // and a light or a duct is no line from wall to wall. feet: how many feet one unit of the other sheet is.
    internal static string? Tiles(IReadOnlyList<Pt> outline, Overlay over, IReadOnlyList<Seg> strokes, double feet)
    {
        var room = outline.Select(p => new Pt(p.X * over.Scale + over.X, p.Y * over.Scale + over.Y)).ToArray();
        double left = room.Min(p => p.X), right = room.Max(p => p.X), top = room.Min(p => p.Y), bottom = room.Max(p => p.Y);
        // The lines one way: where they stand, counted from the first, and how much of the room each runs through.
        double? Step(bool upright)
        {
            double from = upright ? left : top, to = upright ? right : bottom, low = upright ? top : left, high = upright ? bottom : right;
            var lines = strokes.Where(s => (upright ? Math.Abs(s.Dx) : Math.Abs(s.Dy)) <= .05 && s.Length * feet >= .25)
                .Select(s => upright ? (At: s.Mid.X, A: Math.Min(s.A.Y, s.B.Y), B: Math.Max(s.A.Y, s.B.Y)) : (At: s.Mid.Y, A: Math.Min(s.A.X, s.B.X), B: Math.Max(s.A.X, s.B.X)))
                .Where(l => l.At > from + .5 / feet && l.At < to - .5 / feet && l.B > low && l.A < high).OrderBy(l => l.At).ToList();
            var found = new List<double>();
            for (int i = 0; i < lines.Count;)
            {
                int j = i; while (j < lines.Count && lines[j].At - lines[i].At <= .12 / feet) j++;
                double end = low, on = 0;
                foreach (var l in lines[i..j].OrderBy(l => l.A)) { double a = Math.Max(end, l.A), b = Math.Min(high, l.B); if (b > a) { on += b - a; end = b; } }
                // The room's own width at this place: an L is not as wide everywhere.
                if (on >= .6 * Width(room, lines[i].At, upright)) found.Add(lines[i..j].Average(l => l.At));
                i = j;
            }
            foreach (double step in new[] { 2, 4, .6 / .3048, 1.2 / .3048 })
            {
                double unit = step / feet;
                // Lines at whole steps from one of them. Nearly all lines have to stand so: hatching and floor boards have others between.
                int most = found.Count == 0 ? 0 : found.Max(a => found.Count(b => Math.Abs((b - a) / unit - Math.Round((b - a) / unit)) <= .06));
                int fits = (int)((to - from) / unit);
                if (most >= 2 && most >= .8 * found.Count && most >= .6 * fits && fits >= 1) return step;
            }
            return null;
        }
        return Step(true) is double x && Step(false) is double y && (right - left) * feet >= 5 && (bottom - top) * feet >= 5
            ? Math.Round(Math.Min(x, y)) == 4 && Math.Round(Math.Max(x, y)) == 4 ? "4 ft by 4 ft" : $"2 ft by {Math.Round(Math.Max(x, y)):0} ft" : null;
    }
    static double Width(Pt[] room, double at, bool upright)
    {
        var cuts = new List<double>();
        for (int i = 0; i < room.Length; i++)
        {
            var a = room[i]; var b = room[(i + 1) % room.Length];
            double p = upright ? a.X : a.Y, q = upright ? b.X : b.Y;
            if (p > at != q > at) cuts.Add((upright ? a.Y : a.X) + (at - p) / (q - p) * ((upright ? b.Y : b.X) - (upright ? a.Y : a.X)));
        }
        cuts.Sort();
        double sum = 0;
        for (int i = 0; i + 1 < cuts.Count; i += 2) sum += cuts[i + 1] - cuts[i];
        return sum;
    }
    static List<string> Names(string number, List<HeightNote> notes, Func<int, Sheet?> sheet)
    {
        var names = new List<string>();
        foreach (var mark in notes.Select(n => n.Page).Distinct().Select(sheet).OfType<Sheet>().SelectMany(s => s.Marks).Concat(notes.Select(n => n.Mark).OfType<RoomMark>()))
            if (mark.Number == number && mark.Name != "" && !names.Any(n => Same(n, mark.Name))) names.Add(mark.Name);
        return names;
    }
    // Four drawn lines close around the lettering, level and upright. A filled patch without an outline only keeps the lines under a number clear
    // of it, as on a dimension line. Some programs fill a drawn line as a thin strip: such a side has a second one right beside it.
    internal static bool Boxed(TextPiece t, IReadOnlyList<Seg> strokes)
    {
        double h = t.H, left = t.At.X - t.W / 2, right = t.At.X + t.W / 2, top = t.At.Y - h / 2, bottom = t.At.Y + h / 2;
        var near = strokes.Where(s => Math.Abs(s.Mid.X - t.At.X) <= t.W + 2 * h && Math.Abs(s.Mid.Y - t.At.Y) <= 3 * h && s.Length <= t.W + 6 * h).ToList();
        near = near.Where(s => !s.Filled || near.Any(o => o.Filled && Math.Abs(o.Dx) + Math.Abs(o.Dy) >= .8 * s.Length && o.Mid.Distance(s.Mid) is > .001 and var off && off <= .15 * h && Math.Abs(o.Dx * s.Dy - o.Dy * s.Dx) <= .1 * h * s.Length)).ToList();
        bool Level(double from, double to) => near.Any(s => Math.Abs(s.Dy) <= .05 * h && s.Mid.Y >= from && s.Mid.Y <= to && Math.Min(s.A.X, s.B.X) <= left + .3 * h && Math.Max(s.A.X, s.B.X) >= right - .3 * h);
        bool Upright(double from, double to) => near.Any(s => Math.Abs(s.Dx) <= .05 * h && s.Mid.X >= from && s.Mid.X <= to && Math.Min(s.A.Y, s.B.Y) <= top + .1 * h && Math.Max(s.A.Y, s.B.Y) >= bottom - .1 * h);
        return Level(top - 1.2 * h, top + .1 * h) && Level(bottom - .1 * h, bottom + 1.2 * h) && Upright(left - 2 * h, left + .3 * h) && Upright(right - .3 * h, right + 2 * h);
    }

    // The height as the drawing prints it, for the sentence in the row; in feet where it was worked out or corrected.
    static readonly Regex Print = new(@"\d{1,2}'\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?\s?""|\b\d{4}(?:\s?MM)?\b|\b\d{1,2}'(?!\s*-?\s*\d)|\b\d\.\d{1,3}\s?M\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, Limit);
    public static string Printed(HeightNote n)
    {
        foreach (Match m in Print.Matches(Vertical.Normal(n.Line)))
            try { if (Math.Abs(Vertical.Dimension(m.Value.Contains('\'') || m.Value.Contains('m', StringComparison.OrdinalIgnoreCase) ? m.Value.Replace(" ", "") : m.Value + "mm") - n.Feet) <= .01m) return m.Value.Contains('M', StringComparison.OrdinalIgnoreCase) ? Regex.Replace(m.Value.ToLowerInvariant(), @"(?<=\d)(?=m)", " ") : Regex.Replace(m.Value, @"\s*-\s*", "-") + (m.Value.All(char.IsDigit) ? " mm" : ""); }
            catch (ArgumentException) { }
        return $"{n.Feet:0.##} ft";
    }
    // What a row says of one height on another sheet.
    public static string Sentence(Linked l) =>
        $"{(l.Note.Surface == "Acoustic" ? "acoustic or suspended ceiling" : "ceiling height")}{(l.Note.HasValue ? " " + Printed(l.Note) : "")} from the {(Table(l.Note) ? "room finish schedule" : l.CeilingPlan ? "ceiling plan" : "drawing")} on page {l.Note.Page}, {l.Words}";
}
