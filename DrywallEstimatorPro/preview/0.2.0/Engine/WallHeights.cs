using System.Text.RegularExpressions;
namespace Drywall;

// Notes that give a low wall its height: "42\" HIGH PONY WALL", "36\" TALL GUARD RAIL WALL", "INTERIOR PARTIAL WALL -
// @ 1160MM AFF", on one line or wrapped over a few. They are read as a "Pony wall" only: a warning to trace that
// wall separately, never the height of a room's walls. Everything else that puts a height beside the word WALL
// (retaining walls, wall protection, wall-mounted fixtures, limits such as WALLS OVER 3'-0" HIGH) is left alone.
public static class WallHeights
{
    // From two feet, below which it is a curb or a base, to six and a half, above which a wall is no longer low.
    const decimal Lowest=2m,Highest=6.5m;

    const string V=@"(?<v>\d{1,2}'(?:[ -]{0,3}\d{1,2}(?: \d{1,2}/\d{1,2})?"")?|\d{2}(?: \d{1,2}/\d{1,2})?""|\d{1,2} ?FT|\d{3,4}(?: ?MM)?|\d\.\d{1,3} ?M)";
    const string State="(?:(?:NEW|EXISTING|EXIST|EXG|EX|PROPOSED|PROP|INTERIOR|INT) )*";
    const string Low="(?:HALF|PONY|KNEE|STUB|LOW|PARTIAL)(?: HEIGHT| HT)?";
    // Only words that leave it a framed wall inside the building may stand between the height and the wall.
    const string Kind="(?:(?:"+Low+"|GUARD ?RAIL|GUARD|NEW|EXISTING|INTERIOR|INT|DRYWALL|GYPSUM BOARD|GWB|GYP BD|STUD|FRAMED|WOOD FRAMED) )*";
    static readonly Regex Before=new(@"^(?:\d{1,3}\.? )?"+State+V+@" ?-?(?:HIGH|TALL|HT|H|\(H\)|\(HIGH\)) "+Kind+"(?:WALLS?|PARTITIONS?)(?<tail>.*)$",RegexOptions.NonBacktracking);
    static readonly Regex After=new(@"^(?:\d{1,3}\.? )?"+State+Low+" (?:WALLS?|PARTITIONS?)[ ,:-]*(?:@ ?|AT |TO )?"+V+@" ?-?(?:HIGH|TALL|HT|H|AFF|FF|(?:ABOVE|FROM) (?:THE )?(?:FIN(?:ISHED)? )?(?:FLOOR|FLR|SLAB))(?<tail>.*)$",RegexOptions.NonBacktracking);
    // KNEE WALL HEIGHT = 5'-2": the words say what the number is, so nothing has to follow it.
    static readonly Regex Named=new(@"^(?:\d{1,3}\.? )?"+State+Low+" (?:WALLS?|PARTITIONS?) (?:HEIGHT|HT|HGT) ?(?:[=:@-] ?|IS |AT )?"+V+"(?<tail>.*)$",RegexOptions.NonBacktracking);
    // GWB BULKHEAD @ 2100mm TO U.S. (to its underside), usually over two lines.
    static readonly Regex Drop=new(@"^(?:\d{1,3}\.? )?"+State+"(?:(?:GWB|GB|GYP BD|GYP|GYPSUM BOARD|DRYWALL) )?(?:BULKHEAD|B/H) (?:HEIGHT |HT )?(?:[=:@] ?|AT )"+V+@"(?: ?(?:AFF|FF|TO (?:THE )?(?:U/S|US|UNDERSIDE)(?: OF (?:THE )?(?:BULKHEAD|B/H))?))?(?<tail>.*)$",RegexOptions.NonBacktracking);
    // What may follow in the same sentence. Any other word can turn the wall into something else: WALL PROTECTION, WALL BASE.
    static readonly Regex Ends=new(@"^(?: ?[,;:(.-].*| (?:W/|C/W|WITH|TYP|SEE|REFER|TO REMAIN|AT|AND|AS|FOR|BETWEEN|IN|BEHIND|AROUND|BY)(?:[ ,.:;].*)?|)$",RegexOptions.NonBacktracking);
    static readonly Regex Gone=new(@"\b(?:REMOVED?|DEMOLISH(?:ED)?|DEMO|RETAINING)\b",RegexOptions.NonBacktracking);
    // On the next line these words go on with "WALL".
    static readonly Regex GoesOn=new(@"^(?:PROTECTION|PANEL|BASE|MOUNT|COVERING|CABINET|TILE|FINISH|GUARD|BOARD|SIGN|OVEN|HUNG|CLADDING|HYDRANT|LIGHT|LUMINAIRE|SCONCE|RAIL|BRACKET|OPENING|DEMO|(?:TO BE )?REMOVE)",RegexOptions.NonBacktracking);
    // On the line above these make the height a limit: "WALLS OVER" / "3'-0\" HIGH WALLS".
    static readonly Regex Limit=new(@"\b(?:OVER|THAN|EXCEED(?:S|ING)?|UNDER|MAX|MIN|MAXIMUM|MINIMUM|RETAINING)$",RegexOptions.NonBacktracking);

