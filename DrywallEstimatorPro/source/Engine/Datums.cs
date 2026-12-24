using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// Heights worked out from level markers rather than printed as notes. Each result has
// geometric or numeric evidence: a bare dimension counts only when it equals the
// difference between two compatible markers on the same sheet and sits between them;
// a bare spot elevation counts only near the drawing set's own project datum.
public static partial class Datums
{
    static readonly Regex MetricDim=new(@"^(?:\d{3,5}|\d{1,2} \d{3})$",RegexOptions.NonBacktracking);
    static readonly Regex ImperialDim=new(@"^\d{1,3}'\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?""?$",RegexOptions.NonBacktracking);
    static readonly Regex MetricSpot=new(@"^(?:\d{5,6}|\d{2,3} \d{3}|\d{2,3}\.\d{3})$",RegexOptions.NonBacktracking);
    static readonly Regex FootSpot=new(@"^\d{2,4}\.\d{1,2}'$",RegexOptions.NonBacktracking);

    // Level markers whose name alone proves nothing (L1, P2, GARAGE, ROOF, 1ST FLOOR) or whose value is
    // printed without a unit. The name of a level, and what it is the elevation of.
    const string Storeys="GROUND|MAIN|UPPER|LOWER|BASEMENT|BSMT|GARAGE|MEZZANINE|MEZZ|PENTHOUSE|ENTRY|PARKING|(?:NEW |EXIST(?:ING)? )?(?:1ST|2ND|3RD|\\d{1,2}TH|FIRST|SECOND|THIRD|FOURTH|FIFTH|SIXTH)";
    const string Numbered="(?:LEVEL|LVL) [A-Z]?\\d{1,3}[A-Z]?(?: (?:NORTH|SOUTH|EAST|WEST|UPPER|LOWER))?|[LBP]-?\\d{1,2}(?: PARKING)?|(?:(?:U/G|UG|UNDERGROUND) )?PARKING P-?\\d{1,2}|(?:LOWER|PARKING|BASEMENT|UPPER) LEVEL \\d{1,2}";
    const string LevelNames="(?:"+Storeys+") (?:FLOOR|FLR|LEVEL|SLAB)(?: SLAB)?|"+Numbered+"|BASEMENT|BSMT|GARAGE|MEZZANINE|PENTHOUSE|CRAWL ?SPACE(?: SLAB)?|FOUNDATION|(?:UPPER |LOWER |MAIN |FLAT |PENTHOUSE )?ROOF(?:TOP)?";
    // A building or unit code around the name ("UNIT A05-UPPER FLOOR", "BK - L-1") does not change what it names.
    static readonly Regex Around=new(@"^(?:(?:(?:UNIT|BLDG|BUILDING) ?)?[A-Z0-9]{1,4}(?: [A-Z]{2,4})? ?- ?(?=[A-Z]))|\s*- ?(?:UNIT|BLDG|BUILDING) ?[A-Z0-9]{1,4}$",RegexOptions.CultureInvariant);
    static readonly Regex Aside=new(@"^(?:(?:EXISTING|EXIST|EXG|EX|NEW|PROPOSED|PROP|FUTURE) )+|(?: \([A-Z][A-Z0-9 ]{0,18}\))+$",RegexOptions.CultureInvariant);
    // The storey's own number before its name ("1 MAIN FLOOR", "-2 FOUNDATION"), and words that say the level is the
    // finished one ("FIN. 1ST FLOOR", "LOWER FIN. FLOOR", "MAIN FLOOR F.F."), do not change what it names either.
    static readonly Regex StoreyNumber=new(@"^-?\d{1,2} (?=[A-Z]{4})",RegexOptions.CultureInvariant);
    static readonly Regex Finished=new(@"\b(?:FIN|FINISH|FINISHED) (?=[A-Z0-9])| (?:FF|FFE|FFL)$",RegexOptions.CultureInvariant);
    static readonly Regex LevelName=new("^(?:T/O |TO |TOP OF )?(?:"+LevelNames+")$",RegexOptions.NonBacktracking);
    static readonly Regex CeilingName=new("^(?:U/S (?:OF )?)?(?<s>"+Storeys+"|(?:LEVEL|LVL) [A-Z]?\\d{1,3})(?: FLOOR| FLR| LEVEL)? (?:CEILING|CLG)$|^(?:U/S (?:OF )?(?:(?:SUSPENDED|SUSP|DROP(?:PED)?|ACOUSTIC|ACT|T-BAR|GWB|GB|DRYWALL|FINISHED|EXISTING|NEW) )?|DROP(?:PED)? )(?:CEILING|CLG)$",RegexOptions.NonBacktracking);
    static readonly Regex PlateName=new("^[A-Z][A-Z -]{1,60} TOP PLATE$",RegexOptions.NonBacktracking);
    static readonly Regex ShortName=new(@"^(?:T/O |TO |TOP OF )?[LBP]-?\d{1,2}$",RegexOptions.NonBacktracking);
    // Names that are also rooms on a plan: a dimension in two units beside one ("GARAGE" over 24'-0" [7.32M]) is its size.
    static readonly Regex RoomLike=new("^(?:BASEMENT|BSMT|GARAGE|MEZZANINE|PENTHOUSE|CRAWL ?SPACE)$",RegexOptions.NonBacktracking);
    // Levels no room stands on.
    static readonly Regex RoofName=new(@"\b(?:ROOF|ROOFTOP|FOUNDATION)\b",RegexOptions.NonBacktracking);
    static readonly string[] NameWords=["FLOOR","FLR","LEVEL","LVL","BASEMENT","BSMT","GARAGE","MEZZ","PENTHOUSE","CRAWL","ROOF","CEILING","CLG","TOP PLATE","SLAB","FOUNDATION"];
    // A quick look before the patterns: most of the text on a sheet names no level at all.
    static bool MayName(string s)
    {
        foreach(var w in NameWords) if(s.Contains(w,StringComparison.Ordinal)) return true;
        for(int i=0;i+1<s.Length;i++)
            if(s[i] is 'L' or 'B' or 'P' && (char.IsAsciiDigit(s[i+1]) || s[i+1]=='-' && i+2<s.Length && char.IsAsciiDigit(s[i+2]))) return true;
        return false;
    }
    static string? MarkerSurface(string normal)=>MarkerSurface(normal,out _);
    static string? MarkerSurface(string normal,out string name)
    {
        normal=normal.Trim();
        name=normal;
        if(!MayName(normal)) return null;
        name=Finished.Replace(StoreyNumber.Replace(Aside.Replace(Around.Replace(normal,""),"").Trim(),""),"").Trim();
        // P1-P2 is a run between two points and CTU-P3 a machine: a short code is a level only on its own
        // or after a building's code set apart by a spaced dash ("BK - L-1").
        if(ShortName.IsMatch(name) && normal.IndexOf('-') is var dash && dash>=0 && Around.IsMatch(normal)
            && (!normal.Contains(" - ",StringComparison.Ordinal) || Regex.IsMatch(normal,@"^[LBP]?\d"))) return null;
        if(LevelName.IsMatch(name)) return "Level";
        if(CeilingName.IsMatch(name)) return "Ceiling datum";
        return PlateName.IsMatch(name)?"Plate":null;
    }

