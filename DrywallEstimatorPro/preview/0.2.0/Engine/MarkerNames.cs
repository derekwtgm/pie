using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// Names of level lines beyond the storeys, ceilings and top plates that Datums knows by heart: T/O, U/S and B/O
// of a part of the building, bearing lines, and floors, plates and ceilings with words of their own ("PROPOSED
// ADDITION PLATE", "3RD FLOOR LEVEL"). A name says only what a line is. Datums.Markers decides from the value
// and from the other markers in the column whether the number beside it is an elevation.
public static class MarkerNames
{
    // Led: it starts with T/O, U/S or B/O. Weak: a name other notes use as well, which needs more than one partner.
    // Elevation: the name itself ends with the word ("U/S CONCRETE ELEV.").
    public sealed record Name(string Surface,string Plain,bool Led,bool Weak,bool Elevation);
    // A line that is none of the surfaces the app uses. It is never read, but its place and value help to prove the others.
    public const string Support="";

    // Normal() takes the periods out of T.O., U.S. and B.O.; TO, US and BO are then words of other notes, so the three
    // are spelled with a stroke first (T.O.C. and T.O.S. are abbreviations of their own). T/ and B/ before a word are
    // the short forms on structural sheets (T/STEEL).
    static readonly Regex Dotted=new(@"(?<![A-Za-z0-9'])(?:(?<a>[Tt])\s?[./]\s?/?\s?(?<b>[Oo0])|(?<a>[Bb])\s?[./]\s?/?\s?(?<b>[Oo0])|(?<a>[Uu])\s?[./]\s?/?\s?(?<b>[Ss]))(?![A-Za-z0-9]|\.[A-Za-z](?![A-Za-z]))\.?\s*",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(Vertical.Runaway));
    static readonly Regex Short=new(@"(?<![A-Za-z0-9'])([TtBb])\.?/\.?\s?(?=[A-Za-z]{2}[A-Za-z.])",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(Vertical.Runaway));
    public static string Spelled(string raw)
    {
        if(raw.AsSpan().IndexOfAny('.','/')<0) return Vertical.Normal(raw);
        var s=Dotted.Replace(raw,m=>char.ToUpperInvariant(m.Groups["a"].Value[0])+(m.Groups["a"].Value is "U" or "u"?"/S ":"/O "));
        return Vertical.Normal(Short.Replace(s,m=>char.ToUpperInvariant(m.Groups[1].Value[0])+"/O "));
    }

