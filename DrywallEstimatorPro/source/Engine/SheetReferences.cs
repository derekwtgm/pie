using System.Text.RegularExpressions;
namespace Drywall;

// Section 10: cross-sheet references. Each page's own sheet number is read from its largest
// sheet-number lettering; callouts on it (1/A401, 3 over A-401 in a bubble, SECTION A-A,
// SEE A3.2) are read and joined to the page that carries that sheet number, when the set has it.
public static class SheetReferences
{
    public record Reference(int Page, string Kind, string? Detail, string Sheet, Pt At, string Text)
    {
        public int? Target { get; init; }
    }
    public record Sheet(int Page, string? Number, List<Reference> References);

    const string Num = @"[A-Z]{1,2}[- .]?\d{1,3}(?:\.\d{1,2})?[A-Z]?";
    static readonly Regex Number = new($"^(?:{Num})$", RegexOptions.CultureInvariant);
    static readonly Regex Slash = new($@"(?<![A-Z0-9])(?<d>\d{{1,2}}|[A-Z])\s*/\s*(?<s>{Num})(?![A-Z0-9])", RegexOptions.CultureInvariant);
    static readonly Regex See = new($@"\b(?:SEE|REFER TO|REF|ON)\s+(?:DWG\s+|DRAWING\s+|SHEET\s+|DETAIL\s+(?<d>\d{{1,2}})\s*/\s*)?(?<s>{Num})\b", RegexOptions.CultureInvariant);
    static readonly Regex Cut = new(@"\b(?:SECTION|SECT)\s+(?<d>[A-Z]{1,2})\s*-\s*\k<d>\b", RegexOptions.CultureInvariant);

    // Separators and zero padding do not change a sheet number: A-401, A401 and A 401 are one sheet.
    public static string Key(string number) => Regex.Replace(Regex.Replace(number.ToUpperInvariant(), @"[- ]", ""), @"(?<=[A-Z])0+(?=\d)", "");

    public static string? OwnNumber(IReadOnlyList<TextPiece> lines)
    {
        // Sheet numbers in the title block are lettered larger than any callout; the one furthest
        // right and lowest wins a tie (title blocks sit at the bottom right).
        var c = lines.Where(l => Number.IsMatch(Vertical.Normal(l.Text)) && Regex.IsMatch(l.Text, @"\d")).ToList();
        if (c.Count == 0) return null;
        double big = c.Max(l => l.Size);
        return c.Where(l => l.Size >= .9 * big).OrderByDescending(l => l.At.X + l.At.Y).Select(l => Vertical.Normal(l.Text)).First();
    }

    public static Sheet Read(int page, IReadOnlyList<TextPiece> lines)
    {
        string? own = OwnNumber(lines);
        var refs = new List<Reference>();
        foreach (var l in lines)
        {
            string t = Vertical.Normal(l.Text);
            if (t.Length > 120) continue;
            foreach (Match m in Slash.Matches(t)) if (!Regex.IsMatch(t, @"\d\s*/\s*\d")) refs.Add(new(page, "Detail", m.Groups["d"].Value, m.Groups["s"].Value, l.At, l.Text));
            foreach (Match m in See.Matches(t)) refs.Add(new(page, "See", m.Groups["d"].Success ? m.Groups["d"].Value : null, m.Groups["s"].Value, l.At, l.Text));
            foreach (Match m in Cut.Matches(t)) refs.Add(new(page, "Section cut", m.Groups["d"].Value, "", l.At, l.Text));
        }
        // Bubble callouts: a detail number lettered directly above a sheet number.
        var numbers = lines.Where(l => Number.IsMatch(Vertical.Normal(l.Text)) && Regex.IsMatch(l.Text, @"\d")).ToList();
        foreach (var s in numbers)
        {
            if (own != null && Vertical.Normal(s.Text) == own && s.Size >= .9 * numbers.Max(x => x.Size)) continue;
            var above = lines.FirstOrDefault(d => Regex.IsMatch(d.Text.Trim(), @"^(?:\d{1,2}|[A-Z])$") && Math.Abs(d.At.X - s.At.X) <= Math.Max(s.Size, 1.5)
                && s.At.Y - d.At.Y is > 0 and var gap && gap <= 2.6 * Math.Max(s.Size, d.Size));
            if (above != null) refs.Add(new(page, "Callout", above.Text.Trim(), Vertical.Normal(s.Text), s.At, above.Text.Trim() + "/" + s.Text.Trim()));
        }
        refs = refs.DistinctBy(r => (r.Kind, r.Detail, Key(r.Sheet), Math.Round(r.At.X), Math.Round(r.At.Y))).ToList();
        return new(page, own, refs);
    }

    // Joins references to pages by sheet number. A reference to the page itself, or to a sheet
    // this set does not hold, keeps no target.
    public static List<Sheet> Link(IReadOnlyList<Sheet> sheets)
    {
        var byNumber = sheets.Where(s => s.Number != null).GroupBy(s => Key(s.Number!)).Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => g.Single().Page);
        return sheets.Select(s => s with
        {
            References = s.References.Select(r => r.Sheet != "" && byNumber.TryGetValue(Key(r.Sheet), out int p) && p != s.Page ? r with { Target = p } : r).ToList()
        }).ToList();
    }
}
