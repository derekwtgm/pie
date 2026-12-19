using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// A height statement read from a drawing. Feet is zero for notes without a
// value (vault, open to below, slope). At is the note position in page units.
public record HeightNote(int Page,string Surface,decimal Feet,string Line,string Sheet)
{
    public Pt? At { get; init; }
    public decimal? Rise { get; init; }
    public string? Room { get; init; }
    public string? Level { get; init; }
    public bool General { get; init; }
    public string? Unit { get; init; }
    public bool HasValue => Feet!=0 || Surface is "Floor" or "Level" or "Floor AFF";
    public override string ToString()=>$"p{Page} {Sheet} • {Surface}"+
        (Rise is decimal r?$" {r:0.##}/12":HasValue?$" {Feet:0.###} ft":"")+
        (Unit==null?"":" ("+Unit+")")+(Room==null?"":" • "+Room)+(General?" • typical":"")+$" • {Line}";
}
// One positioned line of drawing text. Size is the character height in page units.
public record TextPiece(string Text,Pt At,double Size);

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

    // Labels after Normal() removes abbreviation periods. Longest first within each group.
    static readonly (string Pattern,string Surface)[] Labels=[
        ("U/S OF FIN CEILING|UNDERSIDE OF FIN(?:ISHED)? CEILING","Ceiling datum"),
        ("WALL HEIGHT|WALL HT|PARTITION HEIGHT|PARTITION HT","Wall"),
        ("PONY WALL|KNEE WALL|HALF WALL","Pony wall"),
        ("FOUNDATION WALL|FDN WALL","Foundation wall"),
        ("T/O WALL|TO WALL|TOP OF WALL","Top"),
        ("T/O PLATES?|TO PLATES?|TOP OF (?:WALL )?PLATES?|TOP PLATE|PLATE HEIGHT|PLATE HT|PLATE LINE|PLATE","Plate"),
        ("ACT (?:CLG|CEILING)|ACT|SUSP(?:ENDED)? (?:ACOUSTIC(?:AL)? )?(?:CLG|CEILING)|ACOUSTIC(?:AL)? (?:TILE )?(?:CLG|CEILING)|T-BAR(?: CLG| CEILING)?","Acoustic"),
        ("BULKHEAD|B/H|DROPPED (?:CLG|CEILING)|DROP (?:CLG|CEILING)|SOFFIT","Bulkhead"),
        ("FLOOR[- ]TO[- ]CEILING(?: HEIGHT| HT)?|FLR[- ]TO[- ]CLG(?: HT)?|CEILING HEIGHT|CEILING HT|CLG HEIGHT|CLG HT|CLEAR HEIGHT|CLEAR HT|CLR HT|CLEAR|CH|FIN(?:ISHED)? (?:CLG|CEILING)|CLG|CEILING","Ceiling"),
        ("U/S STRUCTURE|U/S STRUCT|U/S (?:OF )?(?:ROOF )?(?:JOISTS?|FRAMING|DECK|STRUCTURE|TRUSSES|BEAMS?|SLAB)|U/S (?:OF )?ROOF|UNDERSIDE OF (?:THE )?(?:ROOF )?(?:JOISTS?|FRAMING|DECK|STRUCTURE|TRUSSES|ROOF FRAMING|BEAMS?|SLAB)|BO (?:JOISTS?|STRUCTURE|DECK)|BOTTOM OF (?:JOISTS?|STRUCTURE|DECK)","Structure"),
        ("FINISHED FLOOR|FIN FLOOR|FIN FLR|FFE|FFL|FF|FL|TO SUB-?FLOOR|TOP OF SUB-?FLOOR|SUB-?FLOOR|TO SLAB|TOP OF SLAB","Floor"),
        (@"LEVEL [A-Z]?\d{1,3}[A-Z]?|(?:GROUND|MAIN|FIRST|SECOND|THIRD|FOURTH|UPPER|LOWER|BASEMENT) (?:FLOOR|LEVEL)|RL|EL","Level"),
        ("GWB","Board note")];
    static readonly Regex Label=new("^(?:"+string.Join("|",Labels.Select(x=>"(?:"+x.Pattern+")"))+")$",RegexOptions.NonBacktracking);
    static readonly string Number=@"(?:[+-]?\d{1,3}'(?:\s*-?\s*(?:\d{1,2}(?:\s+\d{1,2}/\d{1,2})?|\d{1,2}/\d{1,2})\s*""?)?|[+-]?\d+(?:\.\d+)?\s*(?:MM|M|FT)|[+-]?\d{1,4}\.\d{2,3})";
    static readonly string Labelled="(?<label>"+string.Join("|",Labels.Select(x=>x.Pattern))+")";
    // Splits a pattern at its top-level alternatives.
    static IEnumerable<string> Alternatives(string pattern)
    {
        int depth=0,start=0;
        for(int i=0;i<pattern.Length;i++)
        {
            if(pattern[i]=='(') depth++;
            else if(pattern[i]==')') depth--;
            else if(pattern[i]=='|' && depth==0){yield return pattern[start..i];start=i+1;}
        }
        yield return pattern[start..];
    }
    // Value-first notes never use the bare TO WALL / TO PLATE / TO SLAB forms: "1'-6\" TO WALL" is a clearance.
    static readonly string ValueLabelled="(?<label>"+string.Join("|",Labels.SelectMany(x=>Alternatives(x.Pattern)).Where(x=>!x.StartsWith("TO ")))+")";
    const string Tail=@"(?:\s+(?<tail>TYP(?:ICAL)?|UNO|U N O|UNLESS NOTED OTHERWISE|NOM|ABOVE FINISHED FLOOR|ABOVE FIN FLOOR))?";
    const string Qualifier=@"(?:\s*\(?(?<qual>SUB-?FLOOR|FLOOR|FIN(?:ISHED)? FLOOR|SLAB|[A-Z -]{1,20})\))?(?:\s+(?:SUB-?FLOOR|FIN(?:ISHED)? FLOOR|SLAB))?";
    static readonly Regex LabelFirst=new(@"^(?:(?:(?<room>[A-Z][A-Z0-9 &/#-]{1,30}?)\s+)?(?<size>"+Size+@")\s+)?"+Labelled+Qualifier+@"\s*(?:[@:=]\s*)?(?:(?<el>EL(?:EV)?)\s*[:=]?\s*)?(?<value>"+Number+@")\s*(?<aff>AFF)?"+Tail+"$",RegexOptions.NonBacktracking);
    const string Size=@"\d{1,3}'(?:\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?\s*"")?\s*X\s*\d{1,3}'(?:\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?\s*"")?";
    static readonly Regex ValueFirst=new(@"^(?:(?<room>[A-Z][A-Z0-9 &/#-]{1,30}?)\s+)?(?:(?<size>"+Size+@")\s+)?(?<value>"+Number+@")\s*(?<aff>AFF\s*)?"+ValueLabelled+Tail+"$",RegexOptions.NonBacktracking);
    static readonly Regex Pitch=new(@"(?<![\d/])(?<rise>\d{1,2}(?:\.\d{1,2})?|\d{1,2}\s+\d/\d)\s*(?::|/|IN)\s*12(?![\d/])",RegexOptions.None,TimeSpan.FromMilliseconds(250));
    static readonly Regex Degrees=new(@"(?<!\d)(?<deg>\d{1,2}(?:\.\d)?)\s*(?:°|DEG(?:REES?)?\b)",RegexOptions.None,TimeSpan.FromMilliseconds(250));
    static readonly Regex CeilingWords=new(@"\b(?:CLG|CEILING|VAULT|VAULTED|CATHEDRAL|SCISSOR)\b",RegexOptions.NonBacktracking);
    static readonly string[] Types=["REFLECTED CEILING PLAN","FOUNDATION PLAN","BASEMENT PLAN","ROOF PLAN","INTERIOR ELEVATION","BUILDING ELEVATION","BUILDING SECTION","WALL SECTION","ROOM FINISH SCHEDULE","GENERAL NOTES","DRAWING INDEX","FLOOR PLAN","DETAIL","REVISION"];

    static readonly (string From,string To)[] Fractions=[("¼"," 1/4"),("½"," 1/2"),("¾"," 3/4"),("⅛"," 1/8"),("⅜"," 3/8"),("⅝"," 5/8"),("⅞"," 7/8"),("⅓"," 1/3"),("⅔"," 2/3")];
    // Upper case, uniform quote marks, no abbreviation periods (C.L.G. -> CLG, EL. -> EL), single spaces.
    public static string Normal(string s)
    {
        var u=s.ToUpperInvariant().Replace('′','\'').Replace('″','"').Replace('’','\'').Replace('‘','\'').Replace('”','"').Replace('“','"').Replace("''","\"").Replace('–','-').Replace('—','-');
        foreach(var (f,t) in Fractions) u=u.Replace(f,t);
        u=Regex.Replace(u,@"(?<=[A-Z])\.","");
        u=Regex.Replace(u,@"\s+"," ").Trim();
        return Regex.Replace(u,@"(\d)\s+(\d{1,2}/\d{1,2})","$1 $2");
    }
    public static string SheetType(string text)
    {
        var upper=text.ToUpperInvariant();
        return Types.FirstOrDefault(upper.Contains)??"Unclassified";
    }
    static decimal? Value(string raw,out string? unit)
    {
        unit=null;
        var s=raw.Replace(" ","").Replace("+","");
        bool negative=s.StartsWith('-');
        s=s.TrimStart('-');
        try
        {
            decimal v;
            if(Regex.IsMatch(s,@"^\d{1,4}\.\d{2,3}$")) {v=decimal.Parse(s,CultureInfo.InvariantCulture)/.3048m;unit="m assumed";}
            else if(s.EndsWith("MM")||s.EndsWith("FT")||(s.EndsWith('M') && !s.EndsWith("MM"))) v=Dimension(s);
            else
            {
                var f=raw.Replace("+","").TrimStart('-').Trim();
                if(Regex.IsMatch(f,@"'\s*-?\s*\d") && !f.EndsWith('"')) f+="\"";
                v=Feet.Parse(f);
            }
            return negative?-v:v;
        }
        catch(Exception e) when(e is ArgumentException or OverflowException or FormatException){return null;}
    }
    static string SurfaceOf(string label)
    {
        foreach(var (pattern,surface) in Labels)
            if(Regex.IsMatch(label,"^(?:"+pattern+")$")) return surface;
        return "Other";
    }

    public static IEnumerable<HeightNote> Read(int page,string text)=>Read(page,text.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries).Select(x=>new TextPiece(x,default,0)),SheetType(text),false);

    // Lines keep their positions. Label and value printed as separate pieces
    // (a level marker over its elevation) are joined first.
    public static IEnumerable<HeightNote> Read(int page,IEnumerable<TextPiece> lines,string sheet,bool positioned=true)
    {
        var list=lines.Where(x=>x.Text.Length<=300).ToList();
        if(positioned) list=Pair(list);
        else
        {
            // Join only a standalone marker and an immediately following dimension.
            for(int i=0;i+1<list.Count;i++)
            {
                var a=Normal(list[i].Text);
                if(a is "U/S OF FIN CEILING" or "CEILING HEIGHT" or "WALL HEIGHT" or "CLG HT" or "T/O WALL" or "FINISHED FLOOR" && Regex.IsMatch(list[i+1].Text.TrimStart(),@"^[+\-0-9]"))
                {list[i]=list[i] with {Text=list[i].Text.TrimEnd()+" "+list[i+1].Text.Trim()};list.RemoveAt(i+1);}
            }
        }
        foreach(var piece in list)
        {
            string line=Normal(piece.Text);
            if(line.Length==0) continue;
            Pt? at=positioned?piece.At:null;
            var note=Parse(page,line,sheet,piece.Text.Trim());
            if(note!=null) {yield return note with {At=at};continue;}
            // Several notes printed on one line ("BULKHEAD @6'9" BULKHEAD @6'10"") are read one by one.
            var parts=Several.Split(line);
            if(parts.Length<2) continue;
            foreach(var part in parts)
                if(Parse(page,part.Trim(),sheet,part.Trim()) is HeightNote one) yield return one with {At=at};
        }
    }

    static HeightNote? Parse(int page,string line,string sheet,string raw)
    {
        var m=LabelFirst.Match(line);
        if(!m.Success) m=ValueFirst.Match(line);
        if(m.Success)
        {
            var label=m.Groups["label"].Value;
            var kind=SurfaceOf(label);
            if(kind=="Ceiling" && m.Groups["qual"].Success && Regex.IsMatch(m.Groups["qual"].Value,@"\b(?:ACT|ACOUSTIC(?:AL)?|SUSP(?:ENDED)?|T-BAR|GRID|LAY-IN)\b")) kind="Acoustic";
            var v=Value(m.Groups["value"].Value,out var unit);
            if(v is not decimal height) return null;
            // An EL value is an elevation from the project datum, not a height above this floor.
            bool elevation=m.Groups["el"].Success && kind is not ("Level" or "Floor");
            if(elevation) unit="elevation";
            if(unit!=null && !elevation && kind is not ("Level" or "Floor" or "Structure" or "Top" or "Plate")) return null;
            if(!elevation && kind is "Wall" or "Ceiling" or "Bulkhead" or "Acoustic" or "Ceiling datum" or "Board note" or "Top" && height is <=0 or >200) return null;
            if(Math.Abs(height)>10000) return null;
            if(label is "CLEAR" or "CH" && height<6.5m) return null;
            if(kind is "Pony wall" or "Foundation wall" && height is <=0 or >20) return null;
            if(kind=="Level" && unit==null && !m.Groups["value"].Value.Contains('\'') && !Regex.IsMatch(m.Groups["value"].Value,"MM|M|FT")) return null;
            if(m.Groups["aff"].Success || m.Groups["tail"].Value.StartsWith("ABOVE"))
            {
                if(kind is "Top" or "Structure" or "Floor") kind+=" AFF";
            }
            var room=m.Groups["room"].Success?m.Groups["room"].Value.Trim():null;
            if(room!=null && Regex.IsMatch(room,@"\d'|\d\s*X\s*\d")) return null;
            // Code minimums and maximums are limits, not heights.
            if(room is "MIN" or "MINIMUM" or "MAX" or "MAXIMUM" || room!=null && Regex.IsMatch(room,@"^(?:MIN|MINIMUM|MAX|MAXIMUM)\b")) return null;
            if(room is "EXISTING" or "EXIST" or "EX" or "NEW" or "APPROX" or "APPROXIMATELY") room=null;
            string? level=kind=="Level"?label:null;
            bool general=m.Groups["tail"].Value is "TYP" or "TYPICAL" or "UNO" or "U N O" or "UNLESS NOTED OTHERWISE";
            return new(page,kind,height,raw,sheet){Room=room,Level=level,General=general,Unit=unit};
        }
        if(Regex.IsMatch(line,@"\bOPEN TO BELOW\b") && line.Length<=40)
            return new(page,"Open to below",0,raw,sheet);
        if(Regex.IsMatch(line,@"^(?:[A-Z]+ VOID|(?:[A-Z]+ )?VOID (?:TO|OVER) [A-Z].*|(?:[A-Z]+ )?VOID BELOW)$") && line.Length<=40)
            return new(page,"Open to below",0,raw,sheet);
        if(Regex.IsMatch(line,@"\bOPEN TO ABOVE\b|^VOID ABOVE$") && line.Length<=40)
            return new(page,"Open to above",0,raw,sheet);
        bool ceiling=CeilingWords.IsMatch(line);
        // A roof word on the line makes it a roof slope; several ratios on one line are ambiguous.
        bool roof=Regex.IsMatch(line,@"\b(?:ROOF|PITCH|TRUSS|TRUSSES)\b");
        var p=Pitch.Match(line);
        if(p.Success && Pitch.Matches(line).Count>1) return null;
        if(p.Success && line.Length<=80)
        {
            var parts=p.Groups["rise"].Value.Split(' ');
            decimal rise=decimal.Parse(parts[0],CultureInfo.InvariantCulture);
            if(parts.Length==2){var q=parts[1].Split('/');rise+=decimal.Parse(q[0])/decimal.Parse(q[1]);}
            if(rise is >0 and <=24 && (ceiling || roof))
                return new(page,roof?"Roof slope":"Slope",0,raw,sheet){Rise=rise};
        }
        var d=Degrees.Match(line);
        if(d.Success && line.Length<=80 && (ceiling || roof))
        {
            var deg=double.Parse(d.Groups["deg"].Value,CultureInfo.InvariantCulture);
            if(deg is >0 and <=60)
                return new(page,roof?"Roof slope":"Slope",0,raw,sheet){Rise=decimal.Round((decimal)(12*Math.Tan(deg*Math.PI/180)),4)};
        }
        if(Regex.IsMatch(line,@"\b(?:VAULTED|CATHEDRAL|SLOPED|SLOPE|SLOPING|SCISSOR) (?:CLG|CEILING)\b") && line.Length<=60)
            return new(page,"Vault",0,raw,sheet);
        return null;
    }

    static readonly Regex Several=new(@"(?<=[""'])\s+(?=(?:"+string.Join("|",Labels.SelectMany(x=>Alternatives(x.Pattern)).Where(x=>x.Length>2))+@")\b)",RegexOptions.None,TimeSpan.FromMilliseconds(250));
    static readonly Regex LabelOnly=new("^"+Labelled+Qualifier+@"\s*(?:EL(?:EV)?)?\s*[@:=]?$",RegexOptions.NonBacktracking);
    static readonly Regex ValueOnly=new(@"^(?:EL(?:EV)?\s*[:=]?\s*)?"+Number+@"\s*(?:AFF)?$",RegexOptions.NonBacktracking);
    // Pairs a label-only piece with the nearest value-only piece within three
    // character heights. Each value joins one label. Unpaired pieces pass through.
    public static List<TextPiece> Pair(IReadOnlyList<TextPiece> pieces)
    {
        var labels=new List<int>();var values=new List<int>();
        for(int i=0;i<pieces.Count;i++)
        {
            var s=Normal(pieces[i].Text);
            if(LabelOnly.Match(s) is {Success:true} lm && SurfaceOf(lm.Groups["label"].Value)!="Board note") labels.Add(i);
            else if(ValueOnly.IsMatch(s) && (s.Contains('\'') || Regex.IsMatch(s,@"\.\d{2,3}$|MM$|M$|FT$"))) values.Add(i);
        }
        var used=new HashSet<int>();
        var merged=new Dictionary<int,TextPiece>();
        var candidates=new List<(double D,int L,int V)>();
        foreach(int l in labels) foreach(int v in values)
        {
            var a=pieces[l];var b=pieces[v];
            double size=Math.Max(a.Size,b.Size);
            if(size<=0) continue;
            double d=a.At.Distance(b.At);
            double halfWidths=(a.Text.Length+b.Text.Length)*size*.35;
            // Values usually sit beside or below their label: a value above it scores a little further away.
            double score=d+(b.At.Y<a.At.Y-.3*size?.5*size:0);
            if(d<=3*size+halfWidths && Math.Abs(a.At.Y-b.At.Y)<=3*size) candidates.Add((score,l,v));
        }
        // A value about as close to two labels is ambiguous: neither label takes it.
        var unclear=candidates.GroupBy(c=>c.V).Where(g=>g.Count()>1).Where(g=>
        {
            var o=g.Select(c=>c.D).OrderBy(x=>x).ToArray();
            return o[1]-o[0]<=.05*o[0]+1e-9;
        }).Select(g=>g.Key).ToHashSet();
        foreach(var (_,l,v) in candidates.Where(c=>!unclear.Contains(c.V)).OrderBy(c=>c.D).ThenBy(c=>pieces[c.L].At.Y).ThenBy(c=>pieces[c.L].At.X))
        {
            if(used.Contains(l) || used.Contains(v)) continue;
            used.Add(l);used.Add(v);
            var label=pieces[l].Text.Trim().TrimEnd('@',':','=').Trim();
            merged[l]=pieces[l] with {Text=label+" "+pieces[v].Text.Trim()};
        }
        var result=new List<TextPiece>();
        for(int i=0;i<pieces.Count;i++)
        {
            if(merged.TryGetValue(i,out var m)) result.Add(m);
            else if(!used.Contains(i)) result.Add(pieces[i]);
        }
        return result;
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

    // Storey intervals between consecutive level or floor elevations printed on one page.
    public static IEnumerable<(string From,string To,decimal Feet,int Page)> Intervals(IEnumerable<HeightNote> notes)=>
        notes.Where(n=>n.Surface is "Level" or "Floor" && !n.General).GroupBy(n=>n.Page).SelectMany(g=>
        {
            var levels=g.GroupBy(n=>Normal(n.Level??Regex.Replace(Normal(n.Line),@"[-+]?\d.*$","").Trim()))
                .Select(x=>(Name:x.Key,Feet:x.First().Feet)).Where(x=>x.Name.Length>0)
                .GroupBy(x=>x.Feet).Select(x=>x.First()).OrderBy(x=>x.Feet).ToArray();
            return levels.Zip(levels.Skip(1),(a,b)=>(a.Name,b.Name,decimal.Round(b.Feet-a.Feet,4),g.Key));
        });
}
