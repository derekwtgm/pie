using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// Pick height: what is printed where the contractor clicked. Every rule and every sentence is here. The window
// (Desktop/PickHeight.cs) only shows the answer, so the rules can be checked without a screen.

// One value a print can mean. Entry is what the height box gets: Vertical.Dimension reads it back as Feet.
// Assumed says what was taken for granted when the drawing prints no unit there; null when nothing was.
public record PrintedLength(decimal Feet, string Entry, bool Metric, string? Assumed = null)
{
    // The number it was read from. A line can hold several, and the source of a saved height names the one that was used.
    public string? Print { get; init; }
    public bool Possible => Feet is >= ClickedHeight.Lowest and <= ClickedHeight.Highest;
    // For the buttons of the window: the entry, and the same in feet when it is not printed in feet.
    public string Label => Metric || !Entry.Contains('\'') ? $"{Entry} ({Feet:0.###} ft)" : Entry;
}

// Print is the number as lettered, Text the whole line it stands in. Choices has every value it can mean, the one
// under the click first. Height is the only one that is filled in for the user, and null when that is not certain.
public record ClickedPrint(ClickKind Kind, string Print, string Text, IReadOnlyList<PrintedLength> Choices, string Said)
{
    // The middle of the line and its size in page units, to mark it in the picture. Null when nothing was found.
    public TextPiece? Piece { get; init; }
    // Several numbers in the line: those after this one belong to the others.
    public int Own { get; init; }
    public bool Approximate { get; init; }
    public string? Method { get; init; }
    public decimal? Height => Kind == ClickKind.Height ? Choices[0].Feet : null;
    // No text of the PDF stands at the click: a scan, a picture, or lettering drawn as lines.
    public bool NoText { get; init; }
    // The values the window has buttons for: only where there is a choice, and never the value of a level mark.
    public IReadOnlyList<PrintedLength> Buttons => Kind is ClickKind.Level or ClickKind.Nothing ? [] : Choices.Where(c => c.Possible).ToArray() is var able && (able.Length > 1 || Kind != ClickKind.Height) ? able : [];
    // How much of the page the picture in the window shows, in page units: the print and what stands around it. wide: its width for each unit of height.
    public (double Width, double Height) View(double wide)
    {
        double letter = Piece is { Size: > 0 } p ? p.Size : 3;
        double height = Math.Clamp(Math.Max(30 * letter / wide, 1.4 * (Piece?.H ?? 0)), 90 / wide, 400);
        return (height * wide, height);
    }
    // The mark of a floor can be clicked next, to work a height out from the two.
    // Also offered for what looks like a plain height: a level mark without a name or a sign looks the same.
    public bool CanSubtract => Choices.Count > 0;
}
public enum ClickKind { Nothing, Height, Choose, Level, Other }

public static class ClickedHeight
{
    // The limits Auto heights and Floor heights use for the height of a room.
    public const int Lowest = 3, Highest = 60;
    // How far from the click a print may stand, in letter heights.
    const double Reach = 1.5;

    // What is printed at the clicked place. method: how the text was read when it is not the text of the PDF.
    public static ClickedPrint Read(IEnumerable<TextPiece> lines, Pt at, string? method = null)
    {
        // Only what stands around the click matters, and a sheet can have ten thousand texts.
        var near = lines.Where(l => l.Size > 0 && l.Text.Length <= 400 && Away(l, at) <= 12 * Letter(l)).ToList();
        var all = Joined(near);
        // Boxes of prints can lie over each other. Then the print whose middle line is nearer to the click is the clicked one.
        foreach (var line in all.Where(l => Away(l, at) <= Reach * Letter(l)).OrderBy(l => Away(l, at)).ThenBy(l => Aside(l, at)))
        {
            var text = Clean(line.Text);
            var found = Lengths(text);
            if (found.Count == 0)
            {
                // A number under the click that is no length (a room number) is the answer: the next one is not what was clicked.
                // The same goes for a line of words with a number in feet or inches that is not read: 6'0' ABOVE GRADE.
                if (Away(line, at) <= 0 && text.Count(char.IsAsciiDigit) > 0 && (text.Count(char.IsAsciiLetter) < 3 || Half.IsMatch(text) || InMarks.IsMatch(text))) return Unread(line, text, method);
                continue;
            }
            if (Answer(line, text, found, at, all, method) is { } answer) return Marked(answer, line, lines) ?? Numbered(answer, line, text, lines) ?? answer;
            // The click is on the words of this line: a number in the line beside it is not what was clicked.
            if (Away(line, at) <= 0 && Math.Min(line.W, line.H) <= 1.6 * Letter(line))
                return new(ClickKind.Nothing, "", line.Text.Trim(), [], "The click is on words. Click the number itself, or type the height yourself.") { Piece = line, Method = method };
        }
        return new(ClickKind.Nothing, "", "", [], Empty) { Method = method, NoText = !all.Any(l => Away(l, at) <= Reach * Letter(l)) };
    }
    public const string Empty = "No height could be read there. Look at the picture and type the height yourself.";

    // The same for lines read by text recognition. Null when they give no number there. What Windows often misreads (9-0" for 9'-0")
    // is tried only when the lines as read give nothing, and then said.
    public static ClickedPrint? Recognized(IReadOnlyList<TextPiece> lines, Pt at)
    {
        var read = Read(lines, at, OcrText.Method);
        if (read.Choices.Count > 0) return read;
        var (corrected, changed) = OcrText.Corrected(lines);
        if (changed.Count == 0) return null;
        read = Read(corrected, at, OcrText.Method);
        return read.Choices.Count == 0 ? null : changed.FirstOrDefault(c => c.Line.At == read.Piece?.At) is { } change
            ? read with { Said = $"{read.Said} Text recognition read \"{change.Raw}\"." } : read;
    }

    static readonly Regex WithMark = new(@"[^\s\[\]()]*\d['""][^\s\[\]()]*", RegexOptions.CultureInvariant);
    // The quotes of a name (DETAIL 'A1') are no foot and inch marks.
    static readonly Regex InMarks = new(@"(?<![\w'""])\d[^\s\[\]()]*['""]", RegexOptions.CultureInvariant);
    static ClickedPrint Unread(TextPiece line, string text, string? method) => new(ClickKind.Nothing, "", line.Text.Trim(), [],
        (Half.IsMatch(text) ? $"Only a part of the number could be read: {text}. " : $"\"{Short(text)}\" was read there, but not as a length. ") + "Look at the picture and type the height yourself.") { Piece = line, Method = method };
    static string Short(string text) => text.Length > 60 ? text[..60].TrimEnd() + "…" : text;

    sealed record Length(int Start, int End, string Print, PrintedLength[] Values);