    // EL, ELEV, FFE and "fin. el." say the number is an elevation.
    const string ElevationWord="(?:(?:FIN |FF )?EL(?:EV(?:ATION)?)?|FFE)";
    static readonly Regex MarkerValue=new("^(?:(?<el>"+ElevationWord+@")\s*[:=@]?\s*)?(?<v>(?:±|\+\s*/\s*-)?\s*0""?|[+-]?\d{1,3}'(?:\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?\s*"")?|[+-]?\d{1,4}\.\d{1,3}\s*(?:'|M|FT)?|[+-]?\d{3,6}|\d{1,3} \d{3})$",RegexOptions.NonBacktracking);
    // A name and its value on one line, in either order: the first place where the line splits into both.
    // An elevation word between them belongs to the value ("BASEMENT EL. 38.50'").
    static (string Name,string Value)? Split(string line)
    {
        for(int i=line.IndexOf(' ');i>0;i=line.IndexOf(' ',i+1))
        {
            string left=line[..i].TrimEnd(':','=','@',' '),right=line[(i+1)..].TrimStart(':','=','@',' ');
            if(MarkerSurface(left)!=null && MarkerValue.IsMatch(right)) return (left,right);
            if(MarkerSurface(right)!=null && MarkerValue.IsMatch(left)) return (right,left);
        }
        return null;
    }