    const string Words=@"[A-Z0-9][A-Z0-9 .,&#'/()+-]*";
    // "HERITAGE - U/S TRUSS", "1 - T.O. WALL": the building or the number before the dash is not part of the name.
    static readonly Regex Lead=new(@"^(?:[A-Z0-9][A-Z0-9 .#]{0,22}? ?- ?)?(?<end>T/O|TOP|U/S|UNDERSIDE|UNDER SIDE|B/O|BOTTOM)(?: OF)?(?: THE)? (?<part>"+Words+")$",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(Vertical.Runaway));
    // Titles, areas, limits and instructions name levels without marking them.
    static readonly Regex Refused=new(@"\b(?:PLANS?|AREAS?|RATIO|SETBACK|SCALE|DETAILS?|SECTIONS?|ELEVATIONS|SCHEDULE|NOTES?|LEGEND|MIN|MAX|MINIMUM|MAXIMUM|TYP|TYPICAL|SEE|REFER|MATCH|ALIGN|DEPTH|DRAINS?|LINE OF|EDGE OF|BANK|DITCH|DRIVEWAY|PAV(?:ERS?|ING)|CASING|VALVE|HYD(?:RANT)?|PIPE|DUCT|ABV|AVERAGE|MEAN|SEA|FLOOD|SF|SQ|USGPM)\b|\bGRADES?(?:$| [^B]| B[^E])|[?$=]",RegexOptions.NonBacktracking);
    // What follows the name proper: "(HIGH)", "(S.G.)", "- 02", "HT", "LINE", "FFL".
    static readonly Regex Tail=new(@"(?: \([A-Z0-9 .&/-]{1,18}\)| ?- ?(?:\d{1,2}|TH|TOC|[A-Z][A-Z ]{2,14})| (?:HIGH|LOW|HT|HEIGHT|LINE|FFL|FFE|FF|ELEVATION|ELEV|EL|LVL))$",RegexOptions.CultureInvariant);
    static readonly Regex Says=new(@" (?:ELEVATION|ELEV|EL)$",RegexOptions.NonBacktracking);
    static readonly Regex Ceiling=new(@"\b(?:CEILINGS?|CLG|GYPSUM|GWB|GYP|GB|DRYWALL|T-BAR|ACT)\b",RegexOptions.NonBacktracking);
    static readonly Regex Drop=new(@"\b(?:SOFFITS?|BULKHEADS?|B/H)\b",RegexOptions.NonBacktracking);
    static readonly Regex Plate=new(@"\bPLATES?$|\bTRUSS(?:ES)? (?:BEARING|BRG)$",RegexOptions.NonBacktracking);
    // Plates of steel, laminate or brass, and the plate under a stud wall.
    static readonly Regex OtherPlate=new(@"\b(?:CAP|BASE|BEARING|BOTTOM|SILL|SOLE|STEEL|KNIFE|KICK|NAME|FACE|COVER|ADDRESS|CHECKER|TREAD|SCUFF|END|ANCHOR|CHANNEL|MM|THK) PLATES?$",RegexOptions.NonBacktracking);
    static readonly Regex Wall=new(@"\b(?:WALLS?|PARTITIONS?)$",RegexOptions.NonBacktracking);
    static readonly Regex Stood=new(@"\b(?:FLOOR|FLR|FL|SLAB|SUB-?FLOOR|LEVEL|LVL|(?:FLOOR|FLR) SHEATHING)(?: (?:[A-Z]|[A-Z]?\d{1,2}[A-Z]?))?$|^(?:LEVEL|LVL) [A-Z]?\d{1,3}\b",RegexOptions.NonBacktracking);
    static readonly Regex Part=new(@"\b(?:DECK|DECKING|SD|STL|STEEL|JOISTS?|OWSJ|TRUSS(?:ES)?|BEAMS?|BMS?|GIRTS?|STRUCT|STRUCTURE|STRUCTURAL|SLAB|CONC|CONCRETE|BLOCK|CMU|CB|MASONRY|PRECAST|STUDS?|FRAMING|ROOF|RAFTERS?|HOLLOW ?CORE|LVL|HSS|BEARING|BRG|FLOOR)\b",RegexOptions.NonBacktracking);
    static readonly Regex Bearing=new(@"\b(?:JOISTS?|DECK|STEEL|BEAM|ROOF|TRUSS(?:ES)?) (?:BEARING|BRG)$|^(?:BEARING|BRG)$",RegexOptions.NonBacktracking);
    static readonly Regex Outer=new(@"\b(?:PEAK|RIDGE|HIGH POINT|LOW POINT|MID-?POINT|FOUNDATION|FOUND|FDN|FND|FTG|PILE|RETAINING|STONE|ROCK|GARDEN|SITE)\b",RegexOptions.NonBacktracking);
    static readonly Regex WallTop=new(@"\bWALLS? (?:HT|HEIGHT|LEVEL)$",RegexOptions.NonBacktracking);
    static readonly Regex Truss=new(@"\bROOF TRUSS(?:ES)?\b",RegexOptions.NonBacktracking);
    // A floor or level by its number alone, or a storey called a level as well: no room or finish is named like that.
    static readonly Regex Storey=new(@"^(?:LEVEL|LVL|FLOOR) [A-Z]?\d{1,3}[A-Z]?\b|\b(?:\d{1,2}(?:ST|ND|RD|TH)|FIRST|SECOND|THIRD|FOURTH|FIFTH|SIXTH|GROUND|MAIN|UPPER|LOWER|BASEMENT) (?:FLOOR|FLR|FL)(?: (?:LEVEL|LVL|SLAB|L?\d{1,2}))?$",RegexOptions.NonBacktracking);

