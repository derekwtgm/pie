using System.Text.RegularExpressions;

namespace Drywall;
public record SheetIndex(int Page,string Types,string Levels,string Scales)
{
    static readonly Regex Type=new(@"\b(?:FLOOR PLAN|REFLECTED CEILING PLAN|RCP|ROOF PLAN|SITE PLAN|(?:DOOR|WINDOW|FINISH|ROOM FINISH) SCHEDULE|(?:BUILDING |WALL )?SECTION|(?:INTERIOR |EXTERIOR )?ELEVATION|DETAIL|SPECIFICATION|GENERAL NOTE|PARTITION TYPE)S?\b");
    static readonly Regex Level=new(@"\b(?:LEVEL [A-Z]?\d{1,3}|(?:GROUND|MAIN|FIRST|SECOND|THIRD|FOURTH|\d{1,2}(?:ST|ND|RD|TH)) FLOOR|BASEMENT|PARKADE|MEZZANINE)\b");
    static readonly Regex Scale=new("""(?<![\d:])(?:1 *: *(?:10|20|25|50|75|100|125|150|200|250|500)\b|(?:1|3|[13]/(?:2|4|8|16|32)) *" *= *1 *'(?: *-? *0 *")?)""");
    public static SheetIndex Read(int page,string text)
    {
        var normalized=Regex.Replace(text.ToUpperInvariant().Replace('′',(char)39).Replace('″','"'),@"\s+"," ");
        string Get(Regex pattern)=>string.Join(", ",pattern.Matches(normalized).Select(m=>m.Value).Distinct().Take(8));
        return new(page,Get(Type),Get(Level),Get(Scale));
    }
    public override string ToString()=>$"p{Page} • {(Types==""?"Unclassified":Types)} • {Levels} • {(Scales==""?"Check scale":Scales)}";
}