    sealed record Mark(TextPiece Label,TextPiece Value,string Name,string Surface,decimal Feet,string? Unit,bool Proved,string How,string Text)
    {
        public bool Zero => Feet==0;
        // A name that other notes use as well (MarkerNames): one partner is not enough.
        public bool Weak { get; init; }
    }
    static Mark? Make(TextPiece label,TextPiece value,string name,string number,string how,string text,bool same=false,MarkerNames.Name? other=null)
    {
        string plain=other?.Plain??name;
        if((other?.Surface??MarkerSurface(name,out plain)) is not string surface) return null;
        bool agreed=Vertical.TwoUnits(number,out var one) || same;
        var m=MarkerValue.Match(one);
        if(!m.Success) return null;
        var raw=m.Groups["v"].Value;
        string? unit=null;decimal feet=0;
        if(!Regex.IsMatch(raw,@"^[^\d]*0""?$"))
        {
            // One decimal without a unit is metres or decimal feet, like two decimals.
            if(Regex.IsMatch(raw,@"^[+-]?\d+\.\d$")) raw+="0";
            if(Regex.IsMatch(raw,@"^[+-]?\d{3}$")) {feet=decimal.Parse(raw,CultureInfo.InvariantCulture)/304.8m;unit=Vertical.MillimetresInferred;}
            else if(Vertical.Value(raw,out unit) is decimal v) feet=v;
            else return null;
        }
        // The line itself says it is an elevation: the word EL, or for a floor also two agreeing units or
        // decimal feet with a foot mark. A ceiling or plate printed like that can be a plain height above its
        // floor. A short code (P1, B2) also names survey points, doors and grids, and a three-figure number has
        // no certain unit: those always need a partner.
        bool elevation=m.Groups["el"].Success || other is {Elevation:true};
        bool proved=!ShortName.IsMatch(plain) && !Regex.IsMatch(raw,@"^[+-]?\d{3}$")
            && (elevation || surface=="Level" && (agreed && !RoomLike.IsMatch(plain) || Regex.IsMatch(raw,@"^[+-]?\d+\.\d+'$") && how=="inline"));
        // T/O or U/S beside a number of more than 60 ft, whichever of metres and feet it is in: no room is that high.
        if(other is {Led:true} && Math.Abs(unit is Vertical.MetresOrFeet or "m assumed"?feet*.3048m:feet)>60) proved=true;
        // Nor is a ceiling or a bulkhead lettered 108'-0" that high above its floor.
        if(other is {Surface:"Ceiling datum" or "Bulkhead"} && unit==null && raw.Contains('\'') && feet>60) proved=true;
        return Math.Abs(feet)>10000?null:new(label,value,plain,surface,feet,unit,proved,how,text){Weak=other is {Weak:true}};
    }