    // The name of a line, or null when the text names none.
    public static Name? Read(string spelled)
    {
        var s=spelled.Trim().TrimEnd(':','=','@','-',' ');
        if(s.Length is <2 or >48 || !char.IsAsciiLetterOrDigit(s[0]) && s[0]!='(' || Refused.IsMatch(s)) return null;
        bool elevation=Says.IsMatch(s),tall=WallTop.IsMatch(s);
        string name=s;
        for(int i=0;i<3 && Tail.Match(name) is {Success:true} t && t.Index>1 && !t.Value.Contains("ROOF",StringComparison.Ordinal);i++) name=name[..t.Index].TrimEnd(' ','-',',','@');
        if(Lead.Match(name) is {Success:true} m)
        {
            var end=m.Groups["end"].Value;var part=m.Groups["part"].Value.Trim();
            bool top=end[0]=='T';
            Name Of(string surface)=>new(surface,surface=="Level"?part:end+" "+part,true,false,elevation);
            if(Drop.IsMatch(part)) return Of(top?Support:"Bulkhead");
            if(Ceiling.IsMatch(part)) return Of(top?Support:"Ceiling datum");
            if(Plate.IsMatch(part) && !OtherPlate.IsMatch(part)) return Of("Plate");
            if(top && (Stood.IsMatch(part) || part.EndsWith("ROOF",StringComparison.Ordinal))) return Of("Level");
            // The top of a window, a guard or a parapet, a roof's peak or a footing is no height of a room.
            if(Dimensions.OtherPurpose(part) || Outer.IsMatch(part)) return Of(Support);
            if(top && Wall.IsMatch(part)) return Of("Top");
            return Of(Part.IsMatch(part)?"Structure":Support);
        }
        if(tall) return new("Top",s,false,false,elevation);
        if(Ceiling.IsMatch(name) && Regex.IsMatch(name,"(?:CEILING|CLG)$")) return new("Ceiling datum",name,false,true,elevation);
        if(Plate.IsMatch(name)) return OtherPlate.IsMatch(name)?null:new("Plate",name,false,true,elevation);
        if(Outer.IsMatch(name)) return null;
        if(Bearing.IsMatch(name) || Truss.IsMatch(name)) return new("Structure",name,false,true,elevation);
        if(Stood.IsMatch(name)) return new("Level",name,false,!Storey.IsMatch(name),elevation);
        return null;
    }

    // A quick look before the patterns: most of the text on a sheet names no line at all.
    static readonly string[] Leads=["T/","T.O","T .","T. O","T.0","TOP ","U/S","U.S","U/","UNDER","B/","B.O","B.0","BOTTOM"];
    static readonly string[] Ends=["PLATE","BEARING","BRG","FLOOR","FLR"," FL","SLAB","LEVEL","LVL","CEILING","CLG","TRUSS","WALL H"];
    public static bool MayLead(string raw)=>raw.Length<=60 && Leads.Any(w=>raw.Contains(w,StringComparison.OrdinalIgnoreCase));
    public static bool MayName(string raw)=>raw.Length<=60 && (MayLead(raw) || Ends.Any(w=>raw.Contains(w,StringComparison.OrdinalIgnoreCase)));

    // The number of a marker as Datums knows it: "105,600" and "1 02 400" are 105 600 and 102 400, and a dash
    // between the words and the number ("U/S CEILING - 112'-11\"", "ELEV - 102 547") is no sign.
    static readonly Regex Dash=new(@"^(?:(?:FIN |FF )?EL(?:EV(?:ATION)?)? ?)?- [\d(]",RegexOptions.NonBacktracking|RegexOptions.CultureInvariant);
    static readonly Regex Comma=new(@"(?<![\d,.])(\d{1,3}),(\d{3})(?![\d,.])",RegexOptions.CultureInvariant);
    static readonly Regex Spread=new(@"^((?:EL(?:EV(?:ATION)?)? )?)(\d) (\d\d) (\d{3})$",RegexOptions.CultureInvariant);
    public static string Number(string normal)
    {
        var s=normal.Trim().TrimStart(':','=','@',' ');
        if(Dash.IsMatch(s)) s=s.Remove(s.IndexOf('-'),2);
        if(s.Contains(',')) s=Comma.Replace(s,"$1 $2");
        return Spread.Replace(s,"$1$2$3$4");
    }
    // A name and its value on one line, in either order: the first place where the line splits into both.
    public static (Name Name,string Value)? Split(string spelled,Regex value)
    {
        for(int i=spelled.IndexOf(' ');i>0;i=spelled.IndexOf(' ',i+1))
        {
            string right=Number(spelled[(i+1)..]),left=Number(spelled[..i].TrimEnd(':','=','@','-',' '));
            if(value.IsMatch(right) && Read(spelled[..i]) is {} a) return (a,right);
            if(value.IsMatch(left) && Read(spelled[(i+1)..].TrimStart(':','=','@','-',' ')) is {} b) return (b,left);
        }
        return null;
    }
}