    public static decimal? Read(string text,out string? unit)
    {
        unit=null;
        var s=Vertical.Normal(text);
        if(s.Length>160 || Gone.IsMatch(s)) return null;
        var m=Before.Match(s);if(!m.Success) m=After.Match(s);if(!m.Success) m=Named.Match(s);
        if(!m.Success || !Ends.IsMatch(m.Groups["tail"].Value)) return null;
        return Value(m.Groups["v"].Value,out unit) is decimal feet && feet is >=Lowest and <Highest?feet:null;
    }
    // The underside of a bulkhead above the floor: high enough to walk under.
    public static decimal? Bulkhead(string text,out string? unit)
    {
        unit=null;
        var s=Vertical.Normal(text);
        if(s.Length>160 || Gone.IsMatch(s) || Drop.Match(s) is not {Success:true} m || !(Ends.IsMatch(m.Groups["tail"].Value) || m.Groups["tail"].Value==" UNLESS NOTED OTHERWISE")) return null;
        return Value(m.Groups["v"].Value,out unit) is decimal feet && feet is >=6 and <=20?feet:null;
    }
    static decimal? Value(string v,out string? unit)
    {
        unit=null;
        // Whole inches: 42" is 3'-6".
        if(v.EndsWith('"') && !v.Contains('\'') && int.Parse(v[..2],System.Globalization.CultureInfo.InvariantCulture) is var inches) v=$"{inches/12}'-{inches%12}{v[2..]}";
        else if(v.All(char.IsAsciiDigit)) {v+="MM";unit=Vertical.MillimetresInferred;}
        return Vertical.Value(v,out _);
    }

    static double Wide(TextPiece p)=>p.W>0?p.W:p.Text.Length*p.Size*.55;
    // The line lettered right under this one: the same lettering, starting or centred at the same place.
    static TextPiece? Next(TextPiece p,IReadOnlyList<TextPiece> pieces)=>pieces.Where(q=>q.At.Y-p.At.Y is var dy && dy>.8*p.Size && dy<=2*p.Size && q.Size>=.8*p.Size && q.Size<=1.25*p.Size
        && !(q.H>1.2*Math.Max(q.W,.1) && q.Text.Length>2) && (Math.Abs(p.At.X-Wide(p)/2-q.At.X+Wide(q)/2)<=p.Size || Math.Abs(p.At.X-q.At.X)<=p.Size)).OrderBy(q=>q.At.Y).FirstOrDefault();

    public static List<HeightNote> Read(int page,IReadOnlyList<TextPiece> pieces,string sheet)
    {
        var found=new List<HeightNote>();
        bool Has(TextPiece p,params string[] words)=>words.Any(w=>p.Text.Contains(w,StringComparison.OrdinalIgnoreCase));
        // The low walls of a site or landscape plan stand outside.
        if(!pieces.Any(p=>Has(p,"WALL","PARTITION","BULKHEAD","B/H")) || Readings.SitePage(pieces)) return found;
        foreach(var first in pieces)
        {
            if(first.Size<=0 || first.Text.Length>160 || !(first.Text.Any(char.IsAsciiDigit) || Has(first,"HALF","PONY","KNEE","STUB","LOW","PARTIAL","BULKHEAD","B/H"))) continue;
            var lines=new List<TextPiece>{first};var text=first.Text.Trim();
            bool turned=first.H>1.2*Math.Max(first.W,.1);
            while(true)
            {
                var below=turned?null:Next(lines[^1],pieces);
                if(Bulkhead(text,out var own) is decimal under)
                {
                    found.Add(new(page,"Bulkhead",under,text,sheet){At=first.At,Unit=own});
                    break;
                }
                if(Read(text,out var unit) is decimal feet)
                {
                    if(below!=null && GoesOn.IsMatch(Vertical.Normal(below.Text)) && Regex.IsMatch(Vertical.Normal(text),"(?:WALLS?|PARTITIONS?)$")) break;
                    if(!turned && pieces.Any(p=>Limit.IsMatch(Vertical.Normal(p.Text)) && ReferenceEquals(Next(p,pieces),first))) break;
                    found.Add(new(page,"Pony wall",feet,text,sheet){At=first.At,Unit=unit});
                    break;
                }
                // A height and its wall are never lettered over more than four short lines.
                if(below==null || lines.Count==4 || text.Length>45 || below.Text.Length>60) break;
                lines.Add(below);text+=" "+below.Text.Trim();
            }
        }
        return found;
    }
}