    // Level markers read by their layout. A name and a value become a marker when the text itself says
    // the value is an elevation, or when another marker lettered the same way in the same column supports
    // it: a different level, higher on the sheet when its value is higher, at a distance a drawing scale
    // allows. Room names, door and grid tags beside a dimension have no such partner.
    // Returns the notes and the pieces left for the ordinary label rules.
    public static (List<HeightNote> Found,List<TextPiece> Left) Markers(int page,IReadOnlyList<TextPiece> pieces,string sheet)
    {
        pieces=JoinNames(pieces);
        var marks=new List<Mark>();
        var labels=new List<(int I,string Text)>();var values=new List<(int I,string Text)>();
        for(int i=0;i<pieces.Count;i++)
        {
            var p=pieces[i];var t=Vertical.Normal(p.Text);
            if(t.Length is 0 or >90) continue;
            bool named=MayName(t),number=t[0] is '+' or '-' or '±' or 'E' or 'F' || char.IsAsciiDigit(t[0]);
            if(!named && !number) continue;
            if(MarkerSurface(t.TrimEnd(':','=',' '))!=null) {labels.Add((i,t.TrimEnd(':','=',' ')));continue;}
            bool agreed=Vertical.TwoUnits(t,out var one);
            if(number && MarkerValue.IsMatch(one)) {values.Add((i,t));continue;}
            if(named && one.Any(char.IsAsciiDigit) && Split(one) is var (name,value) && Make(p,p,name,value,"inline",p.Text.Trim(),agreed) is Mark mark) marks.Add(mark);
        }
        // Each drawing letters its markers one way: value under, over or beside the name. The way that
        // fits most names on the sheet is tried first, so a value between two names goes to the right one.
        var pairs=new List<(int L,int V,string How,double D)>();
        var words=Vertical.HeightWords(pieces);
        foreach(var (l,_) in labels) foreach(var (v,_) in values)
            if(Placed(pieces[l],pieces[v]) is {} how && !Vertical.Contested(pieces[l],pieces[v],words,pieces)) pairs.Add((l,v,how,pieces[l].At.Distance(pieces[v].At)));
        var usedL=new HashSet<int>();var usedV=new HashSet<int>();
        var text=labels.Concat(values).ToDictionary(x=>x.I,x=>x.Text);
        var candidates=new List<(Mark Mark,int L,int V)>();
        foreach(var way in pairs.GroupBy(x=>x.How).OrderByDescending(g=>g.Select(x=>x.L).Distinct().Count()).ThenBy(g=>Array.IndexOf(Ways,g.Key)))
            foreach(var (l,v,how,_) in way.OrderBy(x=>x.D).ThenBy(x=>x.L).ThenBy(x=>x.V))
            {
                if(usedL.Contains(l) || usedV.Contains(v)) continue;
                if(Make(pieces[l],pieces[v],text[l],text[v],how,pieces[l].Text.Trim().TrimEnd(':','=')+" "+pieces[v].Text.Trim()) is not Mark mark) continue;
                usedL.Add(l);usedV.Add(v);candidates.Add((mark,l,v));
            }
        var all=marks.Concat(candidates.Select(c=>c.Mark)).ToList();
        // Level names stacked line under line are the rows of a table (floor areas, parking counts), with or
        // without a value beside each: such a row neither is a marker nor supports one.
        var names=marks.Select(m=>(m.Label,m.Name,m.Surface)).Concat(labels.Select(l=>(Label:pieces[l.I],Name:MarkerSurface(l.Text,out var n)==null?"":n,Surface:MarkerSurface(l.Text)!)))
            .Where(x=>x.Surface=="Level").ToList();
        var rows=all.Where(m=>m.Surface=="Level" && names.Any(o=>o.Name!=m.Name && Aligned(o.Label,m.Label) && Math.Abs(o.Label.At.Y-m.Label.At.Y) is >0 and var dy && dy<3*m.Label.Size)).ToHashSet(ReferenceEqualityComparer.Instance);
        var found=new List<HeightNote>();var gone=new HashSet<int>();
        HeightNote? Note(Mark m)
        {
            var peers=all.Where(o=>!rows.Contains(m) && !rows.Contains(o) && Supports(m,o)).ToList();
            if(!m.Proved && peers.Count==0) return null;
            // Zero takes its unit from the markers it is measured with.
            string? unit=m.Zero?peers.FirstOrDefault(o=>!o.Zero)?.Unit:m.Unit;
            var storey=m.Surface=="Level"?m.Name:m.Surface=="Plate"?Vertical.StoreyOf(m.Name):CeilingName.Match(m.Name) is {Success:true} c && c.Groups["s"].Success?c.Groups["s"].Value:null;
            return new(page,m.Surface,m.Feet,m.Text,sheet){At=m.Label.At,Level=storey,Unit=unit,Datum=true,Marker=m.Label};
        }
        foreach(var m in marks) if(Note(m) is {} n) {found.Add(n);gone.Add(IndexOf(pieces,m.Label));}
        foreach(var (m,l,v) in candidates) if(Note(m) is {} n) {found.Add(n);gone.Add(l);gone.Add(v);}
        // Lines with other names (T/O BLOCK, U/S SOFFIT, PROPOSED ADDITION PLATE), from what is left over.
        found.AddRange(Others(page,pieces,sheet,all.Where(m=>!rows.Contains(m)).ToList(),gone));
        Unread(found,pieces);
        return (found,gone.Count==0?pieces.ToList():pieces.Where((_,i)=>!gone.Contains(i)).ToList());
    }
    static readonly Regex Continued=new(@"^(?:\([A-Z][A-Z0-9 ]{0,18}\)|(?:TOP )?PLATE|CEILING|CLG|FLOOR|LEVEL|SLAB)$",RegexOptions.NonBacktracking);
    // A level's name lettered on two lines ("SECOND FLOOR TOP" over "PLATE", "LVL 3 (NORTH)" over "(EXG)") is one
    // name. The lower line, next to which the value usually stands, gives the position.
    static IReadOnlyList<TextPiece> JoinNames(IReadOnlyList<TextPiece> pieces)
    {
        var below=Enumerable.Range(0,pieces.Count).Where(i=>pieces[i].Size>0 && pieces[i].Text.Length<=21 && Continued.IsMatch(Vertical.Normal(pieces[i].Text))).ToList();
        if(below.Count==0) return pieces;
        var result=pieces.ToList();var gone=new HashSet<int>();
        foreach(int b in below)
        {
            var low=pieces[b];
            int over=Enumerable.Range(0,pieces.Count).Where(a=>a!=b && !gone.Contains(a) && pieces[a].Size>0 && low.At.Y-pieces[a].At.Y is var dy && dy>.8*low.Size && dy<=2*low.Size
                && Math.Abs(Lettering(pieces[a])-Lettering(low))<=.35*Lettering(low) && Aligned(pieces[a],low) && MayName(Vertical.Normal(pieces[a].Text)))
                .DefaultIfEmpty(-1).First();
            if(over<0) continue;
            var name=pieces[over].Text.Trim()+" "+low.Text.Trim();
            // Two names one under the other (UPPER FLOOR, CEILING) stay apart unless together they name a level.
            if(MarkerSurface(Vertical.Normal(name))==null || !low.Text.Contains('(') && MarkerSurface(Vertical.Normal(pieces[over].Text))!=null) continue;
            result[b]=low with {Text=name,W=Math.Max(low.W,pieces[over].W)};gone.Add(over);
        }
        return gone.Count==0?pieces:result.Where((_,i)=>!gone.Contains(i)).ToList();
    }
    static int IndexOf(IReadOnlyList<TextPiece> pieces,TextPiece p)
    {
        for(int i=0;i<pieces.Count;i++) if(ReferenceEquals(pieces[i],p)) return i;
        return -1;
    }