    static ClickedPrint? Answer(TextPiece line, string text, List<Length> found, Pt at, List<TextPiece> all, string? method)
    {
        double letter = Letter(line);
        // Turned text is nearly always read from the bottom up, and that is taken where the letters do not show the way.
        bool back = Climbs(line) ? line.Run.Y > 0 : line.Run.X < 0;
        List<(Length Print, double Away)> Ranked() => found.Select(f => (f, Along(line, text, f, at, back))).OrderBy(x => x.Item2).ToList();
        var ranked = Ranked();
        // The place of a number inside a line is worked out from the widths of ordinary letters: a long line is off by some of them.
        double doubt = letter + .03 * Long(line);
        // A click on the words of a note, away from its number, is no click on the number. Short text on end can also run from the top down.
        if (ranked[0].Away > Reach * letter + doubt && line.Run is { X: 0, Y: 0 } && Turned(line) && text.Length <= 12) { back = !back; ranked = Ranked(); }
        // A number that could not be read stands nearer to the click: the number beside it is not what was clicked. In 7'6'/8'-0" that is 7'6'.
        string rest = found.Aggregate(text, (t, f) => t[..f.Start] + new string(' ', f.End - f.Start) + t[f.End..]);
        var unread = WithMark.Matches(rest).Select(m => new Length(m.Index, m.Index + m.Length, m.Value, []))
            .Select(m => (Print: m, Away: Along(line, text, m, at, back))).Where(m => m.Away < ranked[0].Away && m.Away <= Reach * letter).OrderBy(m => m.Away).Select(m => m.Print.Print).FirstOrDefault();
        if (unread != null) return Unread(line, unread, method);
        if (ranked[0].Away > Reach * letter + doubt) return null;
        var first = ranked[0].Print;
        // The rules read capitals. The user is shown the letters as they are printed: 12 ft, not 12 FT.
        if (line.Text.Trim() is var raw && raw.Equals(text, StringComparison.OrdinalIgnoreCase)) first = first with { Print = raw[first.Start..first.End].Trim() };
        // The same height lettered beside it in the other unit, as a text of its own: 9'-0" over [2.7M]. The feet are used, as in one line.
        if (first.Values is [{ Metric: true } metric] && found.Count == 1 && all.FirstOrDefault(p => p != line && Turned(p) == Turned(line) && Away(p, line.At) <= 2 * letter + Math.Min(line.W, line.H) / 2 + .1 * Long(line)
            && Lengths(Clean(p.Text)) is [{ Values: [{ Metric: false, Assumed: null } feet] }] && Math.Abs(feet.Feet - metric.Feet) <= Step(metric.Entry) + Step(feet.Entry)) is { } twin)
        {
            var other = Lengths(Clean(twin.Text))[0];
            first = first with { Print = $"{other.Print} {first.Print}", Values = other.Values };
            ranked[0] = (first, 0);
        }
        first = first with { Values = [.. first.Values.Select(v => v with { Print = first.Print })] };
        ranked[0] = (first, ranked[0].Away);
        bool sure = ranked.Count == 1 || ranked[1].Away - ranked[0].Away > doubt;
        var values = ranked.Take(6).SelectMany(x => x.Print.Values.Select(v => v with { Print = x.Print.Print })).DistinctBy(v => (Math.Round(v.Feet, 4), v.Entry)).ToArray();
        // ±0.00 is how a metric drawing letters the level all others are measured from.
        bool approximate = first.Values[0].Feet != 0 && Approximately(text, first);
        ClickedPrint Say(ClickKind kind, string said) => new(kind, first.Print, line.Text.Trim(), values,
            said + (approximate ? " The drawing says that this value is approximate." : "") + (method == null ? "" : ByRecognition))
            { Piece = line, Own = first.Values.Length, Approximate = approximate, Method = method };

        if (LevelMark(line, text, first, all) is string mark) return Say(ClickKind.Level, NoHeight(first.Print, mark));
        if (first.Values[0].Entry == "0") return Unread(line, text, method);
        // 9'-0" X 7'-0" is a size and 4'-0" O.C. a spacing. They can be chosen, and are never filled in.
        if (first.Values.Any(v => v.Possible))
        {
            if (Beside(text, first)) return Say(ClickKind.Choose, "A size is printed there. Choose a number only if it is the height.");
            if (NotUp.Match(text[first.End..]) is { Success: true } word) return Say(ClickKind.Other, $"{first.Print} is printed as {Measures.First(m => word.Groups[m.Name].Success).Words}, so it was not filled in as a height.");
        }
        var possible = first.Values.Where(v => v.Possible).ToArray();
        if (!sure && values.Count(v => v.Possible) > 1) return Say(ClickKind.Choose, "Several numbers are printed there. Choose the one that is the height.");
        if (possible.Length == 0) return Say(ClickKind.Other, Outside(first.Print, first.Values[0].Feet));
        if (possible.Length > 1) return Say(ClickKind.Choose, first.Values.Any(v => v.Assumed != null)
            ? $"No unit is printed at {first.Print}. It can be metres or feet. Choose one." : $"The two values printed as {first.Print} are not the same. Choose one.");
        // The value offered must come first: with no unit, the impossible reading of the number can stand before it.
        values = [possible[0], .. values.Where(v => v != possible[0])];
        return Say(ClickKind.Height, possible[0].Assumed ?? $"{first.Print} is printed there.");
    }

    // What says behind a number that it does not run up a wall: a spacing, a width, a length.
    static readonly Regex NotUp = new(@"^ ?(?:(?<spacing>O[/ ]?C\b|C[/-]C\b)|(?<width>WIDE\b|WIDTH\b)|(?<length>LONG\b|LENGTH\b|LG\b|SPAN\b)|(?<depth>DEEP\b)|(?<thickness>THICK\b|THK\b)|(?<diameter>DIA\b|Ø))", RegexOptions.CultureInvariant),
        SizeAfter = new(@"^ ?[WH]? ?[X×] ?\d", RegexOptions.CultureInvariant), SizeBefore = new(@"\d ?(?:['""]|MM|M)? ?[WH]? ?[X×] ?$", RegexOptions.CultureInvariant);
    static readonly (string Name, string Words)[] Measures = [.. new[] { "spacing", "width", "length", "depth", "thickness", "diameter" }.Select(m => (m, "a " + m))];
    static bool Beside(string text, Length f) => SizeAfter.IsMatch(text[f.End..]) || SizeBefore.IsMatch(text[..f.Start]);

    static string NoHeight(string print, string mark) => $"{print} is printed as {mark}, so it was not filled in as a height. To get a height from it, press \"Click the mark of the floor below\".";
    // Auto heights knows more level marks than the names beside them: a column of them whose values fit one another (Datums.Markers).
    // It needs the whole page, and is asked only when the number would be offered as a height.
    static ClickedPrint? Marked(ClickedPrint read, TextPiece line, IEnumerable<TextPiece> lines)
    {
        if (read.Kind is not (ClickKind.Height or ClickKind.Choose) || Turned(line) || read.Own == 0) return null;
        var (marks, _) = Datums.Markers(1, Vertical.JoinFractions(Vertical.JoinFeet(lines.Where(l => l.Text.Length <= 300).ToList())), "");
        var mark = marks.FirstOrDefault(n => n.HasValue && n.At is Pt p && Away(line, p) <= 6 * Letter(line) && read.Choices.Take(read.Own).Any(v => Math.Abs(v.Feet - n.Feet) < .01m));
        return mark == null ? null : read with { Kind = ClickKind.Level, Said = NoHeight(read.Print, "an elevation") + (read.Method == null ? "" : ByRecognition) };
    }
    // Four digits alone are a height in millimetres on one drawing and the number of a room, a door or a detail on another. They are asked
    // about where a room's name stands with them, where RM or DOOR stands before them, and where the sheet writes its lengths in feet.
    static readonly Regex Bare = new(@"^(?<of>(?:RM|ROOM|DOOR|DR|SUITE|UNIT|APT|NO|R) ?)?\d{4}$", RegexOptions.CultureInvariant), InFeet = new(@"\d' ?-? ?\d", RegexOptions.CultureInvariant), InMillimetres = new(@"\d ?MM\b|\bMILLIMET", RegexOptions.CultureInvariant);
    static ClickedPrint? Numbered(ClickedPrint read, TextPiece line, string text, IEnumerable<TextPiece> lines)
    {
        if (read.Kind != ClickKind.Height || Bare.Match(text) is not { Success: true } bare) return null;
        var page = lines as IReadOnlyList<TextPiece> ?? lines.ToList();
        bool Feet() => page.Where(l => InFeet.IsMatch(l.Text)).Take(3).Count() == 3 && !page.Any(l => InMillimetres.IsMatch(l.Text.ToUpperInvariant()));
        if (!bare.Groups["of"].Success && !Feet() && !RoomLinks.Marks(page.Where(l => l.At.Distance(line.At) <= 12 * Letter(line)).ToList()).Any(m => m.Number == text && Away(line, m.At) <= 0)) return null;
        return read with { Kind = ClickKind.Choose, Said = $"No unit is printed at {read.Print}, and it may be the number of a room, a door or a detail. Choose it only if it is a height in millimetres." + (read.Method == null ? "" : ByRecognition) };
    }
    const string ByRecognition = " It was read by text recognition: check every digit against the picture.";
    static string Outside(string print, decimal feet, bool mark = true) => (Math.Abs(feet) < Lowest ? $"{print} is less than {Lowest} ft" : $"{print} is more than {Highest} ft")
        + ", so it was not filled in as a height." + (mark && feet > Highest ? " If it is the mark of a level, press \"Click the mark of the floor below\"." : "");

    // ---- Lines and places -------------------------------------------------------------------------------------