public static partial class Datums
{
    // A name and the lines it is lettered on. The last line, next to which the value usually stands, gives the position.
    sealed record Named(MarkerNames.Name Name,int[] Lines,TextPiece At);
    static readonly Regex Slab=new("^T(?:/O|OP) (?:CONC|CONCRETE)$",RegexOptions.NonBacktracking);
    static readonly Regex WallEnd=new("^T(?:/O|OP) ",RegexOptions.NonBacktracking);
    static bool Upright(TextPiece p)=>p.Size>0 && !(p.H>1.2*Math.Max(p.W,.1) && p.Text.Length>2);

    // Markers with a name MarkerNames reads. They are proved like the storeys: by an elevation word or a number no
    // room height reaches, by a level in the same column that supports them, or by two other markers of the column
    // that stand on one drawing scale with them. known are the storeys' markers; gone are the pieces already used.
    static List<HeightNote> Others(int page,IReadOnlyList<TextPiece> pieces,string sheet,List<Mark> known,HashSet<int> gone)
    {
        var found=new List<HeightNote>();
        var free=Enumerable.Range(0,pieces.Count).Where(i=>!gone.Contains(i) && pieces[i].Text.Length is >0 and <=90).ToList();
        if(!free.Any(i=>MarkerNames.MayName(pieces[i].Text))) return found;
        var marks=new List<Mark>();var names=new List<Named>();
        var numbers=new Dictionary<int,string>();
        foreach(int i in free)
        {
            var t=pieces[i].Text.Trim();
            if(t.Length>40 || !t.Any(char.IsAsciiDigit)) continue;
            var number=MarkerNames.Number(Vertical.Normal(t));Vertical.TwoUnits(number,out var one);
            if(MarkerValue.IsMatch(one)) numbers[i]=number;
        }
        foreach(int i in free.Where(i=>!numbers.ContainsKey(i) && MarkerNames.MayName(pieces[i].Text) && Upright(pieces[i])))
        {
            var t=MarkerNames.Spelled(pieces[i].Text);
            bool agreed=Vertical.TwoUnits(t,out var one);
            if(MarkerNames.Read(one) is {} name && !agreed) names.Add(new(name,[i],pieces[i]));
            else if(one.Any(char.IsAsciiDigit) && MarkerNames.Split(one,MarkerValue) is var (n,value))
            {
                if(Make(pieces[i],pieces[i],n.Plain,value,"inline",pieces[i].Text.Trim(),agreed,n) is Mark mark) marks.Add(mark);
                continue;
            }
            // A name that starts with T/O or U/S and runs over two or three lines ("T/O MAIN LEVEL", "READING ROOM", "CONCRETE FLOOR").
            if(!MarkerNames.MayLead(pieces[i].Text)) continue;
            var lines=new List<int>{i};var text=one;
            while(lines.Count<3)
            {
                var last=pieces[lines[^1]];
                int next=free.Where(j=>!lines.Contains(j) && !numbers.ContainsKey(j) && Upright(pieces[j]) && pieces[j].At.Y-last.At.Y is var dy && dy>.8*last.Size && dy<=2.2*last.Size
                    && Math.Abs(Lettering(pieces[j])-Lettering(last))<=.35*Lettering(last) && Aligned(pieces[j],last) && !MarkerNames.MayLead(pieces[j].Text))
                    .OrderBy(j=>pieces[j].At.Y).DefaultIfEmpty(-1).First();
                if(next<0) break;
                lines.Add(next);text+=" "+Vertical.Normal(pieces[next].Text);
                if(MarkerNames.Read(text) is {Led:true} whole)
                    names.Add(new(whole,lines.ToArray(),pieces[next] with {Text=string.Join(" ",lines.Select(k=>pieces[k].Text.Trim())),W=lines.Max(k=>Wide(pieces[k]))}));
            }
        }
        // As with the storeys, the way that fits most names on the sheet is tried first, and each value goes to one name.
        var words=Vertical.HeightWords(pieces);
        var pairs=(from n in names from v in numbers.Keys
            let how=Placed(n.At,pieces[v])
            where how!=null && !Vertical.Contested(n.At,pieces[v],words,pieces)
            select (Named:n,V:v,How:how,D:n.At.At.Distance(pieces[v].At))).ToList();
        var ways=known.Select(m=>(m.How,I:-1-IndexOf(pieces,m.Label))).Concat(pairs.Select(p=>(p.How,I:p.Named.Lines[^1]))).GroupBy(x=>x.How).ToDictionary(g=>g.Key,g=>g.Select(x=>x.I).Distinct().Count());
        var used=new HashSet<int>(gone);used.UnionWith(known.Select(m=>IndexOf(pieces,m.Value)));
        var parts=new Dictionary<Mark,int[]>(ReferenceEqualityComparer.Instance);
        foreach(var (n,v,how,_) in pairs.OrderByDescending(p=>ways[p.How]).ThenBy(p=>Array.IndexOf(Ways,p.How)).ThenBy(p=>p.D).ThenByDescending(p=>p.Named.Lines.Length).ThenBy(p=>p.V))
        {
            if(used.Contains(v) || n.Lines.Any(used.Contains)) continue;
            // LEVEL 12 10,612 is a floor area: a comma belongs to an elevation only after T/O or U/S.
            if(!n.Name.Led && pieces[v].Text.Contains(',')) continue;
            if(Make(n.At,pieces[v],n.Name.Plain,numbers[v],how,n.At.Text.Trim().TrimEnd(':','=')+" "+pieces[v].Text.Trim(),false,n.Name) is not Mark mark) continue;
            used.Add(v);used.UnionWith(n.Lines);marks.Add(mark);parts[mark]=[..n.Lines,v];
        }
        // Names stacked line under line with their values beside them are the rows of a table.
        marks.RemoveAll(m=>m.How is "left" or "right" or "inline" && !m.Proved && marks.Concat(known).Any(o=>o.How==m.How && o.Name!=m.Name && Aligned(o.Label,m.Label) && Math.Abs(o.Label.At.Y-m.Label.At.Y) is >0 and var dy && dy<2.2*m.Label.Size));
        // The top of a slab at zero is the floor everything is measured from.
        marks=marks.Select(m=>
        {
            if(!m.Zero || m.Surface!="Structure" || !Slab.IsMatch(m.Name)) return m;
            var floor=m with {Surface="Level"};
            if(parts.TryGetValue(m,out var own)) parts[floor]=own;
            return floor;
        }).ToList();
        var all=known.Concat(marks).ToList();
        foreach(var m in all)
        {
            // The storeys that found a partner among themselves are read already.
            int label=IndexOf(pieces,m.Label),value=IndexOf(pieces,m.Value);
            if(label>=0 && gone.Contains(label) || gone.Contains(value)) continue;
            var on=OnScale(m,all);
            var peer=all.FirstOrDefault(o=>!m.Weak && !o.Weak && Supports(m,o))??on;
            if(!m.Proved && (peer==null || OffScale(m,known))) continue;
            if(m.Surface==MarkerNames.Support) continue;
            // The top of a wall alone, with no level in its column, is a retaining or foundation wall on a site or foundation plan.
            if(m.Surface=="Top" && WallEnd.IsMatch(m.Name) && !all.Any(o=>o.Surface=="Level" && Column(m,o))) continue;
            string? unit=m.Zero?peer?.Zero==false?peer.Unit:null:m.Unit;
            // Alone in its column there is nothing to measure it against: labelled as the same words in one text are.
            if(unit==null && peer==null && !all.Any(o=>!ReferenceEquals(o,m) && Aligned(o.Label,m.Label))) unit=Vertical.Elevation;
            found.Add(new(page,m.Surface,m.Feet,m.Text,sheet){At=m.Label.At,Level=m.Surface=="Level"?m.Name:null,Unit=unit,Datum=true,Marker=m.Label});
            if(parts.TryGetValue(m,out var own)) gone.UnionWith(own); else {gone.Add(label);gone.Add(value);}
        }
        return found;
    }
    static bool Column(Mark a,Mark b)=>!ReferenceEquals(a,b) && a.How==b.How && a.Name!=b.Name && a.Feet!=b.Feet && (a.Zero || b.Zero || a.Unit==b.Unit) && (Aligned(a.Label,b.Label) || Aligned(a.Value,b.Value));
    static double? Scale(Mark a,Mark b)=>Math.Abs(a.Label.At.Y-b.Label.At.Y)>=3*a.Label.Size && (b.Label.At.Y-a.Label.At.Y)/(double)(a.Feet-b.Feet) is >=.5 and <=60 and var per?per:null;
    // Two other markers of the column whose places and values are in the same proportion: three on one drawing scale.
    static Mark? OnScale(Mark m,List<Mark> all)
    {
        var column=all.Where(o=>Column(m,o)).ToList();
        for(int i=0;i<column.Count;i++) for(int j=i+1;j<column.Count;j++)
        {
            var (a,b)=(column[i],column[j]);
            if(!Column(a,b) || m.Weak && a.Weak && b.Weak && new[]{m,a,b}.All(x=>x.Surface!="Level")) continue;
            var t=new[]{m,a,b}.OrderBy(x=>x.Label.At.Y).ToArray();
            if(Scale(t[0],t[1])==null || Scale(t[1],t[2])==null || Scale(t[0],t[2]) is not double per) continue;
            if(Math.Abs(t[0].Label.At.Y+(double)(t[0].Feet-t[1].Feet)*per-t[1].Label.At.Y)<=t[1].Label.Size) return a.Weak?b:a;
        }
        return null;
    }
    // Two levels of the column give the scale, and at that scale the value belongs somewhere else: a plate or a ceiling
    // lettered with its height above its own floor ("TOP PLATE 8'-1\"" over UPPER FLOOR 10'-0\"").
    static bool OffScale(Mark m,List<Mark> levels)
    {
        var column=levels.Where(o=>o.Surface=="Level" && Column(m,o)).OrderBy(o=>Math.Abs(o.Label.At.Y-m.Label.At.Y)).ToList();
        for(int i=0;i<column.Count;i++) for(int j=i+1;j<column.Count;j++)
            if(Column(column[i],column[j]) && Scale(column[i],column[j]) is double per)
                return Math.Abs(column[i].Label.At.Y+(double)(column[i].Feet-m.Feet)*per-m.Label.At.Y) is var off && off>4*m.Label.Size && off>.25*Math.Abs(column[i].Label.At.Y-m.Label.At.Y);
        return false;
    }

