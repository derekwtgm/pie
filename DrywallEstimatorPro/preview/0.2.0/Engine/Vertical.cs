using System.Text.RegularExpressions;
namespace Drywall;

public record HeightNote(int Page,string Surface,decimal Feet,string Line,string Sheet)
{
    public override string ToString()=>$"p{Page} {Sheet} • {Surface} {Feet:0.###} ft • {Line}";
}
public static class Vertical
{
    public static decimal Dimension(string input)
    {
        var s=input.Trim().ToUpperInvariant();
        foreach(var (unit,divisor) in new[]{("MM",304.8m),("M",.3048m),("FT",1m)})
            if(s.EndsWith(unit,StringComparison.Ordinal))
            {
                var value=s[..^unit.Length].Trim();
                Rules.Require(Regex.IsMatch(value,@"^\d+(\.\d+)?$"),"Check the dimension.");
                return Feet.Parse(value)/divisor;
            }
        return Feet.Parse(s);
    }

    static readonly Regex Label=new(@"\b(U/S OF FIN CEILING|WALL HEIGHT|WALL HT|PARTITION HEIGHT|CEILING HEIGHT|CEILING HT|CLG HT|CLG|CEILING|U/S STRUCTURE|T/O WALL|FINISHED FLOOR|FFE|ACT|GWB)\b[.:= ]*(.+)$",RegexOptions.NonBacktracking);
    static readonly Regex Value=new("""^([+-]?\d+(?:\.\d+)?\s*(?:MM|M|FT|'(?:\s*-?\s*(?:\d+\s+)?\d+(?:/\d+)?")?))\s*(AFF|A\.F\.F\.)?$""",RegexOptions.NonBacktracking);
    static readonly string[] Types=["REFLECTED CEILING PLAN","FOUNDATION PLAN","BASEMENT PLAN","ROOF PLAN","INTERIOR ELEVATION","BUILDING ELEVATION","BUILDING SECTION","WALL SECTION","ROOM FINISH SCHEDULE","GENERAL NOTES","DRAWING INDEX","FLOOR PLAN","DETAIL","REVISION"];
    public static IEnumerable<HeightNote> Read(int page,string text)
    {
        var upper=text.ToUpperInvariant().Replace('′','\'').Replace('″','"').Replace('’','\'').Replace('”','"');
        // Join only a standalone level marker and an immediately following dimension.
        upper=Regex.Replace(upper,@"(?m)^(U/S OF FIN CEILING|CEILING HEIGHT|WALL HEIGHT|CLG HT|T/O WALL|FINISHED FLOOR)[ \t]*\r?\n(?=[ \t]*[+\-0-9])","$1 ");
        string sheet=Types.FirstOrDefault(upper.Contains)??"Unclassified";
        foreach(var raw in upper.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries))
        {
            if(raw.Length>300) continue;
            string line=Regex.Replace(raw.Trim(),@"\s+"," ");
            var label=Label.Match(line);
            if(!label.Success) continue;
            var value=Value.Match(label.Groups[2].Value);
            if(!value.Success) continue;
            var kind=label.Groups[1].Value switch {
                "WALL HEIGHT" or "WALL HT" or "PARTITION HEIGHT"=>"Wall",
                "U/S STRUCTURE"=>"Structure","T/O WALL"=>"Top","FINISHED FLOOR" or "FFE"=>"Floor",
                "ACT"=>"Acoustic","GWB"=>"Board note",_=>"Ceiling"};
            decimal height;
            string dim=value.Groups[1].Value;
            try {height=Dimension(dim.TrimStart('+','-'))*(dim.StartsWith('-')?-1:1);}
            catch(Exception e) when(e is ArgumentException or OverflowException){continue;}
            if(label.Groups[1].Value=="U/S OF FIN CEILING") kind="Ceiling datum";
            if(value.Groups[2].Success && kind is "Top" or "Structure" or "Floor") kind+=" AFF";
            yield return new(page,kind,height,raw.Trim(),sheet);
        }
    }
    // Caller explicitly selects applicable evidence for one scope and surface.
    public static string Status(IEnumerable<HeightNote> notes)
    {
        var a=notes.Distinct().ToArray();
        if(a.Length==0) return "Missing";
        if(a.Any(x=>x.Surface!=a[0].Surface)) return "Different surfaces";
        if(a.Max(x=>x.Feet)-a.Min(x=>x.Feet)>.001m) return "Conflict";
        return a.Select(x=>x.Page).Distinct().Count()>1?"High confidence":"Medium confidence";
    }
}