    static bool Turned(TextPiece p) => p.H > 1.2 * p.W && p.Text.Trim().Length > 1;
    // Whether the text goes on up or down the sheet. Two short numbers on end, side by side, can come as one line: then it goes on to the side.
    static bool Climbs(TextPiece p) => p.Run is { X: 0, Y: 0 } ? Turned(p) : Math.Abs(p.Run.Y) > Math.Abs(p.Run.X);
    static double Letter(TextPiece p) => p.W > 0 && p.H > 0 ? Math.Max(p.Size, Math.Min(p.W, p.H)) : p.Size;
    static double Long(TextPiece p) => Math.Max(p.W, p.H);
    // From the click to the edge of the line; 0 inside it.
    static double Away(TextPiece p, Pt at)
    {
        double x = Math.Max(0, Math.Abs(at.X - p.At.X) - p.W / 2), y = Math.Max(0, Math.Abs(at.Y - p.At.Y) - p.H / 2);
        return Math.Sqrt(x * x + y * y);
    }
    // From the click to the middle line of the print.
    static double Aside(TextPiece p, Pt at) => Turned(p) ? Math.Abs(at.X - p.At.X) : Math.Abs(at.Y - p.At.Y);
    // The same line with the page turned a quarter to the right, so that text read from the bottom up runs from left to right.
    static TextPiece Quarter(TextPiece p) => p with { At = new(-p.At.Y, p.At.X), W = p.H, H = p.W };
    static TextPiece Back(TextPiece p) => p with { At = new(p.At.Y, -p.At.X), W = p.H, H = p.W };