    // Markers lettered with decimals and no unit (EL 231.53) keep it open until the whole set is read, but the dimension
    // between two of them says how far apart they are: with a unit of its own (9'-6" between 106.51 and 97.01), or in
    // the same decimals (2.464 between 19.32 and 16.86), which leaves the unit open. Counted in thousandths.
    const string Open="open";
    const long OpenRounding=13;
    static (string System,long Units)? Printed(HeightNote n)=>Measure(n)??(n.Datum && n.HasValue && n.Unit==Vertical.MetresOrFeet?(Open,(long)Math.Round(n.Feet*304.8m)):null);
    static long OpenGap(long apart,string system,long units)=>Math.Abs(apart-(system=="imperial"?(long)Math.Round(units/.192m):units));
    static readonly Regex OpenDim=new(@"^\d{1,2}\.\d{2,3}$",RegexOptions.NonBacktracking),UnitSaid=new("M\\b|'|\"",RegexOptions.NonBacktracking);
    // Dimensions lettered in other ways than feet and inches or whole millimetres, and how far their last decimal may be off.
    static (string System,long Units,long Rounded)? Lettered(string text)
    {
        if(text.Length is <3 or >32 || !char.IsAsciiDigit(text[0])) return null;
        if(OpenDim.IsMatch(text)) return (Open,(long)Math.Round(decimal.Parse(text,CultureInfo.InvariantCulture)*1000),0);
        if(Dimensions.Length(text) is not decimal feet) return null;
        return text.Contains('\'') || text.Contains("FT",StringComparison.Ordinal)?("imperial",(long)Math.Round(feet*192m),0):("metric",(long)Math.Round(feet*304.8m),text.Contains('.')?6:0);
    }

