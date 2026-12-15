using System.Text.RegularExpressions;

namespace Drywall;

public sealed partial class Blueprint
{
    record Glyph(double X, double Y, char Value);

    IEnumerable<string> Rows(int number, Func<bool> found)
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
        // Rotate normalized device coordinates only when the current
        // orientation produced no schedule rows. Retain original page IDs.
        for (int turn=0; turn<4; turn++)
        {
            foreach (var row in JoinedRows(letters)) yield return row;
            if (found() || turn==3) yield break;
            letters=letters.Select(g=>new Glyph(g.Y,100000-g.X,g.Value)).ToList();
        }
    }

    static IEnumerable<string> JoinedRows(List<Glyph> letters)
    {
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
                bool combined=flat.Contains("WINDOWANDDOORSCHEDULE") || flat.Contains("DOORANDWINDOWSCHEDULE") ||
                    flat.Contains("WINDOW&DOORSCHEDULE") || flat.Contains("DOOR&WINDOWSCHEDULE");
                if (combined || flat.Contains("DOORSCHEDULE") || flat.Contains("WINDOWSCHEDULE"))
                {
                    int before=sizes.Count;
                    foreach (string row in Rows(page,()=>sizes.Count>before))
                    {
                        token.ThrowIfCancellationRequested();
                        foreach(var size in ScheduleSize.ParseCombined(page,row))
                            if(combined || flat.Contains(size.Kind.ToUpperInvariant()+"SCHEDULE")) sizes.Add(size);
                        foreach (var entry in ScheduleSize.Parse(page,row,flat.Contains("HEADHEIGHT")))
                            if (combined || flat.Contains(entry.Kind.ToUpperInvariant()+"SCHEDULE")) sizes.Add(entry);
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
    public string? Style { get; init; }
    public decimal? SillInches { get; init; }
    public bool Optional { get; init; }

    // Some combined tables put W x H in one cell and include a type column.
    // Require that type and both imperial dimensions before normalizing.
    static readonly Regex Compact=new(
        """\|(?<mark>[A-Z]?\d{1,3}[A-Z]?|[A-Z])\|(?<kind>WINDOW|DOOR)\|(?<w>\d{1,2}'-?\d{1,2}"?)[X×](?<h>\d{1,2}'-?\d{1,2}"?)(?=\||$)""",
        RegexOptions.CultureInvariant);
    public static IEnumerable<ScheduleSize> ParseCombined(int page,string row)
    {
        foreach(Match m in Compact.Matches(row))
        {
            string tag=m.Groups["mark"].Value;
            bool door=m.Groups["kind"].Value=="DOOR";
            var cells=row[(m.Index+m.Length)..].TrimStart('|').Split('|',2);
            string type=cells[0];
            decimal? Inches(string part)
            {
                string value=m.Groups[part].Value;
                try { return decimal.Round(Feet.Parse(value.TrimEnd('"')+'"')*12,3); }
                catch(ArgumentException) { return null; }
            }
            var w=Inches("w"); var h=Inches("h");
            if(w is null or <6 or >360 || h is null or <6 or >240 || door && h<60) continue;
            yield return new(page,door?"Door":"Window",tag,w.Value,h.Value)
            {
                Style=door?DoorStyle(type):type is "SLIDING" or "CASEMENT" or "AWNING" or "FIXED"?type:null
            };
        }
    }

    static string? DoorStyle(string value)
    {
        string s=value.Replace("-","");
        if(s.Contains("BIFOLD")) return "Bifold";
        if(s.Contains("POCKET")) return "Pocket";
        if(s.Contains("SLID") || s.Contains("BYPASS")) return "Sliding";
        if(s.Contains("GARAGE") || s.Contains("OVERHEAD") || s.Contains("ROLLUP")) return "Overhead";
        if(s.Contains("DOUBLE") || s.Contains("PAIR")) return "Double";
        if(s.Contains("CLOSET")) return "Closet";
        if(s.Contains("ARCH")) return "Archway";
        if(s.Contains("FULLHEIGHT")) return "Full height";
        if(s.Contains("SINGLE")) return "Single";
        return null;
    }

    const string Dimension = @"([0-9]{1,2})'-?([0-9]{1,2})(?:([1-7])/([248]))?""?\|";
    static readonly Regex Pattern = new(
        @"\|(?:([0-9]{1,3}[A-Z]?|D-?[0-9]{1,3})\|(?<style>[A-Z0-9-]{0,20}(?:DOORS?|ARCHWAY|OPENING))\||([A-Z]|W-?[0-9]{1,3})\|)"
        +Dimension+Dimension, RegexOptions.CultureInvariant);

    public static IEnumerable<ScheduleSize> Parse(int page, string row, bool headColumn=false)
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
            var tail=row[(m.Index+m.Length)..];
            string[] cells=tail.Split('|',7);
            decimal? sill=null;
            // Conventional operation, quantity, frame, head elevation columns.
            // Keep unknown values blank instead of assuming a standard sill.
            if(!door && headColumn && cells.Length>=4 && int.TryParse(cells[1],out _) &&
                Regex.IsMatch(cells[3],"""^\d{1,2}'-?\d{1,2}"?$"""))
            {
                try
                {
                    var head=decimal.Round(Feet.Parse(cells[3].TrimEnd('"')+'"')*12,3);
                    if(head>=height && head<=240) sill=head-height;
                }
                catch(ArgumentException) { }
            }
            string? style=door?DoorStyle(m.Groups["style"].Value):
                Regex.IsMatch(cells[0],@"^(?:SINGLEHUNG|DOUBLEHUNG|SLIDER|AWNING|CASEMENT|FIXED)(?:/[A-Z]+)?$") ? cells[0]:null;
            yield return new(page,door?"Door":"Window",m.Groups[door?1:2].Value,width,height)
                {Style=style,SillInches=sill,Optional=door && cells.Take(5).Any(x=>x.StartsWith("OPTIONAL"))};
        }
    }

    public static string FeetText(decimal inches) => FormattableString.Invariant($"{decimal.Floor(inches/12)}'-{inches%12:0.###}\"");
    public override string ToString() => $"p{Page}  {Kind} {Tag} {Style}  {FeetText(WidthInches)} × {FeetText(HeightInches)}"+
        (SillInches is decimal sill?$" • inferred sill {FeetText(sill)}":"")+(Optional?" • optional":"");
}