    static readonly string[] Ways=["under","over","right","left","inline"];
    static double Wide(TextPiece p)=>p.W>0?p.W:p.Text.Length*p.Size*.55;
    // Size is the middle character's height, which for 9'-0" is a foot mark's: the box of the whole text says how large it is lettered.
    static double Lettering(TextPiece p)=>Math.Max(p.Size,Math.Min(p.W,p.H));
    // Where a value sits beside a name, or null when it is not next to it or is turned the other way.
    static string? Placed(TextPiece name,TextPiece value)
    {
        double n=Lettering(name),v=Lettering(value),size=Math.Max(n,v);
        if(name.Size<=0 || value.Size<=0 || v<.6*n || v>1.8*n) return null;
        if(name.H>1.2*Math.Max(name.W,.1)&&name.Text.Length>2 || value.H>1.2*Math.Max(value.W,.1)&&value.Text.Length>2) return null;
        double dx=value.At.X-name.At.X,dy=value.At.Y-name.At.Y,half=(Wide(name)+Wide(value))/2;
        if(Math.Abs(dy)<=.6*size) return Math.Abs(dx)-half is var gap && gap>-size && gap<=6*size?dx>0?"right":"left":null;
        if(Math.Abs(dy)<=2.8*size && Math.Abs(dx)<half) return dy>0?"under":"over";
        return null;
    }
    // The same column: centres, left edges or right edges in line.
    static bool Aligned(TextPiece p,TextPiece q)=>new[]{0d,-.5,.5}.Any(k=>Math.Abs(p.At.X+k*Wide(p)-q.At.X-k*Wide(q))<=1.5*Math.Max(p.Size,q.Size));
    static bool ThreeFigures(Mark m)=>m.Unit==Vertical.MillimetresInferred && m.Feet*304.8m is >0 and <999.5m;
    static bool Supports(Mark a,Mark b)
    {
        if(ReferenceEquals(a,b) || a.Name==b.Name || a.Feet==b.Feet || a.How!=b.How) return false;
        // Two ceilings or plates can be heights above their own floors: only a level proves an elevation.
        if(a.Surface!="Level" && b.Surface!="Level") return false;
        if(!a.Zero && !b.Zero && a.Unit!=b.Unit) return false;
        // Two three-figure numbers without a unit are as likely room numbers (GARAGE 120, MEZZANINE 350): one proves nothing about the other.
        if(ThreeFigures(a) && ThreeFigures(b)) return false;
        if(!Aligned(a.Label,b.Label) && !Aligned(a.Value,b.Value)) return false;
        double dy=b.Label.At.Y-a.Label.At.Y,feet=(double)(a.Feet-b.Feet);
        if(Math.Sign(dy)!=Math.Sign(feet)) return false;
        return Math.Abs(dy/feet) is >=.5 and <=60;
    }

