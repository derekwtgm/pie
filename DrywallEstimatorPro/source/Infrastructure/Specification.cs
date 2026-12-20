using System.Text.RegularExpressions;

namespace Drywall;

public record Specification(int Page,string Assembly,string Reference,string Thickness,string Product,
    int? Layers,string Context,string Original)
{
    static readonly Regex AssemblyPattern=new(@"\b[WPAF]-?\d{1,3}[A-Z]?\b");
    static readonly Regex Listing=new(@"\bULC?(?:\s+DESIGN)?(?:\s+NO\.?)?\s*[-:#]?\s*[A-Z]{1,3}-?\d{2,5}\b");
    static readonly Regex Gauge=new("""(?<![\d/])(?:1/4|3/8|1/2|5/8|1)\s*(?:"|IN\b|INCH)|\b(?:6\.4|9\.5|12\.7|15\.9|16|25\.4)\s*MM\b""");
    static readonly Regex Count=new(@"\b(1|2|3|SINGLE|DOUBLE|TRIPLE|ONE|TWO|THREE)[ -]*(?:LAYERS?|PLIES)\b");
    static readonly Regex BoardText=new(@"\b(?:GWB|GYP(?:SUM)?\.? *(?:BOARD|BD|SHEATHING)|DRYWALL|PLASTERBOARD)\b");
    static readonly Regex Conditions=new(@"\b(?:FIRE[ -]RATED|\d+[- ]?(?:HR|HOUR)|ACOUSTIC|STC *\d+|SHAFT[ -]?WALL|DEMISING|GARAGE SEPARATION|EXTERIOR SHEATHING|EACH SIDE|ONE SIDE|SIDE [AB])\b");
    static readonly (Regex Pattern,string Name)[] Products=[
        (new(@"\bTYPE[ -]?X\b"),"Type X"),(new(@"\bTYPE[ -]?C\b"),"Type C"),
        (new(@"\bLIGHT[ -]?WEIGHT\b"),"Lightweight"),(new(@"\b(?:MOISTURE[ -]RESISTANT|MR)\b"),"Moisture resistant"),
        (new(@"\bABUSE[ -]RESISTANT\b"),"Abuse resistant"),(new(@"\bIMPACT[ -]RESISTANT\b"),"Impact resistant"),
        (new(@"\bCEMENT(?:ITIOUS)? (?:BOARD|BD)\b"),"Cement board"),(new(@"\bGLASS[ -]MAT\b"),"Glass mat"),
        (new(@"\bSHAFT[ -]?LINER\b"),"Shaftliner"),(new(@"\bSOUND[ -](?:DAMPENING|DAMPING|REDUCING)\b"),"Sound dampening"),
        (new(@"\bREGULAR\b"),"Regular")];
    public static IEnumerable<Specification> Read(int page,string text)
    {
        foreach(string raw in text.Split(['\n','\r'],StringSplitOptions.RemoveEmptyEntries))
        {
            if(raw.Length>500) continue;
            string line=Regex.Replace(raw.Trim().ToUpperInvariant().Replace('″','"').Replace("½","1/2")
                .Replace("⅝","5/8").Replace("¼","1/4").Replace("⅜","3/8"),@"\s+"," ");
            string reference=Listing.Match(line).Value;
            bool board=BoardText.IsMatch(line);
            if(!board && reference=="" && !Regex.IsMatch(line,@"CEMENT|GLASS[ -]MAT|SHAFT[ -]?LINER|TYPE[ -]?[XC]\b")) continue;
            string product=string.Join(" + ",Products.Where(p=>p.Pattern.IsMatch(line)).Select(p=>p.Name));
            if(product=="" && board) product="Gypsum • grade unspecified";
            if(product=="" && reference=="") continue;
            var counts=Count.Matches(line);
            int? layers=counts.Count!=1?null:counts[0].Groups[1].Value switch
            { "1" or "SINGLE" or "ONE"=>1,"2" or "TWO" or "DOUBLE"=>2,_=>3 };
            string Values(Regex pattern)=>string.Join(", ",pattern.Matches(line).Select(m=>m.Value).Distinct());
            yield return new(page,Values(AssemblyPattern),reference,Values(Gauge),product,layers,Values(Conditions),raw.Trim());
        }
    }
    public static string[] Review(IEnumerable<Specification> specs)
    {
        var result=new List<string>();
        foreach(var group in specs.GroupBy(s=>s.Assembly))
        {
            if(group.Key!="" && group.Select(s=>(s.Product,s.Thickness,s.Layers,s.Reference)).Distinct().Skip(1).Any())
                result.Add($"REVIEW {group.Key} • competing descriptions or different faces");
            foreach(var s in group)
            {
                bool incomplete=s.Product=="" || s.Thickness=="" || s.Layers==null || s.Assembly=="" ||
                    s.Assembly.Contains(',') || s.Thickness.Contains(',') || (s.Context.Contains("FIRE") && s.Reference=="");
                result.Add($"p{s.Page} {(incomplete?"CHECK":"")} {s.Assembly} {s.Reference} • {s.Layers?.ToString()??"?"} layer(s) {s.Thickness} {s.Product} • {s.Original}");
            }
        }
        return result.ToArray();
    }
}