    // Feet, inches and fractions lettered as texts of their own are one print (Vertical.JoinFeet, JoinFractions, Dimensions.JoinTurned).
    static List<TextPiece> Joined(List<TextPiece> near)
    {
        var upright = Dimensions.JoinTurned(near.Select(p => new PlacedText(p.Text, p.At, p.Size, p.W, p.H)).ToList())
            .Select(p => new TextPiece(p.Text, p.At, p.Size) { W = p.W, H = p.H, Run = near.Find(n => n.At == p.At && n.Text == p.Text)?.Run ?? default }).ToList();
        // A figure that a turned number has taken is no longer there for a level one, and the other way round.
        List<TextPiece> taken = [];
        List<TextPiece> Parts(IEnumerable<TextPiece> pieces, bool either) => Fractions(Vertical.JoinFractions(Fractions(Vertical.JoinFeet(Letters(pieces.ToList())), false, true, taken)), either, false, taken);
        // One figure, or 3 over 4 in one text, does not show which way it is turned, so such pieces are tried both ways. Only what became longer counts as turned.
        static bool Small(TextPiece p) => p.Text.Trim().Length <= 3 || Loose.IsMatch(Vertical.Normal(p.Text)) && Long(p) <= 3.2 * Math.Min(p.W, p.H);
        var turned = Parts(upright.Where(p => Turned(p) || Small(p)).Select(Quarter), true).Where(p => p.W > 1.2 * p.H && p.Text.Trim().Length > 1).Select(Back).ToList();
        var gone = taken.Select(Back).ToHashSet();
        var level = Parts(upright.Where(p => (!Turned(p) || Small(p)) && !gone.Contains(p)), false);
        return Further([.. level.Where(p => !Turned(p) && (p.Text.Trim().Length > 3 || !turned.Any(t => Away(t, p.At) <= 0))), .. turned.Where(p => !taken.Contains(p))]);
    }
    // What the rules above do not reach: a whole fraction with its inch mark beside a number that ends in inches, where the text runs at an angle or upside
    // down, or where the fraction has gone to the next line.
    static readonly Regex Whole = new(@"^(?<n>\d{1,2}) ?/ ?(?<d>\d{1,2}) ?""(?: ?[\[()].*)?$", RegexOptions.CultureInvariant);
    static List<TextPiece> Further(List<TextPiece> pieces)
    {
        foreach (var part in pieces.Where(p => p.W > 0 && p.H > 0 && Whole.Match(Vertical.Normal(p.Text)) is { Success: true } m && Fits(m.Groups["n"].Value, m.Groups["d"].Value)).ToList())
        {
            if (pieces.Where(a => a.W > 0 && a.H > 0 && Open.Match(Vertical.Normal(a.Text)) is { Success: true } open && !open.Groups["top"].Success && Continues(a, part)).MinBy(a => a.At.Distance(part.At)) is not { } number) continue;
            double left = Math.Min(number.At.X - number.W / 2, part.At.X - part.W / 2), right = Math.Max(number.At.X + number.W / 2, part.At.X + part.W / 2),
                top = Math.Min(number.At.Y - number.H / 2, part.At.Y - part.H / 2), bottom = Math.Max(number.At.Y + number.H / 2, part.At.Y + part.H / 2);
            var whole = number with { Text = $"{number.Text.Trim()} {part.Text.Trim()}", At = new((left + right) / 2, (top + bottom) / 2), W = right - left, H = bottom - top };
            pieces = [.. pieces.Where(p => p != part).Select(p => p == number ? whole : p)];
        }
        return pieces;
    }
    static bool Continues(TextPiece number, TextPiece part)
    {
        double x = part.At.X - number.At.X, y = part.At.Y - number.At.Y, apart = Math.Max(Math.Abs(x) - (number.W + part.W) / 2, Math.Abs(y) - (number.H + part.H) / 2);
        if (apart > .8 * number.Size) return false;
        // At an angle: the box of the number is higher and wider than its letters.
        if (Math.Min(number.W, number.H) > 1.6 * number.Size) return Math.Abs(x) > .3 * number.Size && Math.Abs(y) > .3 * number.Size;
        var (along, down) = Turned(number) ? (-y, x) : (x, y);
        return Math.Abs(down) <= .3 * number.Size ? along < 0 : down > 0 && Math.Abs(along) <= .3 * Long(number);
    }
    // The figures of a fraction are often texts of their own, and not always small ones (Vertical.JoinFractions): 1 over 2, 34" or /2" right behind 6'-10,
    // or only the 4" of 9'-03, where the top number has run into the inches. They are put behind the number in the order they are read, the top number
    // first. Clean reads the whole, and Half refuses it when a part is missing. either: turned text can also run from the top down. whole: a top number alone
    // is left as it is.
    static readonly Regex Open = new(@"\d' ?-? ?\d{1,4}(?<top> \d{1,2})?$", RegexOptions.CultureInvariant),
        Loose = new(@"^(?:(?<mark>"")|(?<f>(?:\d{1,2} ?/ ?|\d{1,2} |/ ?)?\d{1,4}) ?(?:(?<mark>"")(?:(?<rest>(?: ?[\[(]| [A-Z]).*)|(?<next> ?\d.*))?)?)$", RegexOptions.CultureInvariant),
        Figures = new(@"^(?:(?<n>\d{1,2})[ /])?(?<d>\d{1,2})$", RegexOptions.CultureInvariant);
    static List<TextPiece> Fractions(List<TextPiece> pieces, bool either, bool whole, List<TextPiece> taken)
    {
        var loose = pieces.Where(p => p.W > 0 && p.H > 0).Select(p => (Piece: p, Part: Loose.Match(Vertical.Normal(p.Text)))).Where(x => x.Part.Success).ToList();
        if (loose.Count == 0) return pieces;
        var used = new HashSet<TextPiece>(ReferenceEqualityComparer.Instance);
        var result = pieces.ToList();
        // First all numbers the usual way: a fraction that stands between two of them belongs to the one before it.
        foreach (int way in either ? new[] { 1, -1 } : [1])
            for (int i = 0; i < result.Count; i++)
                if (result[i] is var a && a.H <= 1.2 * a.W && Open.Match(Vertical.Normal(a.Text)) is { Success: true } open
                    && Behind(a, way, open.Groups["top"].Success, whole, loose.Where(x => x.Piece != a && !used.Contains(x.Piece))) is var (number, parts)) { result[i] = number; used.UnionWith(parts); }
        taken.AddRange(used);
        return [.. result.Where(p => !used.Contains(p))];
    }
    static (TextPiece Number, List<TextPiece> Used)? Behind(TextPiece a, int way, bool top, bool whole, IEnumerable<(TextPiece Piece, Match Part)> loose)
    {
        // Raised and lowered figures make the box of a number higher than its letters.
        double letter = Letter(a), start = way * a.At.X - a.W / 2, end = start + a.W, right = end;
        List<(TextPiece Piece, Match Part)> row = [];
        TextPiece? last = null;
        string rest = "";
        bool full = false;
        foreach (var x in loose.Where(x => Left(x.Piece) >= end - Math.Max(a.Size, .6 * letter) && Math.Abs(x.Piece.At.Y - a.At.Y) <= .85 * letter).OrderBy(x => Left(x.Piece)))
        {
            string f = x.Part.Groups["f"].Value;
            if (Left(x.Piece) - right > a.Size || full && f != "") break;
            // The inch mark ends the number. Only the other figure of the fraction, over or under it, can start a little further on.
            if (last != null && (x.Part.Groups["mark"].Success || Left(x.Piece) >= right || Math.Abs(Down(x.Piece) - Down(last)) < .2 * letter)) continue;
            row.Add(x);
            // 8" 1'-6": what follows the inch mark is the number after this one, and a click there is not for this one.
            right = Math.Max(right, Left(x.Piece) + x.Piece.W * (x.Part.Groups["next"].Success ? Wide(x.Part.Value, 0, x.Part.Groups["next"].Index) / Wide(x.Part.Value, 0, x.Part.Length) : 1));
            if (x.Part.Groups["mark"].Success) (last, rest) = (x.Piece, x.Part.Groups["rest"].Value);
            full = top || row.Count == 2 || f.Contains(' ') || f.Contains('/');
        }
        if (row.Count == 0) return null;
        double Left(TextPiece p) => way * p.At.X - p.W / 2;
        double Down(TextPiece p) => way * p.At.Y;
        var figures = row.Where(x => x.Part.Groups["f"].Success).ToList();
        bool mark = last != null;
        string text = "";
        if (figures.Count > 0)
        {
            // One over the other: the upper one is the top number. Side by side the top number comes first, and it never stands lower.
            if (figures.Count == 2 && Left(figures[1].Piece) < way * figures[0].Piece.At.X && Down(figures[1].Piece) < Down(figures[0].Piece)) figures.Reverse();
            text = string.Join(" ", figures.Select(x => x.Part.Groups["f"].Value.Replace(" /", "/").Replace("/ ", "/"))).Replace(" /", "/");
            if (figures.Count == 2 && !text.Contains('/') && Down(figures[0].Piece) - Down(figures[1].Piece) > .15 * letter) return null;
            if (!top && figures.Count == 1) text = Apart(text);
            // A number of the same size on the same line, without a stroke, is a fraction only with an inch mark, and no top number alone.
            bool small = text.Contains('/') || figures.Any(x => x.Piece.Size <= .85 * a.Size || Math.Abs(x.Piece.At.Y - a.At.Y) >= .2 * letter);
            if (Figures.Match(text) is not { Success: true } fraction || !(fraction.Groups["n"].Success ? Fits(fraction.Groups["n"].Value, fraction.Groups["d"].Value) && (small || mark)
                : Halving(text) ? small || mark : Odd(text) && small && !whole && !top)) return null;
            text = " " + text;
        }
        return (a with { Text = a.Text.Trim() + text + (mark ? "\"" : "") + rest, At = new(way * (start + right) / 2, a.At.Y), W = right - start },
            [.. row.Where(x => !x.Part.Groups["next"].Success).Select(x => x.Piece)]);
    }
    // What a fraction of an inch can be: the lower number is a halving of the inch, the top number is odd and smaller.
    static bool Halving(string figures) => figures is "2" or "4" or "8" or "16" or "32" or "64";
    static bool Odd(string figures) => figures.Length is 1 or 2 && figures[0] != '0' && (figures[^1] - '0') % 2 == 1;
    static bool Fits(string n, string d) => Halving(d) && Odd(n) && int.Parse(n, CultureInfo.InvariantCulture) < int.Parse(d, CultureInfo.InvariantCulture);
    // 34 is 3 over 4, and 116 is 1 over 16. There is never more than one way.
    static string Apart(string figures) => Halving(figures) || figures.Length is < 2 or > 4 || !figures.All(char.IsAsciiDigit) ? figures
        : Enumerable.Range(1, figures.Length - 1).Where(i => Fits(figures[..i], figures[i..])).Select(i => $"{figures[..i]} {figures[i..]}").FirstOrDefault() ?? figures;
    // Some drawings letter every figure as a text of its own: 2 . 9 0. A row of such pieces is joined when together they are exactly
    // one length. The step from one to the next is small; where it is wider only a foot mark, an inch mark or a point proves the row.
    static readonly Regex Figure = new(@"^[-+\d'""./]{1,4}$", RegexOptions.CultureInvariant);
    static List<TextPiece> Letters(List<TextPiece> pieces)
    {
        var parts = pieces.Where(p => p.W > 0 && p.H > 0 && Figure.IsMatch(Vertical.Normal(p.Text))).OrderBy(p => p.At.X).ToList();
        if (parts.Count < 3) return pieces;
        var used = new HashSet<TextPiece>(ReferenceEqualityComparer.Instance);
        List<TextPiece> joined = [];
        foreach (var first in parts)
        {
            if (used.Contains(first)) continue;
            List<TextPiece> row = [first];
            double letter = first.Size, right = first.At.X + first.W / 2, middle = first.At.Y;
            string text = Vertical.Normal(first.Text);
            bool wide = false, above = false, lower = false;
            foreach (var p in parts.Where(p => p != first && !used.Contains(p) && p.At.X > first.At.X))
            {
                double size = Math.Max(letter, p.Size), gap = p.At.X - p.W / 2 - right, off = Math.Abs(p.At.Y - middle);
                if (gap > .9 * size) break;
                if (off > .6 * size || gap < -.3 * size) { above |= off <= 1.2 * size && char.IsAsciiDigit(p.Text.Trim()[0]); continue; }
                lower |= off > .2 * size;
                wide |= gap > .35 * size;
                row.Add(p); text += Vertical.Normal(p.Text);
                right = p.At.X + p.W / 2;
                if (p.Size > letter) (letter, middle) = (p.Size, p.At.Y);
            }
            // 1 over 2 behind the inches is a fraction (Fractions), not one more figure of the inches.
            if (row.Count < 3 || above && lower || wide && !text.Contains('\'') && !text.Contains('"') && !text.Contains('.')) continue;
            text = Vertical.Normal(text);
            if (Lengths(text) is not [{ Start: 0 } only] || only.End != text.Length) continue;
            used.UnionWith(row);
            double left = first.At.X - first.W / 2;
            joined.Add(new(text, new((left + right) / 2, middle), letter) { W = right - left, H = letter });
        }
        return joined.Count == 0 ? pieces : [.. pieces.Where(p => !used.Contains(p)), .. joined];
    }

    // How far the click is from a number inside its line, along the line.
    // back: the line is read from the top down, or from right to left where it stands upside down.
    static double Along(TextPiece line, string text, Length f, Pt at, bool back)
    {
        double whole = Wide(text, 0, text.Length), size = Climbs(line) ? line.H : line.W;
        double click = size / 2 + (Climbs(line) ? (back ? at.Y - line.At.Y : line.At.Y - at.Y) : (back ? line.At.X - at.X : at.X - line.At.X));
        double from = Wide(text, 0, f.Start) / whole * size, to = Wide(text, 0, f.End) / whole * size;
        return Math.Max(0, Math.Max(from - click, click - to));
    }
    static double Wide(string text, int from, int to)
    {
        double sum = 0;
        for (int i = from; i < to; i++) sum += text[i] switch { ' ' or '.' or ',' or ':' or ';' or '/' or 'I' => .28, '\'' => .2, '"' or '-' or '(' or ')' or '[' or ']' => .34, 'M' or 'W' => .85, >= 'A' => .69, _ => .556 };
        return sum;
    }

    // ---- Numbers ----------------------------------------------------------------------------------------------