    // Marker value in whole units of its system: millimetres, or sixteenths of an inch.
    // Markers whose unit is unknown (two decimals, no unit) take part in nothing.
    public static (string System,long Units)? Measure(HeightNote n)
    {
        if(!n.HasValue || n.Rise!=null) return null;
        if(n.Unit is Vertical.MillimetresInferred or Vertical.MetricDrawing or "m assumed" or Vertical.MetresMetric or Vertical.MetresByFloors)
            return ("metric",(long)Math.Round(n.Feet*304.8m));
        if(n.Unit==Vertical.FeetByFloors) return ("imperial",(long)Math.Round(n.Feet*192m));
        if(n.Unit==null && (n.Line.Contains('\'') || Regex.IsMatch(n.Line,@"\d\s*FT\b",RegexOptions.IgnoreCase))) return ("imperial",(long)Math.Round(n.Feet*192m));
        return null;
    }
    // Elevations printed to the nearest half inch or hundredth of a foot differ from the dimension between
    // them by up to a quarter inch (4 sixteenths). Exact matches are preferred, and only named levels get
    // this allowance: among many bare spot elevations some pair always comes close.
    const long Rounding=4;
    static bool IsFloor(HeightNote n)=>n.Surface is "Level" or "Floor";
    // A roof ends a storey but no room stands on it.
    static bool IsRoof(HeightNote n)=>n.Datum && n.Level!=null && RoofName.IsMatch(n.Level);
    // A marked floor: a storey someone stands on, not a roof.
    public static bool StoodOn(HeightNote n)=>n.Datum && n.Surface=="Level" && !IsRoof(n);
    static string? Above(HeightNote hi)=>hi.Surface switch
    {
        "Structure" or "Structure AFF"=>"Structure AFF",
        "Top" or "Top AFF"=>"Top AFF",
        "Plate"=>"Plate",
        "Level" or "Floor"=>"Floor to floor",
        "Ceiling datum"=>"Ceiling",
        "Bulkhead" when hi.Datum=>"Bulkhead",
        _=>null
    };

    // The height difference between two elevations, only when they are comparable:
    // same sheet, same unit system and not mixing a geodetic or relative-to-floor value.
    public static decimal? Difference(HeightNote low,HeightNote high)
    {
        if(low.Page!=high.Page || Vertical.IsElevation(low) || Vertical.IsElevation(high)) return null;
        if(Measure(low) is not var (a,x) || Measure(high) is not var (b,y) || a!=b) return null;
        return a=="metric" ? decimal.Round((y-x)/304.8m,6) : (y-x)/192m;
    }

    // 8'-0" is the tail of 118'-0" but not that marker's value: the value starts after a space.
    static bool EndsWithValue(string line,string value)=>line.EndsWith(value,StringComparison.Ordinal) && (line.Length==value.Length || line[^(value.Length+1)]==' ');

    static bool Repeats(HeightNote m,HeightNote of)=>!ReferenceEquals(m,of) && Math.Abs(m.At!.Value.X-of.At!.Value.X)<=30;