    // The words before a value that end in "@" or "=" say what the value is.
    static bool Introduced(TextPiece value,IReadOnlyList<TextPiece> pieces)=>
        pieces.Any(p=>!ReferenceEquals(p,value) && p.Size>0 && p.Text.AsSpan().TrimEnd() is {Length:>2} t && t[^1] is '@' or '=' && Placed(p,value) is "under" or "right");

    // A plate, ceiling, soffit or underside marked above a floor in the same column: the difference of the two
    // printed elevations is its height above that floor. The floor is the nearest one below it, and nothing marked between
    // the two may contradict that order: two drawings can stand one above the other in the same column.
    public const string Subtracted="the difference of two elevations";
    static readonly Regex Underside=new(@"\b(?:U/S|UNDERSIDE|UNDER SIDE|B/O|BOTTOM|BEARING|BRG|T/O (?:STEEL|JOISTS?|TRUSS(?:ES)?))\b",RegexOptions.NonBacktracking);
    static readonly Regex Local=new(@"\b(?:BEAMS?|BMS?|LINTELS?|GIRTS?|HEADERS?|GRADE|CAP)\b",RegexOptions.NonBacktracking);
    public static bool IsUnderside(string spelled)=>Underside.IsMatch(spelled) && !Local.IsMatch(spelled);
    static bool Overhead(HeightNote n)=>n.Surface is "Plate" or "Ceiling datum" or "Bulkhead" || n.Surface=="Structure" && IsUnderside(MarkerNames.Spelled(n.Line));
    static readonly Regex Word=new(@"\b(?:[A-Z]{3,}|\d{1,2}(?:ST|ND|RD|TH)|[A-Z]+\d+)\b",RegexOptions.NonBacktracking);
    static readonly Regex Common=new("^(?:TOP|THE|PLATES?|CEILINGS?|CLG|WALLS?|TRUSS(?:ES)?|BEARING|ROOF|DECK|FLOORS?|FLR|LEVEL|LVL|SLAB|NEW|EXISTING|EXIST|EXG|PROPOSED|PROP|FUTURE|CONC|CONCRETE|STEEL|JOISTS?|FIN|FINISHED|FINISH|SHEATHING|STRUCTURE|STRUCT|ELEV|ELEVATION|UNDERSIDE|HIGH|LOW|HIGHER)$",RegexOptions.NonBacktracking);
    static readonly Regex StoreyWord=new(@"^(?:GROUND|MAIN|UPPER|LOWER|BASEMENT|BSMT|GARAGE|MEZZANINE|MEZZ|PENTHOUSE|ENTRY|FIRST|SECOND|THIRD|FOURTH|FIFTH|SIXTH|\d{1,2}(?:ST|ND|RD|TH))$",RegexOptions.NonBacktracking);
    // Lower floors beside the main one, which leave no doubt.
    static readonly Regex Side=new(@"\b(?:GARAGE|ENTRY|ENTRANCE|LANDING|PORCH|PATIO|STOOP|VESTIBULE|SUNKEN|DEPRESSED|RAMP|DOCK)\b",RegexOptions.NonBacktracking);
    static HashSet<string> Words(HeightNote n)=>Word.Matches(MarkerNames.Spelled(n.Line)).Select(x=>x.Value).Where(x=>!Common.IsMatch(x)).ToHashSet();
    // The floor a marker is measured from: the nearest below, and of two floors of a split level the one its name shares a
    // word with (PLAYROOM PLATE, PLAYROOM FLOOR). None when nothing says which of the two, or when the names are of
    // different storeys (SECOND FLOOR WALLS TOP PLATE in a column that only marks the ENTRY FLOOR).
    static HeightNote? Under(HeightNote m,List<HeightNote> floors)
    {
        if(floors.Count==0) return null;
        var name=Words(m);
        decimal nearest=floors.Max(f=>f.Feet);
        var near=floors.Where(f=>nearest-f.Feet<4).ToList();
        var best=near.OrderByDescending(f=>Words(f).Count(name.Contains)).ThenByDescending(f=>f.Feet).First();
        var own=Words(best);
        if(own.Overlaps(name)) return best;
        if(name.Any(StoreyWord.IsMatch) && own.Any(StoreyWord.IsMatch)) return null;
        return near.Any(f=>best.Feet-f.Feet>.5m && !Side.IsMatch(Vertical.Normal(f.Line)))?null:best;
    }
    // A storey named in the column whose own value was not read (its name stands too far from it): a plate above it is
    // not measured from the floor under it.
    static void Unread(List<HeightNote> found,IReadOnlyList<TextPiece> pieces)
    {
        if(!found.Any(Overhead)) return;
        var names=pieces.Where(p=>MarkerNames.MayName(p.Text) && Upright(p) && !found.Any(f=>f.Marker is {} own && own.At.Distance(p.At)<.5)
            && MarkerNames.Read(MarkerNames.Spelled(p.Text)) is {Surface:"Level",Weak:false}).ToList();
        for(int i=0;i<found.Count && names.Count>0;i++)
        {
            var m=found[i];
            if(!Overhead(m) || m.Marker is not {} own) continue;
            var below=names.Where(p=>p.At.Y>own.At.Y+3*own.Size && Aligned(p,own)).ToList();
            if(below.Count>0) found[i]=m with {UnreadStorey=below.Min(p=>p.At.Y)};
        }
    }
    public static List<HeightNote> AboveFloors(IReadOnlyList<HeightNote> notes)
    {
        var result=new List<HeightNote>();
        foreach(var page in notes.Where(n=>n.Datum && n.Marker!=null && n.At!=null && n.Unit is not (Vertical.MetresOrFeet or Vertical.ElevationUnconfirmed)).GroupBy(n=>n.Page))
        {
            var marks=page.ToList();
            var printed=notes.Where(n=>n.Page==page.Key && !n.Datum && n.HasValue && n.Rise==null).ToList();
            foreach(var m in marks.Where(Overhead))
            {
                var column=marks.Where(o=>!ReferenceEquals(o,m) && Aligned(o.Marker!,m.Marker!) && o.At!.Value.Y>m.At!.Value.Y && (o.Unit==m.Unit || o.Feet==0 || m.Feet==0)).OrderBy(o=>o.At!.Value.Y).ToList();
                // Down to the first marker that is out of order: there the next drawing starts.
                int end=column.FindIndex(o=>o.Feet>=m.Feet);if(end>=0) column.RemoveRange(end,column.Count-end);
                end=Enumerable.Range(1,Math.Max(0,column.Count-1)).FirstOrDefault(i=>column[i].Feet>column[i-1].Feet);if(end>0) column.RemoveRange(end,column.Count-end);
                if(Under(m,column.Where(StoodOn).ToList()) is not {} floor) continue;
                // Not the first line of the floor's own name, which can be lettered on three lines.
                if(m.UnreadStorey is double y && y<floor.At!.Value.Y-5*floor.Marker!.Size) continue;
                decimal feet=m.Feet-floor.Feet;
                // A whole storey marked between the two, also in another column (a mezzanine): it is no height of one room.
                if(marks.Any(o=>StoodOn(o) && o.Unit==m.Unit && o.Feet-floor.Feet>=6.5m && m.Feet-o.Feet>=6.5m)) continue;
                if(feet is <6.5m or >40 || Above(m) is not {} surface) continue;
                // A dimension that says the same, to the quarter inch that elevations are rounded by, is the better source.
                bool Same(HeightNote n)=>n.Surface==surface && Math.Abs(n.Feet-feet)<.022m;
                if(printed.Any(Same) || result.Any(r=>r.Page==m.Page && r.Level==floor.Level && Same(r))) continue;
                // One that needs an unconfirmed text recognition suggestion is itself only a suggestion.
                string how=floor.Method==OcrText.Suggested?OcrText.Suggested:m.Method??floor.Method??Subtracted;
                result.Add(CeilingNotes.Of(new HeightNote(m.Page,surface,feet,m.Line+" minus "+floor.Line,m.Sheet){At=m.At,Level=floor.Level,Unit=m.Unit??floor.Unit,Method=how,From=(m,floor)},m.Line));
            }
        }
        return result;
    }
}