    // The stroke of a stacked fraction is often drawn and not in the text: 7'-1 1 2" is 7'-1 1/2" and not 7'-1. A fraction of an inch has an odd number on top.
    // The top number can also run into the inches: 8'-03 4" is 8'-0 3/4" and not 8'-3". Read only where one reading is possible: 8'-115 16" is
    // 11 5/16 or 1 15/16 inches, and in 8'-11 2" the 11 can be whole and the top number lettered apart. What is left is a part of a number (Half).
    // 34" behind the inches is 3/4", also right against them where only one reading is possible: 2'-1114" is 11 1/4. In 9 1 2/" the stroke comes last, and in 9 1 /2" there is a space at it.
    // Numbers of a row can be lettered without a space: 1'-6"1'-11". Words can follow the fraction: 7'-8 12" R.O. In 8'-0 12" X 12" the 12" is a size.
    const string Lower = " (?<d>2|4|8|16|32|64)", Under = Lower + @"(?= ?(?:""|[\[(]|$))";
    static readonly Regex Stacked = new(@"(?<=\d' ?-? ?)(?<in>\d{1,4})(?: (?<n>\d{1,2}))?" + Lower + @"(?= ?(?:""|[\[()]|$)| [A-Z])", RegexOptions.CultureInvariant),
        Together = new(@"(?<=\d' ?-? ?)(?:(?<in>\d{1,2}) (?<f>\d{2,4})(?= ?"" ?(?:[\[(]|$|(?!X ?\d)[A-Z]))|\d{3,6}(?= ?""))", RegexOptions.CultureInvariant),
        Next = new(@"(?<=\d"")(?=\d)", RegexOptions.CultureInvariant), Late = new(@"(?<=\d' ?-? ?\d{1,2} \d{1,2} \d{1,2}) ?/ ?(?="")", RegexOptions.CultureInvariant),
        Stroke = new(@"(?<=\d' ?-? ?\d{1,2} \d{1,3}) ?/ ?(?=(?:2|4|8|16|32|64|128|256) ?(?:""|[\[(]|$))", RegexOptions.CultureInvariant);
    static string Clean(string raw) => Together.Replace(Stacked.Replace(Late.Replace(Next.Replace(Stroke.Replace(MarkerNames.Spelled(raw), "/"), " "), ""), m =>
    {
        string inches = m.Groups["in"].Value, under = m.Groups["d"].Value;
        if (m.Groups["n"].Success) return inches.Length < 3 && Fits(m.Groups["n"].Value, under) ? $"{inches} {m.Groups["n"].Value}/{under}" : m.Value;
        if (inches.Length == 1 || inches is "10" or "11") return m.Value;
        var ways = Enumerable.Range(0, inches.Length).Where(i => (i < 2 || inches[..i] is "10" or "11") && Fits(inches[i..], under)).ToList();
        return ways is [var at and > 0] ? $"{inches[..at]} {inches[at..]}/{under}" : m.Value;
    }), m =>
    {
        if (m.Groups["f"].Success) return $"{m.Groups["in"].Value} {Apart(m.Groups["f"].Value).Replace(' ', '/')}";
        var ways = new[] { 1, 2 }.Where(i => (i == 1 || m.Value[..2] is "10" or "11") && Apart(m.Value[i..]).Contains(' ')).ToList();
        return ways is [var at] ? $"{m.Value[..at]} {Apart(m.Value[at..]).Replace(' ', '/')}" : m.Value;
    });
    const string Fraction = @"(?:(?<n>\d{1,3})/(?<d>128|256)|(?<n>\d{1,2})/(?<d>\d{1,2}))", Inch = @"(?<in>\d{1,2}(?:\.\d{1,3})?)(?:[ -]*" + Fraction + ")?|" + Fraction;
    static readonly Regex Number = new(
        // The second number of a size stands right behind the X: 3'-0"x6'-8".
        @"(?:(?<=\d['""] ?[X×])|(?<![\w.,'""$#]|\d[-/]|\d' ?- ?|\d ?: ?))(?<sign>\+ ?|-)?(?:" +
        // 8' 6 with nothing behind it is 8'-6" and not 8 ft.
        @"(?<ft>\d{1,4})' (?:" + Inch + @")$|" +
        // 8'-1 1/8", 8' 1", 8'1 and 8'- 1 without the inch mark. 14' 2 STUDS has no inches in it. In 9'-O" the inches were misread, so it is not 9'.
        // 10'6X5'0 and 7'6' are no 10' and 7': a digit right behind the foot mark is a part of the number.
        @"(?<ft>\d{1,4})'(?:(?: ?- ?| ?)(?:" + Inch + @") ?""|(?: ?- ?|)(?:" + Inch + @")(?![\d'./""X])|(?! ?- ?[\dOIl]|\d))" +
        // 8 FT 6 IN is one height and not 8 ft.
        @"|(?<ft>\d{1,4}) ?(?:FT|FEET|FOOT)[ ,-]*(?:" + Inch + @") ?(?:""|IN(?:CH(?:ES)?)?\b)" +
        @"|(?<dft>\d{1,4}\.\d{1,3}) ?(?:'|FT\b|FEET\b)|(?<wft>\d{1,4}) ?(?:FT|FEET|FOOT)\b" +
        // 10-6" lacks its foot mark.
        @"|(?<lost>\d{1,2}) ?- ?(?<lin>\d|1[01])""" +
        @"|(?<inch>\d{1,4}(?:\.\d{1,3})?)(?:[ -]*" + Fraction + @")? ?(?:""|INCH(?:ES)?\b|IN\b(?! ))|(?<!\d )(?<inch>)" + Fraction + @" ?""" +
        @"|(?<mm>\d{1,3}[ ,]\d{3}|\d{2,6}(?:\.\d+)?) ?MM\b|(?<m>\d{1,4}\.\d{1,3}|\d{1,3},\d{1,2}|\d{1,3}) ?M\b" +
        @"|(?<bare>\d{1,4}\.\d{1,3})(?![\w'""/]|[.,-]\d)|(?<whole>\d{1,3}[ ,]\d{3}|\d{4,6})(?![\w'""/]|[.,-]\d))", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(Vertical.Runaway));
    // 1200 SF, 12.5 m² and 8.5% are no lengths, and 260.5 CM has a unit that is not read. SQ behind a number that has a unit (10" SQ) says something else.
    // A fraction behind the inches that is not read: without it the number would be wrong.
    static readonly Regex Cut = new(@"^ ?\d{1,3} ?/ ?\d", RegexOptions.CultureInvariant), Squared = new(@"^[²³]", RegexOptions.CultureInvariant),
        Quantity = new(@"^ ?(?:[%°]|M[²³]|(?:M[23]|CM|SQ|SF|KG|LBS?|PSF|PSI|PLF|KPA|MPA|KN)\b)", RegexOptions.CultureInvariant);
    // The foot mark and a dash with nothing after it: the inches are lettered apart and were not found. The same for a figure of a fraction: 9'-8 4", 9'-0 3.
    // Nobody letters 3 inches as 03 without an inch mark: that is 0 and a top number.
    static readonly Regex Half = new(@"\d' ?-$|\d' ?-? ?\d{1,4}(?: \d{1,2})?" + Under + @"|\d' ?-? ?\d{1,4}(?: \d{1,2})+ ?/? ?""?$|\d' ?-? ?0[1-9](?![\d.""]| ""|[ -]*\d{1,2}/\d)", RegexOptions.CultureInvariant);
    // 1/4" = 1'-0" is a scale.
    static readonly Regex Scale = new(@""" ?= ?\d+'", RegexOptions.CultureInvariant);
    // 24° 21' 09" is an angle and not 21'-9". In 45° 9'-0" the dash shows that a length follows.
    static readonly Regex Angle = new(@"\d ?[°º˚] ?\d{1,2}(?:\.\d+)? ?'(?! ?-)(?: ?\d{1,2}(?:\.\d+)? ?"")?", RegexOptions.CultureInvariant);

    static List<Length> Lengths(string text)
    {
        List<Length> found = [];
        // The mark of the lowest floor is often a bare 0. It is a number only beside the name of a level (Answer).
        if (text is "0" or "±0") return [new(text.Length - 1, text.Length, text, [new(0, "0", false), new(0, "0 mm", true)])];
        if (Scale.IsMatch(text) || Half.IsMatch(text)) return found;
        var angles = Angle.Matches(text);
        foreach (Match m in Number.Matches(text))
            if (!angles.Any(a => m.Index < a.Index + a.Length && a.Index < m.Index + m.Length) && Values(m) is { Length: > 0 } values && (m.Value.TrimEnd().EndsWith('"') || !Cut.IsMatch(text[(m.Index + m.Length)..])) && !Squared.IsMatch(text[(m.Index + m.Length)..]) && (values[0].Assumed == null || !Quantity.IsMatch(text[(m.Index + m.Length)..]))) found.Add(new(m.Index, m.Index + m.Length, m.Value.Trim(), values));
        return Pairs(text, found);
    }

    static decimal? Dec(string s) => decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? v : null;
    static PrintedLength[] Values(Match m)
    {
        string G(string name) => m.Groups[name].Value;
        int sign = G("sign").StartsWith('-') ? -1 : 1;
        PrintedLength Of(decimal feet, string entry, bool metric, string? assumed = null) => new(sign * feet, (sign < 0 ? "-" : "") + entry, metric, assumed);
        PrintedLength Mm(string digits, string? assumed = null) => Of(Dec(digits)!.Value / 304.8m, digits + " mm", true, assumed);
        PrintedLength Metres(string digits, string? assumed = null) => Of(Dec(digits)!.Value / .3048m, digits + " m", true, assumed);
        decimal part = 0;string fraction = "";
        if (m.Groups["n"].Success)
        {
            decimal n = Dec(G("n"))!.Value, d = Dec(G("d"))!.Value;
            if (d == 0 || n >= d) return [];
            // 8'-111/2" is 11 1/2 inches. In 8'-111/16" nothing says where the fraction starts.
            var whole = m.Groups["in"].Success ? m.Groups["in"] : m.Groups["inch"];
            if (whole.Length > 0 && whole.Index + whole.Length == m.Groups["n"].Index && (d > 8 || G("n").Length > 1)) return [];
            if (whole.Value.Contains('.')) return [];
            part = n / d; fraction = $"{G("n")}/{G("d")}";
        }
        if (m.Groups["ft"].Success)
        {
            decimal inches = (Dec(G("in")) ?? 0) + part;
            if (inches >= 12) return [];
            string shown = string.Join(" ", new[] { G("in"), fraction }.Where(x => x != ""));
            return [Of(Dec(G("ft"))!.Value + inches / 12, $"{G("ft")}'" + (shown == "" ? "-0\"" : $"-{shown}\""), false)];
        }
        if (m.Groups["dft"].Success) return [Of(Dec(G("dft"))!.Value, G("dft"), false)];
        if (m.Groups["wft"].Success) return [Of(Dec(G("wft"))!.Value, G("wft") + "'-0\"", false)];
        if (m.Groups["lost"].Success) return [Of(Dec(G("lost"))!.Value + Dec(G("lin"))!.Value / 12, $"{G("lost")}'-{G("lin")}\"", false, $"The foot mark is missing at {m.Value.Trim()}. It was read as {G("lost")}'-{G("lin")}\".")];
        if (m.Groups["inch"].Success) return [Of(((Dec(G("inch")) ?? 0) + part) / 12, string.Join(" ", new[] { G("inch"), fraction }.Where(x => x != "")) + "\"", false)];
        if (m.Groups["mm"].Success) return [Mm(G("mm").Replace(" ", "").Replace(",", ""))];
        if (m.Groups["m"].Success) return [Metres(G("m").Replace(',', '.'))];
        string printed = m.Value.Trim();
        if (m.Groups["whole"].Success) return [Mm(G("whole").Replace(" ", "").Replace(",", ""), $"No unit is printed at {printed}. It was taken as millimetres.")];
        // A number with decimals can be metres or feet. The unit is taken only when the other one gives no possible height.
        string bare = G("bare");
        return [Metres(bare, $"No unit is printed at {printed}. It was taken as metres, because {printed} ft is not a possible height."),
            Of(Dec(bare)!.Value, bare, false, $"No unit is printed at {printed}. It was taken as feet, because {printed} m is not a possible height.")];
    }

    // One height printed in feet and in metric units (8'-1" [2.46M], 9'-0" / 2743) is one print. The value in feet is kept when the
    // two agree within the rounding of the coarser one. Two that do not agree are both offered.
    static readonly Regex Between = new(@"^ ?[\[(/]? ?$", RegexOptions.CultureInvariant);
    static List<Length> Pairs(string text, List<Length> found)
    {
        List<Length> result = [];
        for (int i = 0; i < found.Count; i++)
        {
            var a = found[i];
            if (i + 1 < found.Count && found[i + 1] is var b && Between.IsMatch(text[a.End..b.Start]))
            {
                bool Imperial(Length l) => l.Values is [{ Metric: false, Assumed: null }];
                var feet = Imperial(a) ? a : b; var metric = Imperial(a) ? b : a;
                // 2743 behind the feet has no unit of its own: the feet say what it is, when the two agree.
                if (Imperial(feet) && !Imperial(metric) && metric.Values.FirstOrDefault(v => v.Metric) is { } other)
                {
                    string between = text[a.End..b.Start].Trim();
                    int end = b.End + (b.End < text.Length && text[b.End] is ']' or ')' ? 1 : 0);
                    bool agree = Math.Abs(other.Feet - feet.Values[0].Feet) <= Step(other.Entry) + Step(feet.Values[0].Entry);
                    if (agree || other.Assumed == null && between != "")
                    {
                        result.Add(new(a.Start, end, text[a.Start..end], agree ? feet.Values : [feet.Values[0], other]));
                        i++; continue;
                    }
                }
            }
            result.Add(a);
        }
        return result;
    }
    // How far a printed value can be from the true one, in feet: a unit in its last place. Feet and inches are printed to a quarter inch or finer.
    static decimal Step(string entry)
    {
        int point = entry.IndexOf('.');
        decimal last = 1;
        if (point >= 0) for (int i = point + 1; i < entry.Length && char.IsAsciiDigit(entry[i]); i++) last /= 10;
        return entry.EndsWith(" mm", StringComparison.Ordinal) ? last / 304.8m : entry.EndsWith(" m", StringComparison.Ordinal) ? last / .3048m : entry.Contains('"') ? 1m / 24 : last;
    }

    // ---- Level marks ------------------------------------------------------------------------------------------

    static readonly Regex HeightWords = new(@"\b(?:AFF|ABOVE|HIGH|HEIGHTS?|HT|HGT|TALL|CLEAR|CLR|CLG|CEILINGS?|CH|C/H|BULKHEADS?|BH|B/H|SOFFITS?|GWB|GYP|GB|ACT|TO FLOOR|TO FLR)\b", RegexOptions.NonBacktracking);
    static readonly Regex Says = new(@"\b(?:EL|ELEV|ELEVATION|RL|DATUM|GEODETIC)\b", RegexOptions.NonBacktracking);
    static readonly Regex LevelWords = new(@"\b(?:LEVEL|LVL|FFE|FFL|TFE|[BGLMU]FE|T/O|TO[BCDFSW]|TOP OF|TOP PLATE|GRADE|(?:FIRST|SECOND|THIRD|FOURTH|FIFTH|GROUND|MAIN|UPPER|LOWER|BASEMENT|GARAGE|\d{1,2}(?:ST|ND|RD|TH)) (?:FLOOR|FLR|FL))\b|\b(?:BASEMENT|BSMT|ROOF|PENTHOUSE|GARAGE|MEZZANINE|MEZZ|FLOOR|FLR|SLAB|ROOF PLAN|EAVES?|PARAPET|RIDGE)$|^[LBP]\d{1,2}$", RegexOptions.NonBacktracking);

    // Why a number is an elevation or a level and no height, or null.
    static string? LevelMark(TextPiece line, string text, Length f, List<TextPiece> all)
    {
        const string Elevation = "an elevation", Level = "the level of a floor, a roof or another part of the building";
        string before = text[..f.Start], after = text[f.End..];
        // In a long sentence only the words around the number say what it is.
        string words = ((before.Length > 40 ? before[^40..] : before) + " " + (after.Length > 25 ? after[..25] : after)).Trim();
        words = HighRoof.Replace(words, "");
        if (Says.IsMatch(words)) return Elevation;
        // Below zero is never a height, whatever words stand beside it.
        if (f.Print[0] == '-') return Elevation;
        // U/S CEILING 974'-2": no ceiling is that high above its floor.
        bool tall = f.Values.All(v => v.Feet > Highest);
        if (HeightWords.IsMatch(words)) return tall ? Elevation : null;
        // 5 1/2" SLAB is how thick it is: a level is never lettered in inches alone.
        if (Names(words)) return f.Print[0] != '+' && f.Values.All(v => v.Entry.EndsWith('"') && !v.Entry.Contains('\'')) ? null : Level;
        bool signed = f.Print[0] is '+' or '-';
        // The name of a level stands over, under or beside its value as a text of its own. Turned numbers are dimensions.
        if (words.Any(char.IsAsciiLetter) || Turned(line)) return signed ? Elevation : null;
        double letter = Letter(line);
        foreach (var p in all.Where(p => p != line && !Turned(p) && p.Text.Length is >= 2 and <= 60))
        {
            double dx = Math.Abs(p.At.X - line.At.X) - (p.W + line.W) / 2, dy = Math.Abs(p.At.Y - line.At.Y) - (p.H + line.H) / 2;
            // A name lettered on two lines has its second line between the first and the value: LVL 3 (NORTH), (EXG), 28'-3".
            bool aligned = Math.Abs(p.At.X - p.W / 2 - line.At.X + line.W / 2) <= letter;
            if (!(dx < 0 && dy <= (aligned ? 3 : 2) * letter || dx <= 6 * letter && dy < -.4 * letter)) continue;
            var name = HighRoof.Replace(Bracket.Replace(Clean(p.Text), ""), "");
            if (Lengths(name).Count > 0) continue;
            if (Says.IsMatch(name) && name.Length <= 30) return Elevation;
            bool room = !tall && Room.IsMatch(name) && p.At.Y > line.At.Y;
            if (HeightWords.IsMatch(name) ? tall : !room && Names(name)) return tall ? Elevation : Level;
            if (HeightWords.IsMatch(name)) signed = false;
        }
        // +3.20 is lettered like an elevation. +9'-0" with CEILING beside it is a height above the floor.
        return signed ? Elevation : null;
    }
    // The name of a room as well: a number over 2 CAR GARAGE can be the height of its ceiling.
    static readonly Regex Room = new(@"\bGARAGE$", RegexOptions.NonBacktracking);
    static readonly Regex Bracket = new(@"(?<=\w) ?\([A-Z0-9 .#-]+\)$", RegexOptions.CultureInvariant);
    // HIGH ROOF names a roof. The word says nothing about a height there.
    static readonly Regex HighRoof = new(@"\b(?:HIGH|LOW) (?=ROOF|EAVES?\b|PARAPET|RIDGE|LEVEL)", RegexOptions.CultureInvariant);
    static bool Names(string words) => LevelWords.IsMatch(words.TrimEnd('=', ':', '-', '@', ' ')) || MarkerNames.Read(words) is { Surface: "Level" or "Top" } || MarkerNames.Read(words) is { Surface: "Plate" or MarkerNames.Support, Led: true };

    static readonly Regex Tolerance = new(@"(?:\+ ?/ ?-|±|\+-|~)$", RegexOptions.CultureInvariant), ToleranceAfter = new(@"^ ?(?:\+ ?/ ?-|±|\+-)", RegexOptions.CultureInvariant),
        Verify = new(@"\b(?:VIF|APPROX|APPROXIMATE|APPROXIMATELY|VERIFY)\b", RegexOptions.NonBacktracking);
    static bool Approximately(string text, Length f) => Tolerance.IsMatch(text[..f.Start].TrimEnd()) || ToleranceAfter.IsMatch(text[f.End..]) || Verify.IsMatch(text);

    // ---- Two marks --------------------------------------------------------------------------------------------

    // The height between two level marks of one page: the upper one was clicked first. Said shows the subtraction with what is printed.
    public static ClickedPrint Difference(ClickedPrint upper, ClickedPrint lower)
    {
        ClickedPrint None(string said) => new(ClickKind.Other, "", "", [], said + " Click the mark of the floor below again, or type the height yourself.");
        if (lower.Choices.Count == 0) return None("No level could be read there.");
        var tops = upper.Choices.Take(upper.Own).ToArray();
        var floors = lower.Choices.Take(lower.Own).ToArray();
        // Datums.Difference refuses two marks in different units. In whole units it is exact enough to tell them apart; the value shown is that of the prints.
        static HeightNote Note(PrintedLength v) => new(1, "Level", v.Feet, "", "") { Unit = v.Metric ? Vertical.MetresMetric : Vertical.FeetByFloors };
        List<(PrintedLength Height, string Text)> found = [];
        foreach (var t in tops)
            foreach (var f in floors)
                if (Datums.Difference(Note(f), Note(t)) != null && Subtract(t, f) is var h && found.All(x => Math.Abs(x.Height.Feet - h.Feet) > .0001m))
                    found.Add((h, $"{t.Entry} minus {f.Entry} = {h.Entry}"));
        if (found.Count == 0) return None($"{upper.Print} and {lower.Print} are not in the same unit, so they were not subtracted.");
        if (found.All(x => x.Height.Feet == 0)) return None($"{upper.Print} and {lower.Print} are the same level.");
        if (found.All(x => x.Height.Feet <= 0)) return None($"{lower.Print} is higher than {upper.Print}. The second mark must be the floor below the first.");
        var possible = found.Where(x => x.Height.Possible).ToArray();
        string print = $"{upper.Print} minus {lower.Print}";
        string more = (upper.Approximate || lower.Approximate ? " The drawing says that one of the two is approximate." : "") + (upper.Method == null && lower.Method == null ? "" : ByRecognition);
        ClickedPrint Say(ClickKind kind, IEnumerable<(PrintedLength Height, string Text)> all, string said) =>
            new(kind, print, print, [.. all.Select(x => x.Height)], said + more) { Own = 1, Approximate = upper.Approximate || lower.Approximate, Method = upper.Method ?? lower.Method };
        if (possible.Length == 0) return Say(ClickKind.Other, found, $"{found[0].Text}. {Outside(found[0].Height.Entry, found[0].Height.Feet, false)}");
        if (possible.Length > 1) return Say(ClickKind.Choose, possible, "No unit is printed at these marks. They can be metres or feet: " + string.Join(", or ", possible.Select(x => x.Text)) + ". Choose one.");
        string[] Units(PrintedLength[] marks) => [.. marks.Where(v => v.Assumed != null && v.Metric == possible[0].Height.Metric).Select(v => !v.Metric ? "feet" : v.Entry.EndsWith(" mm", StringComparison.Ordinal) ? "millimetres" : "metres")];
        var units = Units(tops).Concat(Units(floors)).ToArray();
        return Say(ClickKind.Height, possible, possible[0].Text + "." + (units.Length == 0 ? "" : $" No unit is printed at {(units.Length == 1 ? "one of these marks. It was" : "these marks. They were")} taken as {string.Join(" and ", units.Distinct())}.")
            + " Check that no other floor is between the two marks.");
    }
    // The two values, in feet, whose difference this height is: a mark without a unit has one for each unit.
    public static decimal[] Marks(ClickedPrint upper, ClickedPrint lower, decimal feet) => upper.Choices.Take(upper.Own)
        .SelectMany(t => lower.Choices.Take(lower.Own).Where(f => f.Metric == t.Metric && Math.Abs(t.Feet - f.Feet - feet) < .0005m).Select(f => new[] { t.Feet, f.Feet })).FirstOrDefault() ?? [upper.Choices[0].Feet, lower.Choices[0].Feet];
    static PrintedLength Subtract(PrintedLength top, PrintedLength floor)
    {
        decimal feet = top.Feet - floor.Feet;
        if (top.Metric)
        {
            bool metres = top.Entry.EndsWith(" m", StringComparison.Ordinal) || floor.Entry.EndsWith(" m", StringComparison.Ordinal);
            return new(feet, metres ? $"{decimal.Round(feet * .3048m, 4):0.000#} m" : $"{decimal.Round(feet * 304.8m, 2):0.##} mm", true);
        }
        // Feet and inches when the marks are: 109'-1 1/8" minus 100'-0" is 9'-1 1/8".
        return new(feet, top.Entry.Contains('"') || floor.Entry.Contains('"') ? Inches(feet) ?? $"{feet:0.####}" : $"{feet:0.####}", false);
    }
    static string? Inches(decimal feet)
    {
        decimal parts = feet * 768;
        long whole = (long)decimal.Round(parts);
        if (Math.Abs(parts - whole) > .01m || whole < 0) return null;
        long inches = whole / 64 % 12, n = whole % 64, d = 64;
        while (n > 0 && n % 2 == 0) { n /= 2; d /= 2; }
        return $"{whole / 768}'-{inches}{(n > 0 ? $" {n}/{d}" : "")}\"";
    }
}

// One click: the page, the place, and what was read there.
public record PickedPlace(int Page, Pt At, ClickedPrint Print);

// One measurement in the list of the window. Why is null when it can take the height, and gives the reason when it cannot.
public record PickRow(Guid Trace, int Page, bool Ceiling, string Name, decimal? Now, string From, string? Why)
{
    public string Kind => Ceiling ? "Ceiling" : "Wall";
    public string Present => Now is decimal feet ? $"{FloorHeights.Ft(feet)} • {From}" : From;
}

public record PickPlan(Project Before, Project After, decimal Feet, PickRow[] Changed, PickRow[] Refused)
{
    // The whole job before and after, in the words of Floor heights.
    public string Totals() => new FloorPlan(Before, After, false, [.. Changed.Select(r => new FloorItem(r.Trace, r.Page, r.Ceiling, r.Name, r.Now, Feet, null, false))]).Totals().Replace("With these heights:", "With this height:");
    public Project Save()
    {
        Rules.Require(Changed.Length > 0, Refused.Length > 0 ? "None of the ticked measurements can take this height. The list says why." : "Tick at least one wall or ceiling to use this height for.");
        return After;
    }
    // How many measurements take it: "2 walls and 1 ceiling".
    public string Count => string.Join(" and ", new[] { (N: Changed.Count(r => !r.Ceiling), Kind: "wall"), (N: Changed.Count(r => r.Ceiling), Kind: "ceiling") }.Where(x => x.N > 0).Select(x => FloorHeights.Count(x.N, x.Kind)));
    // For the status line after saving.
    public string Done()
    {
        return $"{FloorHeights.Ft(Feet)} saved for {Count}. Undo edit puts {(Changed.Length == 1 ? "it" : "them")} back." + (Refused.Length == 0 ? "" : $" Not changed: {string.Join(", ", Refused.Take(5).Select(r => $"page {r.Page} {r.Kind.ToLowerInvariant()} {r.Name}"))}{(Refused.Length > 5 ? $" and {Refused.Length - 5} more" : "")}.");
    }
}

public static class HeightPick
{
    // Said under the box about a typed height outside the usual limits. It can still be saved.
    public static string Unusual(decimal feet) => feet is < ClickedHeight.Lowest or > ClickedHeight.Highest
        ? $"{FloorHeights.Ft(feet)} is an unusual height for a wall or ceiling. Add \" for inches or mm for millimetres." : "";
    // The height in the box, read the way Floor heights and Heights read theirs.
    public static decimal Read(string text)
    {
        Rules.Require(!string.IsNullOrWhiteSpace(text), "Type the height first.");
        decimal feet;
        try { feet = Vertical.Dimension(text); }
        catch (Exception e) when (e is ArgumentException or FormatException or OverflowException)
        { throw new ArgumentException($"\"{text.Trim()}\" is not a height. Type it like 9, 9' 6\", 114\" or 2700 mm."); }
        Rules.Require(feet > 0, "A height must be more than 0.");
        Rules.Require(feet <= 500, $"{FloorHeights.Ft(feet)} is too high. Add \" for inches or mm for millimetres.");
        return feet;
    }

    // Every measurement of the job. The reasons are those of Floor heights: a locked height, a bulkhead, a vault or a wall of varying
    // height never changes here. Only a note the drawings disagree about is different: a click for that one room settles it.
    public static PickRow[] Rows(Project job, decimal? feet)
    {
        var open = job with { Traces = [.. job.Traces.Select(t => !t.Locked && HeightStatus.Unresolved(t.HeightStatus) ? t with { HeightStatus = null } : t)] };
        // Without a height yet, only the reasons that hold for every height are given.
        var items = FloorHeights.Plan(open, job.Traces.Select(t => t.Page).Distinct().Select(p => new FloorEntry(p, feet ?? ClickedHeight.Highest, feet ?? ClickedHeight.Highest)), true, false).Items.ToDictionary(i => i.Trace);
        return [.. job.Traces.OrderBy(t => t.Page).Select(t =>
        {
            var i = items[t.Id];
            return new PickRow(t.Id, t.Page, t.Ceiling, i.Name, i.Now, From(t), feet == null && i.Refused ? null : i.Why);
        })];
    }
    static string From(Trace t)
    {
        string from = t.HeightSource ?? (t.Ceiling ? t.CeilingLevel == null ? "" : "source not recorded" : t.ScannedRoom == null ? "typed for this wall" : "from Scan building");
        if (HeightStatus.Unresolved(t.HeightStatus)) from = (t.HeightStatus == HeightStatus.Conflict ? "the drawings disagree" : "a height note fits more than one room") + (from == "" ? "" : " • " + from);
        return from == "" ? "no height yet" : from.Length > 70 ? from[..70] + "…" : from;
    }

    // Begins with "Manual", so Auto heights, readiness, the review queue and the colours treat it as a height set by hand (PickedNotes,
    // Readiness), and goes on with words of its own: "Manual vault", "Manual gable" and "Manual bulkhead side" have a meaning. Projects carry this text.
    public static string Source(IReadOnlyList<PickedPlace> places, decimal feet, ClickedPrint read) => Printed(read, feet) is { } print
        ? $"Manual • picked on page {places[0].Page}: {print}" : $"Manual • typed at a place clicked on page {places[0].Page}";
    // The number on the drawing that has this value, of all that stand at the click. Null when none has it.
    static string? Printed(ClickedPrint read, decimal feet) => read.Print != "" && read.Choices.FirstOrDefault(c => Math.Abs(c.Feet - feet) < .0005m) is { } choice ? choice.Print ?? read.Print : null;

    // places: the clicked place, and with two marks the one of the floor below as well. read: what the window shows, the print or the
    // difference of the two. feet is the height in the box, which the user may have changed.
    public static PickPlan Plan(Project job, IReadOnlyList<PickedPlace> places, ClickedPrint read, decimal feet, IReadOnlyCollection<Guid> ticked, bool locks)
    {
        var rows = Rows(job, feet).Where(r => ticked.Contains(r.Trace)).ToArray();
        var changing = rows.Where(r => r.Why == null).ToDictionary(r => r.Trace);
        string source = Source(places, feet, read), status = locks ? HeightStatus.Confirmed : "picked by hand";
        string? print = Printed(read, feet);
        bool printed = print != null, two = printed && places.Count > 1;
        decimal[] values = two ? ClickedHeight.Marks(places[0].Print, places[1].Print, feet) : [feet];
        var traces = job.Traces.Select(t =>
        {
            if (!changing.ContainsKey(t.Id)) return t;
            // Where it was clicked, for "go to source". A height the user typed instead has the place, and no words of the drawing.
            var refs = places.Take(two ? 2 : 1).Select((p, i) => new SourceRef(job.Drawing, p.Page, p.At, printed ? p.Print.Method ?? "PDF text" : "typed by hand", status,
                two ? "Level" : t.Ceiling ? "Ceiling" : "Wall", values[i], two ? p.Print.Print : print ?? "typed at this place")).ToArray();
            var changed = ReviewBoard.WithHeight(t, feet) with { HeightSource = source, HeightEvidence = new(source, refs) };
            return locks ? changed with { Locked = true, HeightStatus = HeightStatus.Confirmed } : changed;
        }).ToArray();
        var after = changing.Count == 0 ? job : job with { Traces = traces };
        if (changing.Count > 0) after.Calculate();
        return new(job, after, feet, [.. rows.Where(r => r.Why == null)], [.. rows.Where(r => r.Why != null)]);
    }
}