    public static IEnumerable<HeightNote> Between(int page,IReadOnlyList<HeightNote> notes,IReadOnlyList<TextPiece> pieces,string sheet)
    {
        var markers=notes.Where(n=>n.At!=null && !n.General && Printed(n)!=null && Above(n)!=null).ToList();
        if(markers.Count<2) yield break;
        var measured=markers.Select(m=>(Note:m,M:Printed(m)!.Value)).ToList();
        var floors=measured.Where(m=>IsFloor(m.Note) && !IsRoof(m.Note)).ToList();
        var printed=notes.Select(n=>Vertical.Normal(n.Line)).ToHashSet();
        List<PlacedText>? texts=null;
        static PlacedText Placed(TextPiece p)=>new(p.Text,p.At,p.Size,p.W,p.H);
        foreach(var piece in pieces)
        {
            var t=Vertical.Normal(piece.Text);
            if(piece.Size<=0 || printed.Contains(t)) continue;
            (string System,long Units)? dim=null;
            if(MetricDim.IsMatch(t)) dim=("metric",long.Parse(t.Replace(" ",""),CultureInfo.InvariantCulture));
            else if(ImperialDim.IsMatch(t))
            {
                try{dim=("imperial",(long)Math.Round(Feet.Parse(t.EndsWith('"')||!Regex.IsMatch(t,@"'\s*-?\s*\d")?t:t+"\"")*192m));}
                catch(ArgumentException){}
            }
            // 2.46 m or 8.5', or 2.464 beside markers lettered 19.32 and 16.86.
            long slack=0;
            if(dim==null && Lettered(t) is var (otherSystem,otherUnits,rounded)) (dim,slack)=((otherSystem,otherUnits),rounded);
            if(dim is not var (system,units) || units<=0) continue;
            bool both=system=="imperial" && Vertical.TwoUnits(t,out _);
            // The value of a marker is not a dimension to it.
            if(markers.Any(n=>n.Datum && EndsWithValue(n.Line,piece.Text.Trim()) && Math.Abs(n.At!.Value.Y-piece.At.Y)<=3*Lettering(piece) && Math.Abs(n.At.Value.X-piece.At.X)<=80)) continue;
            var found=new List<(HeightNote Lo,HeightNote Hi,double Gap,long Off)>();
            foreach(var (lo,l) in floors)
            foreach(var (hi,h) in measured)
            {
                // 3.07m [10'-0 3/4"] between two levels in metres: the text gives the length in their unit too.
                bool other=l.System=="metric" && system=="imperial" && both;
                if(ReferenceEquals(lo,hi) || l.System!=h.System || l.System!=system && l.System!=Open && !other) continue;
                long off=l.System==Open?OpenGap(h.Units-l.Units,system,units):Math.Abs(h.Units-l.Units-(other?(long)Math.Round(units*304.8m/192):units));
                if(off>(l.System==Open || other?OpenRounding:system=="imperial" && lo.Datum && hi.Datum?Rounding:slack)) continue;
                // Higher elevations are drawn higher up the sheet; the dimension text lies between them.
                double top=hi.At!.Value.Y,bottom=lo.At!.Value.Y;
                if(top>=bottom || piece.At.Y<=top-piece.Size || piece.At.Y>=bottom+piece.Size) continue;
                double gap=Math.Min(Math.Abs(piece.At.X-lo.At.Value.X),Math.Abs(piece.At.X-hi.At.Value.X));
                if(gap>250) continue;
                // The same level printed again between the two, in the column of either: they belong to two drawings, one above the
                // other or side by side.
                double margin=.1*(bottom-top);
                if(measured.Any(m=>(m.M==l && IsFloor(m.Note) || m.M==h && m.Note.Surface==hi.Surface) && (Repeats(m.Note,lo) || Repeats(m.Note,hi)) && m.Note.At!.Value.Y>top+margin && m.Note.At.Value.Y<bottom-margin)) continue;
                found.Add((lo,hi,gap+250*off,off));
            }
            // A pair that only comes close never puts an exact one in doubt.
            if(found.Any(f=>f.Off==0)) found.RemoveAll(f=>f.Off!=0);
            if(found.Count==0 || found.Select(f=>Above(f.Hi)).Distinct().Count()>1) continue;
            // "WINDOW HEAD" beside it: whatever levels it happens to equal, it measures the window. "EX. B'HD @" over it: it is that note's value.
            if(Dimensions.MeasuresOther(Placed(piece),texts??=pieces.Select(Placed).ToList())!=null || Introduced(piece,pieces)) continue;
            // Storeys of one height on sheets with two views: the levels of one view stand closest together, while a
            // level of the lower view and one of the upper view with the same difference span both.
            double Span((HeightNote Lo,HeightNote Hi,double Gap,long Off) f)=>f.Lo.At!.Value.Y-f.Hi.At!.Value.Y;
            double nearest=1.2*found.Min(Span);
            var best=found.Where(f=>Span(f)<=nearest).OrderBy(f=>f.Gap).ThenBy(f=>f.Lo.Line,StringComparer.Ordinal).ThenBy(f=>f.Hi.Line,StringComparer.Ordinal).First();
            decimal feet=system=="imperial"?units/192m:units/304.8m;
            // From a floor past the whole storey over it to a plate or a ceiling is no height of one room.
            var (from,to)=(measured.First(m=>ReferenceEquals(m.Note,best.Lo)).M,measured.First(m=>ReferenceEquals(m.Note,best.Hi)).M);
            bool Storey(long apart)=>feet*apart/(to.Units-from.Units)>=6.5m;
            if(Above(best.Hi)!="Floor to floor" && floors.Any(f=>f.M.System==from.System && Storey(f.M.Units-from.Units) && Storey(to.Units-f.M.Units)
                && f.Note.At!.Value.Y<best.Lo.At!.Value.Y && f.Note.At.Value.Y>best.Hi.At!.Value.Y)) continue;
            yield return CeilingNotes.Of(new HeightNote(page,Above(best.Hi)!,feet,$"{piece.Text.Trim()} ({best.Lo.Line.Trim()} to {best.Hi.Line.Trim()})",sheet)
                {At=piece.At,Level=best.Lo.Level,Unit=system==Open?Vertical.MetresOrFeet:system=="metric" && !UnitSaid.IsMatch(t)?Vertical.MillimetresInferred:null},best.Hi.Line);
        }
    }

