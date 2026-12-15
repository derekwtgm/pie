using System.Text.RegularExpressions;

namespace Drywall;

public sealed partial class Blueprint
{
    record Glyph(double X, double Y, char Value);

    IEnumerable<string> Rows(int number)
    {
        var letters = new List<Glyph>();
        lock (Gate)
        {
            Rules.Require(doc != 0 && number > 0 && number <= Count, "Invalid schedule page.");
            var page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, "Cannot open schedule.");
            nint text = 0;
            try
            {
                text = FPDFText_LoadPage(page);
                int count = text == 0 ? 0 : FPDFText_CountChars(text);
                if (count > 250000) yield break;
                for (int i = 0; i < count; i++)
                {
                    uint code = FPDFText_GetUnicode(text,i);
                    if (code < 33 || code > 65535 ||
                        FPDFText_GetCharBox(text,i,out var l,out var r,out var b,out var t)==0) continue;
                    if (FPDF_PageToDevice(page,0,0,100000,100000,0,(l+r)/2,(b+t)/2,out int x,out int y)!=0)
                        letters.Add(new(x,y,char.ToUpperInvariant((char)code)));
                }
            }
            finally
            {
                if (text != 0) FPDFText_ClosePage(text);
                FPDF_ClosePage(page);
            }
        }
        double last = -1000;
        var ordered = letters.OrderBy(g=>g.Y).ToArray();
        int start = 0;
        foreach (var mark in ordered.Where(g=>g.Value==39))
        {
            if (mark.Y-last<450) continue;
            last = mark.Y;
            while (start<ordered.Length && ordered[start].Y<last-140) start++;
            int end = start;
            while (end<ordered.Length && ordered[end].Y<last+530) end++;
            yield return Join(ordered[start..end].ToList());
        }
    }

    static string Join(List<Glyph> row)
    {
        var result = new System.Text.StringBuilder();
        double previous = -1000;
        char prior = (char)0;
        foreach (var g in row.OrderBy(g=>g.X))
        {
            if (g.Value==prior && g.X-previous<25) continue;
            prior=g.Value;
            if (g.X-previous>440) result.Append('|');
            result.Append(g.Value);
            previous = g.X;
        }
        return result.ToString();
    }
    // Schedule rows are aligned on the foot marks. Text runs may split
    // inches from feet and interleave adjacent tables in extraction order.
    public PlanIndex IndexPlans(CancellationToken token)
    {
        var sizes = new HashSet<ScheduleSize>();
        var sheets=new List<SheetIndex>();
        var specs=new List<Specification>();
        var evidence=new List<PlanEvidence>();
        var notes = new List<string>();
        var warnings = new List<int>();
        var cue = new Regex(@"\b(?:GYP(?:SUM)?\.? *(?:BOARD|BD\.?|SHEATHING)|GWB|TYPE +X\b|DRYWALL|(?:CEILING|CLG)\.? *(?:HEIGHT|HT)S?\b)", RegexOptions.IgnoreCase);
        for (int page = 1; page <= Count; page++)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                string contents = ReadText(page);
                sheets.Add(SheetIndex.Read(page,contents));
                specs.AddRange(Specification.Read(page,contents).Distinct().Take(100));
                evidence.AddRange(PlanEvidence.Read(page,contents).Take(100));
                string flat = Regex.Replace(contents, @"\s+", "").ToUpperInvariant();
                if (flat.Contains("DOORSCHEDULE") || flat.Contains("WINDOWSCHEDULE"))
                {
                    foreach (string row in Rows(page))
                    {
                        token.ThrowIfCancellationRequested();
                        foreach (var entry in ScheduleSize.Parse(page,row))
                            if (flat.Contains(entry.Kind.ToUpperInvariant()+"SCHEDULE")) sizes.Add(entry);
                    }
                }
                foreach (var line in contents.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries)
                    .Where(l=>cue.IsMatch(l)).Distinct().Take(12))
                    notes.Add($"p{page}  {line.Trim()[..Math.Min(150,line.Trim().Length)]}");
            }
            catch (ArgumentException) { warnings.Add(page); }
        }
        return new(sizes.OrderBy(s=>s.Page).ThenBy(s=>s.Kind).ThenBy(s=>s.Tag.Length).ThenBy(s=>s.Tag).ToArray(),
            notes.ToArray(),warnings.ToArray()){ Evidence=evidence.ToArray(), Specifications=specs.ToArray(), Sheets=sheets.ToArray() };
    }
}

public record PlanIndex(ScheduleSize[] Sizes, string[] Notes, int[] Skipped)
{
    public PlanEvidence[] Evidence { get; init; }=[];
    public Specification[] Specifications { get; init; }=[];
    public SheetIndex[] Sheets { get; init; }=[];
}

public record ScheduleSize(int Page, string Kind, string Tag, decimal WidthInches, decimal HeightInches)
{
    const string Dimension = @"([0-9]{1,2})'-?([0-9]{1,2})(?:([1-7])/([248]))?""?\|";
    static readonly Regex Pattern = new(
        @"\|(?:([0-9]{1,3}[A-Z]?|D-?[0-9]{1,3})\|[A-Z0-9-]{0,20}DOORS?\||([A-Z]|W-?[0-9]{1,3})\|)"
        +Dimension+Dimension, RegexOptions.CultureInvariant);

    public static IEnumerable<ScheduleSize> Parse(int page, string row)
    {
        foreach (Match m in Pattern.Matches(row))
        {
            bool door = m.Groups[1].Success;
            int Value(int i) => int.Parse(m.Groups[i].Value);
            decimal Inches(int start)
            {
                if (Value(start+1)>11) return -1;
                decimal total = Value(start)*12+Value(start+1);
                if (!m.Groups[start+2].Success) return total;
                int numerator = Value(start+2), denominator = Value(start+3);
                return numerator < denominator ? total+(decimal)numerator/denominator : -1;
            }
            decimal width = Inches(3), height = Inches(7);
            if (width is < 6 or > 360 || height is < 6 or > 240 || (door && height<60)) continue;
            yield return new(page,door?"Door":"Window",m.Groups[door?1:2].Value,width,height);
        }
    }

    public static string FeetText(decimal inches) => FormattableString.Invariant($"{decimal.Floor(inches/12)}'-{inches%12:0.###}\"");
    public override string ToString() => $"p{Page}  {Kind} {Tag}   {FeetText(WidthInches)} × {FeetText(HeightInches)}";
}