    // Bare spot elevations. Metric: five-digit millimetres or three-decimal metres within
    // 2 m below to 10 m above the set's own floor levels, and only where those levels are
    // at least 50 m (a project datum, which ordinary plan dimensions do not reach).
    // Decimal feet with a foot mark: within 10 ft below to 40 ft above decimal-foot floor levels.
    public static IEnumerable<HeightNote> Spots(IReadOnlyList<HeightNote> notes,IReadOnlyDictionary<int,(List<TextPiece> Pieces,string Sheet)> pages)
    {
        var floors=notes.Where(n=>IsFloor(n) && !n.General).ToList();
        var metric=floors.Select(Measure).Where(m=>m?.System=="metric").Select(m=>m!.Value.Units).Where(u=>u>=50000).ToList();
        var feet=floors.Where(n=>n.Unit==null && Regex.IsMatch(n.Line,@"\d\.\d{1,2}'")).Select(n=>n.Feet).ToList();
        if(metric.Count==0 && feet.Count==0) yield break;
        var printed=notes.Select(n=>(n.Page,Vertical.Normal(n.Line))).ToHashSet();
        // Elevations and sections print level markers; bare numbers there repeat those markers.
        var marked=notes.Where(n=>n.Surface is "Level" or "Floor" or "Structure" or "Structure AFF" or "Top" or "Plate" && !Vertical.IsElevation(n) && !n.General)
            .Select(n=>n.Page).ToHashSet();
        foreach(var (page,(pieces,sheet)) in pages.Where(x=>!marked.Contains(x.Key)).OrderBy(x=>x.Key))
        foreach(var piece in pieces)
        {
            var t=Vertical.Normal(piece.Text);
            if(printed.Contains((page,t))) continue;
            if(metric.Count>0 && MetricSpot.IsMatch(t))
            {
                bool metres=t.Contains('.');
                long mm=metres?(long)Math.Round(decimal.Parse(t,CultureInfo.InvariantCulture)*1000):long.Parse(t.Replace(" ",""),CultureInfo.InvariantCulture);
                if(mm<metric.Min()-2000 || mm>metric.Max()+10000) continue;
                yield return new HeightNote(page,"Floor",mm/304.8m,"SPOT EL "+piece.Text.Trim(),sheet)
                    {At=piece.At,Unit=metres?"m assumed":Vertical.MillimetresInferred};
            }
            else if(feet.Count>0 && FootSpot.IsMatch(t))
            {
                var v=decimal.Parse(t[..^1],CultureInfo.InvariantCulture);
                if(v<feet.Min()-10 || v>feet.Max()+40) continue;
                yield return new HeightNote(page,"Floor",v,"SPOT EL "+piece.Text.Trim(),sheet){At=piece.At};
            }
        }
    }
}
