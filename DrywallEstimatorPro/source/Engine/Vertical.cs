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
    // Finish tag code (GWB-1) and the legend text that defines it, when there is one.
    public string? Tag { get; init; }
    public string? Legend { get; init; }
    // How the text was read: null for text embedded in the PDF, OcrText.Method for a scanned page.
    public string? Method { get; init; }
    // Printed with a tolerance (+/-, ±): the drawing gives the value as approximate.
    public bool Approximate { get; init; }
    // Read as a level marker by its layout (Datums.Markers): an elevation, never a height by itself.
    public bool Datum { get; init; }
    // What a ceiling is made of, when that is not drywall as far as the drawing says: CeilingNotes.NotKnown, or the material named.
    // Null for every other note.
    public string? Finish { get; init; }
    // A line with an arrowhead or a dot at its end runs from this ceiling plan tag to another place (CeilingTags.Points): it may be a beam or a bulkhead there.
    public bool Pointed { get; init; }
    // Where that line ends.
    public Pt? PointsAt { get; init; }
    // What a ceiling height is when it is only that of the high or low point of a slope (CeilingNotes.AtPoint): "the height under the
    // ridge beam". It is never the height of a flat ceiling or of the walls. Null for every other note.
    public string? Point { get; init; }
    // The room a schedule line or a tag under a room number is for, as the drawing marks it (RoomLinks). Null for every other note.
    public RoomMark? Mark { get; init; }
    // The lettering of a level marker's name, which shows the column it stands in.
    internal TextPiece? Marker { get; init; }
    // Where the first storey named below it in that column without a value that could be read stands (Datums.Unread).
    internal double? UnreadStorey { get; init; }
    // The two elevations a height was worked out from (Datums.AboveFloors); null for a printed height.
    internal (HeightNote Upper,HeightNote Floor)? From { get; init; }
    // Set when a project correction rule changed this reading (Corrections).
    public string? Corrected { get; init; }
    public bool HasValue => Feet!=0 || Surface is "Floor" or "Level" or "Floor AFF";
    public override string ToString()=>$"p{Page} {Sheet} • {Surface}"+(Datum && !Vertical.IsElevation(this) && Surface is not ("Level" or "Ceiling datum")?" elevation":"")+
        (Rise is decimal r?$" {r:0.##}/12":HasValue?$" {Feet:0.###} ft":"")+
        (Unit==null?"":" ("+Unit+")")+(Finish==null?"":" • "+Finish)+(Point==null?"":" • "+Point)+(Legend==null?"":" • "+Tag+" = "+Legend)+(Room==null?"":" • "+Room)+(General?" • typical":"")+(Method==null?"":Method==Datums.Subtracted?" • worked out from two elevations":" • read by "+Method)+(Corrected==null?"":" • "+Corrected)+$" • {Line}";
}
// One positioned line of drawing text. Size is the character height in page units.
public record TextPiece(string Text,Pt At,double Size)
{
    // Box width and height in page units, when the reader knows them (0 otherwise).
    public double W { get; init; }
    public double H { get; init; }
    // Which way the text goes on along the sheet: how the place of a letter follows from its place in the text. Zero when the reader does not know it. The box does not show it.
    public Pt Run { get; init; }
}

public static class Vertical
{
    public const string MillimetresInferred="mm inferred", MetresOrFeet="m or ft unconfirmed", MetricDrawing="mm (metric drawing)",
        MetresMetric="m (metric drawing)", FeetImperial="ft (imperial drawing)",
        // No unit printed: the distances between the floors only fit this one (Datums.OpenUnits).
        MetresByFloors="m (by the distances between the marks)", FeetByFloors="ft (by the distances between the marks)",
        // An EL value measured from the project datum. A bare number keeps its unit open until the set settles it.
        Elevation="elevation", ElevationUnconfirmed="elevation, m or ft unconfirmed",
        ElevationMetric="elevation, m (metric drawing)", ElevationImperial="elevation, ft (imperial drawing)";
    public static bool IsElevation(HeightNote n)=>n.Unit is Elevation or ElevationUnconfirmed or ElevationMetric or ElevationImperial;
    // Stops only a pattern that would never end. It is clock time: on a busy or slow computer a line can wait a good part
    // of a second for its turn, and running out of time ends the reading of the whole drawing.
    internal const int Runaway=10000;
    static readonly Regex MetricSign=new(@"\b1\s*:\s*(?:5|10|20|25|50|75|100|125|200|250|500)\b|\d\s?MM\b|(?<![\d.])\d{1,3} \d{3}(?![\d.])",RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(Runaway));
    static readonly Regex ImperialSign=new(@"\d'\s*-\s*\d|\d""\s*=\s*1'|\d'\s*-?\s*0""",RegexOptions.NonBacktracking);
    // Counts of metric and imperial dimension signs in page text: scale ratios, "mm" and grouped digits
    // against feet-and-inch dimensions and imperial scales.
    // Door and window sizes ("3'0\"x6'8\"") are product sizes, printed in feet and inches even on metric sets,
    // so they are not counted as evidence of the drawing's dimension system.
    static readonly Regex ProductSize=new(@"\d{1,2}'\s*-?\s*\d{1,2}""?\s*[xX\u00D7]\s*\d{1,2}'\s*-?\s*\d{1,2}""?",RegexOptions.NonBacktracking);
    public static (int Metric,int Imperial) UnitEvidence(string text)=>(MetricSign.Count(text),ImperialSign.Count(ProductSize.Replace(text," ")));
    // Units are inferred only with evidence: a drawing set whose dimensions are clearly one system
    // (at least 20 signs and four times as many as the other) settles numbers printed without a unit.
    public static string? System((int Metric,int Imperial) e)=>
        e.Metric>=20 && e.Metric>=4*e.Imperial?"metric":e.Imperial>=20 && e.Imperial>=4*e.Metric?"imperial":null;
    public static HeightNote Settle(HeightNote n,string? system)
    {
        if(n.Unit==MillimetresInferred) return system=="metric"?n with {Unit=MetricDrawing}:n;
        if(n.Unit==ElevationUnconfirmed)
            return system switch
            {
                "metric"=>n with {Unit=ElevationMetric},
                "imperial"=>n with {Feet=decimal.Round(n.Feet*.3048m,2),Unit=ElevationImperial},
                _=>n
            };
        if(n.Unit==MetresOrFeet)
            // Main, upper, garage or basement floor elevation (MFE: 58.40) is a survey level, in metres on Canadian
            // sites even where the building is drawn in feet: the drawing's own system does not settle it.
            return system=="imperial" && SurveyLevel.IsMatch(Normal(n.Line))?n:system switch
            {
                "metric"=>n with {Unit=MetresMetric},
                "imperial"=>n with {Feet=decimal.Round(n.Feet*.3048m,2),Unit=FeetImperial},
                _=>n
            };
        return n;
    }

    static readonly Regex SurveyLevel=new(@"^[BGLMU]FE\b|\b[BGLMU]FE$",RegexOptions.NonBacktracking);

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
        ("U/S STRUCTURE|U/S STRUCT|U/S (?:OF )?(?:ROOF )?(?:(?:STL |STEEL )?DECK|JOISTS?|FRAMING|STRUCTURE|TRUSS(?:ES)?|BEAMS?|SLAB)|U/S (?:OF )?ROOF|UNDERSIDE OF (?:THE )?(?:ROOF )?(?:JOISTS?|FRAMING|DECK|STRUCTURE|TRUSS(?:ES)?|ROOF FRAMING|BEAMS?|SLAB)|BO (?:JOISTS?|STRUCTURE|DECK)|BOTTOM OF (?:JOISTS?|STRUCTURE|DECK)","Structure"),
        ("FINISHED FLOOR|FIN FLOOR|FIN FLR|[BGLMU]FE|FFE|FFL|FF|FL|TO SUB-?FLOOR|TOP OF SUB-?FLOOR|SUB-?FLOOR|T/O SLAB|TO SLAB|TOP OF SLAB","Floor"),
        (@"(?:T/O |TOP OF )?LEVEL [A-Z]?\d{1,3}[A-Z]?|(?:GROUND|MAIN|FIRST|SECOND|THIRD|FOURTH|UPPER|LOWER|BASEMENT) (?:FLOOR|LEVEL)(?: LEVEL)?|RL|EL","Level"),
        ("GYP BD|GWB","Board note")];
    static readonly Regex Label=new("^(?:"+string.Join("|",Labels.Select(x=>"(?:"+x.Pattern+")"))+")$",RegexOptions.NonBacktracking);
    static readonly string Number=@"(?:[+-]?\d{1,3}'(?:\s*-?\s*(?:\d{1,2}(?:\s+\d{1,2}/\d{1,2})?|\d{1,2}/\d{1,2})\s*""?)?|[+-]?\d+(?:\.\d+)?\s*(?:MM|M|FT)|[+-]?\d{1,4}\.\d{1,2}'|[+-]?\d{1,4}\.\d{2,3}|\d{1,3} \d{3}|\d{4,6})";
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
    static readonly Regex Storey=new(@"^(?:T/O |TO |TOP OF )?(?<s>(?:MAIN|UPPER|LOWER|BASEMENT|GROUND|FIRST|SECOND|THIRD|FOURTH|MEZZANINE)(?: FLOOR| LEVEL)?|LEVEL [A-Z]?\d{1,3}[A-Z]?)$",RegexOptions.NonBacktracking);
    // The storey before a plate's name ("T.O. MAIN TOP PLATE" is the plate of MAIN), or null.
    public static string? StoreyOf(string plate)=>plate.EndsWith(" TOP PLATE",StringComparison.Ordinal) && Storey.Match(plate[..^10]) is {Success:true} m?m.Groups["s"].Value:null;
    // A tolerance after a value ("CH: 12'-0\"+/-") marks it as approximate; the value is read as printed.
    const string Tolerance=@"(?:\s*(?<tol>\+\s*/\s*-|±|\+-))?";
    const string Tail=@"(?:\s+(?<tail>TYP(?:ICAL)?|UNO|U N O|UNLESS NOTED OTHERWISE|NOM|ABOVE FINISHED FLOOR|ABOVE FIN FLOOR|EXISTING|EXIST|EX))?";
    // The type number of a finish (GWB-1, ACT-2A) ends there: in CEILING - 112'-11" the 11 begins the height itself.
    const string Qualifier=@"(?:\s*-\s*\d{1,2}(?:[A-Z]|[\s@:=(]|$))?(?:\s*\(?(?<qual>SUB-?FLOOR|FLOOR|FIN(?:ISHED)? FLOOR|SLAB|[A-Z -]{1,20})\))?(?:\s+(?:SUB-?FLOOR|FIN(?:ISHED)? FLOOR|SLAB))?";
    // A dash with a space after it stands between a label and its value (CEILING - 9'-0"); a dash against the digits is a minus sign.
    static readonly Regex LabelFirst=new(@"^(?:(?:(?<room>[A-Z][A-Z0-9 &/#-]{1,30}?)\s+)?(?<size>"+Size+@")\s+)?"+Labelled+Qualifier+@"\s*(?:(?:[@:=]|(?<dash>-\s)|AT\b)\s*)?(?:(?<el>EL(?:EV(?:ATION)?)?)\s*[:=]?\s*)?(?<value>"+Number+@")"+Tolerance+@"\s*(?<aff>AFF|FF)?"+Tolerance+Tail+"$",RegexOptions.NonBacktracking);
    // Words before the label without a room size (a storey name or a room name); tried only when LabelFirst fails.
    static readonly Regex LabelPrefixed=new(@"^(?:(?<prefix>[A-Z][A-Z0-9 &/#-]{0,30}?)\s+)?"+Labelled+Qualifier+@"\s*(?:(?:[@:=]|(?<dash>-\s)|AT\b)\s*)?(?:(?<el>EL(?:EV(?:ATION)?)?)\s*[:=]?\s*)?(?<value>"+Number+@")"+Tolerance+@"\s*(?<aff>AFF|FF)?"+Tolerance+Tail+"$",RegexOptions.NonBacktracking);
    const string Size=@"\d{1,3}'(?:\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?\s*"")?\s*X\s*\d{1,3}'(?:\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?\s*"")?";
    static readonly Regex ValueFirst=new(@"^(?:(?<room>[A-Z][A-Z0-9 &/#-]{1,30}?)\s+)?(?:(?<size>"+Size+@")\s+)?(?<value>"+Number+@")"+Tolerance+@"\s*(?<aff>AFF\s*)?(?:(?:EXISTING|EXIST|EX|NEW|HIGH)\s+)?(?:(?<of>(?:MAIN|UPPER|LOWER|BASEMENT|GROUND|FIRST|SECOND|THIRD|FOURTH|1ST|2ND|3RD)(?: FLOOR| LEVEL)?)\s+)?"+ValueLabelled+Tail+"$",RegexOptions.NonBacktracking);
    static readonly Regex Pitch=new(@"(?<![\d/])(?<rise>\d{1,2}(?:\.\d{1,2})?|\d{1,2}\s+\d/\d)\s*(?::|/|IN)\s*12(?![\d/])",RegexOptions.None,TimeSpan.FromMilliseconds(Runaway));
    static readonly Regex Degrees=new(@"(?<!\d)(?<deg>\d{1,2}(?:\.\d)?)\s*(?:°|DEG(?:REES?)?\b)",RegexOptions.None,TimeSpan.FromMilliseconds(Runaway));
    static readonly Regex CeilingWords=new(@"\b(?:CLG|CEILING|VAULT|VAULTED|CATHEDRAL|SCISSOR)\b",RegexOptions.NonBacktracking);
    static readonly string[] Types=["REFLECTED CEILING PLAN","FOUNDATION PLAN","BASEMENT PLAN","ROOF PLAN","INTERIOR ELEVATION","BUILDING ELEVATION","BUILDING SECTION","WALL SECTION","ROOM FINISH SCHEDULE","GENERAL NOTES","DRAWING INDEX","FLOOR PLAN","DETAIL","REVISION"];

    static readonly (string From,string To)[] Fractions=[("¼"," 1/4"),("½"," 1/2"),("¾"," 3/4"),("⅛"," 1/8"),("⅜"," 3/8"),("⅝"," 5/8"),("⅞"," 7/8"),("⅓"," 1/3"),("⅔"," 2/3")];
    // Upper case, uniform quote marks, no abbreviation periods (C.L.G. -> CLG, EL. -> EL), single spaces.
    public static string Normal(string s)
    {
        var u=s.ToUpperInvariant().Replace('′','\'').Replace('″','"').Replace('’','\'').Replace('‘','\'').Replace('”','"').Replace('“','"').Replace("''","\"").Replace('–','-').Replace('—','-');
        foreach(var (f,t) in Fractions) u=u.Replace(f,t);
        // A period run into the next word separates them (EX.BASEMENT, T.O.PLATE).
        u=Regex.Replace(u,@"(?<=[A-Z])\.(?=[A-Z]{3})"," ");
        u=Regex.Replace(u,@"(?<=[A-Z])\.","");
        u=Regex.Replace(u,@"\s+"," ").Trim();
        return Regex.Replace(u,@"(\d)\s+(\d{1,2}/\d{1,2})","$1 $2");
    }
    public static string SheetType(string text)
    {
        var upper=text.ToUpperInvariant();
        return Types.FirstOrDefault(upper.Contains)??"Unclassified";
    }
    internal static decimal? Value(string raw,out string? unit)
    {
        unit=null;
        var s=raw.Replace(" ","").Replace("+","");
        bool negative=s.StartsWith('-');
        s=s.TrimStart('-');
        try
        {
            decimal v;
            if(Regex.IsMatch(s,@"^\d{1,4}\.\d{3}$")) {v=decimal.Parse(s,CultureInfo.InvariantCulture)/.3048m;unit="m assumed";}
            // Two decimals without a unit: metres or decimal feet. The drawing's other dimensions decide (Settle).
            else if(Regex.IsMatch(s,@"^\d{1,4}\.\d{2}$")) {v=decimal.Parse(s,CultureInfo.InvariantCulture)/.3048m;unit=MetresOrFeet;}
            else if(Regex.IsMatch(s,@"^\d{1,4}\.\d{1,3}'$")) v=decimal.Parse(s[..^1],CultureInfo.InvariantCulture);
            // Whole numbers of four or more digits beside a height label are millimetres on metric drawings.
            else if(Regex.IsMatch(s,@"^\d{4,6}$")) {v=decimal.Parse(s,CultureInfo.InvariantCulture)/304.8m;unit=MillimetresInferred;}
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
        // A ratio to 12 alone is a roof pitch only on a sheet that shows roofs: a roof is named and the sheet is an
        // elevation, a section or a roof plan. One fraction alone (6/12) can be a sheet count: two are needed.
        bool pitches=positioned && list.Any(x=>RoofWord.IsMatch(Normal(x.Text))) && list.Any(x=>x.Text.Length<=60 && RoofSheet.IsMatch(Normal(x.Text)))
            && list.Select(x=>Normal(x.Text)).Where(x=>x.Length<=12 && BarePitch.IsMatch(x)).ToList() is var ratios && (ratios.Count>1 || ratios.Any(x=>x.Contains(':')||x.Contains('"')));
        if(positioned)
        {
            var (markers,left)=Datums.Markers(page,JoinFractions(JoinFeet(list)),sheet);
            foreach(var m in markers) yield return m;
            list=CeilingNotes.Join(Pair(left));
        }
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
            // Brackets around the whole note ("(CLG @ 7'-11")" under a room name) say nothing about it.
            if(line[0]=='(' && line[^1]==')' && line.IndexOf('(',1)<0) line=line[1..^1].Trim();
            if(pitches && BarePitch.Match(line) is {Success:true} bare && decimal.Parse(bare.Groups["r"].Value,CultureInfo.InvariantCulture) is >=2 and <=24 and var up)
            {yield return new(page,"Roof slope",0,piece.Text.Trim(),sheet){Rise=up,At=piece.At};continue;}
            TwoUnits(line,out line);
            Pt? at=positioned?piece.At:null;
            if(TagPairs.IsMatch(line) && TagPair.Count(line)>1)
            {
                foreach(Match pair in TagPair.Matches(line))
                    if(Parse(page,pair.Value,sheet,pair.Value) is HeightNote tagged) yield return tagged with {At=at};
                continue;
            }
            HeightNote? One(string text)=>Parse(page,text,sheet,piece.Text.Trim())??CeilingNotes.Read(page,text,sheet,piece.Text.Trim());
            // 9'-7" CLG UNDER RIDGE BEAM: the rest is read as usual, and the note keeps what the number is.
            var note=CeilingNotes.WithoutPoint(line,out var point) is string flat && One(flat) is {Surface:"Ceiling" or "Vault",HasValue:true} high?high with {Point=point}:One(line);
            if(note!=null) {yield return note with {At=at};continue;}
            // Several notes printed on one line ("BULKHEAD @6'9" BULKHEAD @6'10"") are read one by one.
            var parts=Several.Split(line);
            if(parts.Length<2) continue;
            foreach(var part in parts)
                if(Parse(page,part.Trim(),sheet,part.Trim()) is HeightNote one) yield return one with {At=at};
        }
    }

    const string FeetValue=@"[+-]?\d{1,4}(?:'(?:\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?\s*"")?|(?:\.\d{1,3})?\s*(?:'|FT))",MetreValue=@"[+-]?\d{1,4}\.\d{1,3}\s*M|\d{3,6}(?:\s*MM)?";
    const string EitherValue="(?:"+FeetValue+"|"+MetreValue+")";
    static readonly Regex Two=new(@"(?:^|[^\d.'])(?<a>"+EitherValue+@")\s*(?:/\s*(?<b>"+EitherValue+@")|\(\s*(?<b>"+EitherValue+@")\s*\)|(?<square>\[)\s*(?<b>"+EitherValue+@")\s*\])(?:$|(?<after>[^\w.'""]))",RegexOptions.NonBacktracking);
    static readonly Regex Apart=new(@"^(?<a>"+FeetValue+@") (?<b>\d{1,3}\.\d{1,3} ?M)$|^(?<a>\d{1,3}\.\d{1,3} ?M) (?<b>"+FeetValue+")$",RegexOptions.NonBacktracking);
    // One value printed in feet and in metres ("12.70 m (41.67 ft)", "68'-6\"/20.89M", "9'-0\" [2.7M]").
    // True when they agree within the rounding of the coarser one: the line is returned with the value in feet
    // only. Otherwise the line is returned as printed, which no label rule reads: when the two contradict each
    // other nothing says which one is right.
    public static bool TwoUnits(string line,out string one)
    {
        one=line;
        if(!Imperial(line) && !line.Contains("FT",StringComparison.Ordinal)) return false;
        var m=line.AsSpan().IndexOfAny("/([")<0?Match.Empty:Two.Match(line);
        // Side by side with nothing between them, both lettered with their units: 12'-1" 3.68 M, 3.30 M 10'-9 3/4".
        if(!m.Success && line.Contains('M') && line.Contains('.')) m=Apart.Match(line);
        if(!m.Success) return false;
        string a=m.Groups["a"].Value,b=m.Groups["b"].Value;
        bool imperial=Imperial(a);
        if(imperial==Imperial(b)) return false;
        string feetText=imperial?a:b,metreText=imperial?b:a;
        // A bare whole number is millimetres only in square brackets behind the feet: 9'-0" [2743].
        if(Regex.IsMatch(metreText,@"^\d+$") && !(imperial && m.Groups["square"].Success)) return false;
        if(Value(feetText,out _) is not decimal feet) return false;
        var digits=Regex.Match(metreText,@"\d+(?:\.(?<d>\d+))?");
        decimal metres=decimal.Parse(digits.Value,CultureInfo.InvariantCulture),step=Step(digits.Groups["d"].Length);
        if(metreText.StartsWith('-')) metres=-metres;
        if(!digits.Groups["d"].Success) {metres/=1000;step/=1000;}
        decimal foot=feetText.Contains('"')?1m/48:Regex.Match(feetText,@"\.(\d+)") is {Success:true} f?Step(f.Groups[1].Length):1m/24;
        if(Math.Abs(feet*.3048m-metres)>step+foot*.3048m) return false;
        // Feet are kept: the app works in feet, and dimensions beside the level are compared in the same unit.
        int end=m.Groups["after"].Success?m.Groups["after"].Index:line.Length;
        one=Normal(line[..m.Groups["a"].Index]+" "+feetText+" "+line[end..]);
        return true;
    }
    static bool Imperial(string s)=>s.Contains('\'') || s.EndsWith("FT",StringComparison.Ordinal);
    static decimal Step(int decimals){decimal s=1;for(int i=0;i<decimals;i++) s/=10;return s;}

    static HeightNote? Parse(int page,string line,string sheet,string raw)
    {
        var m=LabelFirst.Match(line);
        string? storey=null,prefixRoom=null,before=null;
        if(!m.Success) m=LabelPrefixed.Match(line);
        if(m.Success && m.Groups["prefix"].Success)
        {
            // Words before a label without a room size: a storey name before a ceiling, plate or wall
            // note is its level ("MAIN CEILING 983'-5\"", "T.O. MAIN TOP PLATE"); other words are a room
            // name, accepted only before a ceiling note ("P2 CH: 8'-4\"").
            var prefix=m.Groups["prefix"].Value.Trim();
            var k=SurfaceOf(m.Groups["label"].Value);
            if(Storey.IsMatch(prefix) && k is "Ceiling" or "Bulkhead" or "Acoustic" or "Plate" or "Top" or "Wall") storey=Storey.Match(prefix).Groups["s"].Value;
            else if(k is "Ceiling" or "Bulkhead" or "Acoustic" && !Regex.IsMatch(prefix,@"\b(?:MIN|MINIMUM|MAX|MAXIMUM|NOT|NO|SEE|REFER|TYP|ALL)\b"))
            {
                // Words that only say how it is built are no room (U/S GB CEILING); the material right before the label is the ceiling's.
                if(!CeilingNotes.Construction(prefix)) prefixRoom=prefix;
                before=prefix;
            }
            else m=Match.Empty;
        }
        if(!m.Success) m=ValueFirst.Match(line);
        if(m.Success)
        {
            var label=m.Groups["label"].Value;
            var kind=SurfaceOf(label);
            if(kind=="Ceiling" && m.Groups["qual"].Success && Regex.IsMatch(m.Groups["qual"].Value,@"\b(?:ACT|ACOUSTIC(?:AL)?|SUSP(?:ENDED)?|T-BAR|GRID|LAY-IN)\b")) kind="Acoustic";
            // A suspended ceiling of gypsum board is drywall: only without a finish does SUSPENDED mean tile.
            if(kind=="Acoustic" && before!=null && label.StartsWith("SUSP",StringComparison.Ordinal) && !label.Contains("ACOUSTIC",StringComparison.Ordinal) && CeilingNotes.Drywall(before)) kind="Ceiling";
            var v=Value(m.Groups["value"].Value,out var unit);
            if(v is not decimal height) return null;
            // A survey level is never this far below the sea: in MFE -86.40 the dash only stands between the label and its value.
            if(height<-60 && SurveyLevel.IsMatch(line)) height=-height;
            // After a dash with a space a low level could as well be below zero, and a small number is a size (GWB - 16MM).
            if(m.Groups["dash"].Success && (kind is "Level" or "Floor"?height is >0 and <60:height<3)) return null;
            // An EL value is an elevation from the project datum, not a height above this floor.
            bool elevation=m.Groups["el"].Success && kind is not ("Level" or "Floor");
            if(elevation) unit=unit==MetresOrFeet?ElevationUnconfirmed:Elevation;
            bool mm=unit==MillimetresInferred;
            if(mm && kind is "Wall" or "Ceiling" or "Bulkhead" or "Acoustic" or "Ceiling datum" or "Board note" or "Pony wall" && height*304.8m is <1500 or >15000) return null;
            if(unit!=null && !mm && !elevation && kind is not ("Level" or "Floor" or "Structure" or "Top" or "Plate")) return null;
            // The underside of a ceiling or bulkhead above 60 ft is its elevation too (U/S CONC. CEILING - 112'-11"), never a height.
            bool under=!elevation && unit==null && height>60 && kind is "Ceiling" or "Ceiling datum" or "Bulkhead" or "Acoustic" && Regex.IsMatch(line,@"\b(?:U/S|UNDERSIDE|B/?O|BOTTOM OF)\b");
            if(under && kind=="Ceiling") kind="Ceiling datum";
            // "MAIN CEILING 983'-5\"" on an elevation or section is the ceiling's elevation, a datum like U/S OF FIN CEILING.
            if(!elevation && unit==null && kind=="Ceiling" && height>200 && storey!=null && Regex.IsMatch(label,@"^(?:CEILING|CLG|FIN(?:ISHED)? (?:CLG|CEILING))$") && Regex.IsMatch(m.Groups["value"].Value,"'")) kind="Ceiling datum";
            else if(!under && !elevation && (unit==null || mm && kind!="Top") && kind is "Wall" or "Ceiling" or "Bulkhead" or "Acoustic" or "Ceiling datum" or "Board note" or "Top" && height is <=0 or >200) return null;
            if(Math.Abs(height)>10000) return null;
            if(label is "CLEAR" or "CH" && height<6.5m) return null;
            if(kind is "Pony wall" or "Foundation wall" && height is <=0 or >20) return null;
            if(kind=="Level" && unit==null && !Regex.IsMatch(m.Groups["value"].Value,"'|MM|M|FT")) return null;
            if(m.Groups["aff"].Success || m.Groups["tail"].Value.StartsWith("ABOVE"))
            {
                if(kind is "Top" or "Structure" or "Floor") kind+=" AFF";
            }
            var room=m.Groups["room"].Success?m.Groups["room"].Value.Trim():prefixRoom;
            if(room!=null && Regex.IsMatch(room,@"\d'|\d\s*X\s*\d")) return null;
            // Code minimums and maximums are limits, not heights, wherever the word stands (PROVIDE MIN. 7'-0" CLG).
            if(room!=null && (Regex.IsMatch(room,@"^(?:MIN|MINIMUM|MAX|MAXIMUM)\b") || kind is "Ceiling" or "Ceiling datum" or "Bulkhead" or "Acoustic" && CeilingNotes.Limits(room,label,mm))) return null;
            if(room is "EXISTING" or "EXIST" or "EX" or "NEW" or "APPROX" or "APPROXIMATELY" || room!=null && kind is "Ceiling" or "Ceiling datum" or "Bulkhead" or "Acoustic" && CeilingNotes.Construction(room)) room=null;
            // The storey named between value and label (9'-0" MAIN FLOOR CEILING); a storey before any other word is no height note.
            if(m.Groups["of"].Success)
            {
                if(kind is not ("Ceiling" or "Plate" or "Bulkhead" or "Acoustic")) return null;
                storey=m.Groups["of"].Value;
            }
            // ACT CEILING HEIGHT 9'-0": the tile named in front makes it an acoustic ceiling.
            if(kind=="Ceiling" && CeilingNotes.Acoustic(before??m.Groups["room"].Value)) kind="Acoustic";
            string? level=kind=="Level"?label:storey;
            // VAULTED CEILING 12'-0": one printed height does not make a sloped ceiling flat. It stays a flag, with the height in it.
            if(kind=="Ceiling" && !elevation && room!=null && CeilingNotes.Sloped(room,out var flat))
                return new(page,"Vault",height,raw,sheet){Room=flat,Level=level,Unit=unit,Approximate=m.Groups["tol"].Success};
            bool general=m.Groups["tail"].Value is "TYP" or "TYPICAL" or "UNO" or "U N O" or "UNLESS NOTED OTHERWISE";
            var tag=TagCode.Match(line) is {Success:true} t && unit==MillimetresInferred?t.Groups["code"].Value:null;
            return new(page,kind,height,raw,sheet){Room=room,Level=level,General=general,Unit=unit,Tag=tag,Approximate=m.Groups["tol"].Success,Datum=under,
                Finish=kind=="Ceiling" && before!=null?CeilingNotes.Other(before,true):null};
        }
        // Any other finish tag with a millimetre height: its meaning can only come from the legend.
        if(Regex.Match(line,@"^(?<code>[A-Z]{2,5}-\d{1,2}[A-Z]?)\s*@?\s*(?<v>\d{4})$") is {Success:true} finish && int.Parse(finish.Groups["v"].Value) is >=1500 and <=15000)
            return new(page,"Finish tag",int.Parse(finish.Groups["v"].Value)/304.8m,raw,sheet){Unit=MillimetresInferred,Tag=finish.Groups["code"].Value};
        if(Regex.IsMatch(line,@"\bOPEN TO BELOW\b") && line.Length<=40)
            return new(page,"Open to below",0,raw,sheet);
        if(Regex.IsMatch(line,@"^(?:[A-Z]+ VOID|(?:[A-Z]+ )?VOID (?:TO|OVER) [A-Z].*|(?:[A-Z]+ )?VOID BELOW)$") && line.Length<=40)
            return new(page,"Open to below",0,raw,sheet);
        if(Regex.IsMatch(line,@"\bOPEN TO ABOVE\b|^VOID ABOVE$") && line.Length<=40)
            return new(page,"Open to above",0,raw,sheet);
        bool ceiling=CeilingWords.IsMatch(line);
        // "6:12 SLOPE" with nothing else on the line is a roof pitch; 1:12 and flatter are ramps and drainage.
        if(RoofPitch.Match(line) is {Success:true} rp && decimal.Parse(rp.Groups["r"].Value,CultureInfo.InvariantCulture) is >=2 and <=24 and var over)
            return new(page,"Roof slope",0,raw,sheet){Rise=over};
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
        if(Regex.IsMatch(line,@"\b(?:VAULTED|CATHEDRAL|SLOPED|SLOPE|SLOPING|SCISSOR) (?:CLG|CEILING)\b") && line.Length<=60 || CeilingNotes.SlopedAlone(line))
            return new(page,"Vault",0,raw,sheet);
        // C.H. VARIES: whatever other height is printed in the room, it is not the height of the whole ceiling.
        if(Regex.IsMatch(line,@"^(?:C ?H|CLG(?: HT| HEIGHT)?|CEILING(?: HT| HEIGHT)?)[ .:]*VARIES$")) return new(page,"Ceiling varies",0,raw,sheet);
        // ACT CLG with no height still says that this ceiling is not drywall.
        if(CeilingNotes.AcousticAlone(line)) return new(page,"Acoustic",0,raw,sheet);
        return null;
    }

    const string Ratio=@"(?<r>\d{1,2}(?:\.\d{1,2})?)""?\s?[:/]\s?12""?";
    static readonly Regex RoofPitch=new(@"^(?:(?:SLOPE|PITCH)\s*:?\s*"+Ratio+"|"+Ratio+@"\s(?:SLOPE|PITCH))$",RegexOptions.NonBacktracking);
    static readonly Regex BarePitch=new("^"+Ratio+"$",RegexOptions.NonBacktracking);
    static readonly Regex RoofWord=new(@"\bROOF(?:ING|S)?\b",RegexOptions.NonBacktracking);
    static readonly Regex RoofSheet=new(@"\b(?:ELEVATIONS?|SECTIONS?|ROOF PLAN)\b",RegexOptions.NonBacktracking);
    static readonly Regex Several=new(@"(?<=[""'])\s+(?=(?:"+string.Join("|",Labels.SelectMany(x=>Alternatives(x.Pattern)).Where(x=>x.Length>2))+@")\b)",RegexOptions.None,TimeSpan.FromMilliseconds(Runaway));
    static readonly Regex LabelOnly=new("^"+Labelled+Qualifier+@"\s*(?:EL(?:EV)?)?\s*[@:=]?$",RegexOptions.NonBacktracking);
    static readonly Regex ValueOnly=new(@"^(?:EL(?:EV)?\s*[:=]?\s*)?"+Number+@"\s*(?:AFF)?$",RegexOptions.NonBacktracking);
    static readonly Regex OtherHeight=new(@"^[^0-9]*\b(?:HT|HEIGHT|HEAD|SILL)(?: TYP)?$",RegexOptions.NonBacktracking);
    internal static List<TextPiece> HeightWords(IReadOnlyList<TextPiece> pieces)=>pieces.Where(p=>p.Text.Length<=40 && p.W>0 && OtherHeight.IsMatch(Normal(p.Text))).ToList();
    // The value stands between the label and other words for a height (U/S CLG, EL.2550, INTERIOR WALL HT),
    // about as close to those: it may well be theirs. Words in brackets (DOOR SILL) are a remark on the level above them,
    // and notes in much smaller lettering belong to something else.
    internal static bool Contested(TextPiece label,TextPiece value,List<TextPiece> words,IReadOnlyList<TextPiece> pieces)
    {
        double off=value.At.Y-label.At.Y;
        if(Math.Abs(off)<=.8*Math.Max(label.Size,value.Size)) return false;
        var other=words.FirstOrDefault(o=>!ReferenceEquals(o,label) && Math.Abs(o.Size-label.Size)<=.35*label.Size && (o.At.Y-value.At.Y)*off>0
            && Math.Abs(o.At.Y-value.At.Y)<=1.25*Math.Abs(off) && Math.Abs(o.At.X-value.At.X)<=(o.W+value.W)/2);
        if(other==null) return false;
        // The next text of the column on the far side (away from the value) or the near side.
        TextPiece? Next(TextPiece from,double way,bool number)=>pieces.FirstOrDefault(p=>(p.At.Y-from.At.Y)*way>0 && Math.Abs(p.At.Y-from.At.Y) is var d && d>.3*from.Size && d<=1.25*Math.Abs(off)
            && Math.Abs(p.At.X-from.At.X)<=(p.W+from.W)/2 && AnyValue.IsMatch(Normal(p.Text))==number);
        // CLG HT, 9'-0", WALL HT, 8'-0": the other words have a value of their own, and the column starts with a label.
        if(Next(other,off,true)==null) return true;
        for(var at=label;;)
        {
            if(Next(at,-off,true) is not {} before) return false;
            if(Next(before,-off,false) is not {} above) return true;
            at=above;
        }
    }
    // Clearly lettered along the page, or clearly turned on its side. A text without a size is neither.
    static bool Upright(TextPiece p,bool turned=false)=>p.W>0 && p.H>0 && (turned?p.H>1.2*p.W && p.Text.Trim().Length>2:p.W>1.2*p.H);
    static readonly Regex AnyValue=new(@"^(?:EL(?:EV)?\s*[:=]?\s*)?[^A-Z]*[0-9][^A-Z]*(?:MM|M|FT)?\s*(?:AFF)?$",RegexOptions.NonBacktracking);
    // Pairs a label-only piece with the nearest value-only piece within three
    // character heights. Each value joins one label. Unpaired pieces pass through.
    public static List<TextPiece> Pair(IReadOnlyList<TextPiece> pieces)
    {
        var labels=new List<int>();var values=new List<int>();
        for(int i=0;i<pieces.Count;i++)
        {
            var s=Normal(pieces[i].Text);
            TwoUnits(s,out s);
            // CLEAR alone says nothing about height: beside a dimension it is as often the width of a door or a passage.
            if(LabelOnly.Match(s) is {Success:true} lm && lm.Groups["label"].Value!="CLEAR" && SurfaceOf(lm.Groups["label"].Value)!="Board note") labels.Add(i);
            else if(ValueOnly.IsMatch(s) && (s.Contains('\'') || Regex.IsMatch(s,@"\.\d{2,3}$|MM$|M$|FT$|^\d{1,3} \d{3}$|^\d{4,6}$"))) values.Add(i);
        }
        var others=HeightWords(pieces);
        var used=new HashSet<int>();
        var merged=new Dictionary<int,TextPiece>();
        var candidates=new List<(double D,int L,int V)>();
        foreach(int l in labels) foreach(int v in values)
        {
            var a=pieces[l];var b=pieces[v];
            double size=Math.Max(a.Size,b.Size);
            if(size<=0) continue;
            // CH beside a dimension that is lettered up the page: a label and its value are lettered the same way.
            if(Upright(a) && Upright(b,turned:true) || Upright(b) && Upright(a,turned:true)) continue;
            double d=a.At.Distance(b.At);
            double halfWidths=(a.Text.Length+b.Text.Length)*size*.35;
            // Values usually sit beside or below their label: a value above it scores a little further away.
            double score=d+(b.At.Y<a.At.Y-.3*size?.5*size:0);
            if(d>3*size+halfWidths || Math.Abs(a.At.Y-b.At.Y)>3*size) continue;
            if(Contested(a,b,others,pieces)) continue;
            candidates.Add((score,l,v));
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

    static readonly Regex FeetAlone=new(@"^[+-]?\d{1,3}'$",RegexOptions.NonBacktracking);
    static readonly Regex InchesAlone=new(@"^- ?\d{1,2}(?: \d{1,2}/\d{1,2})?""$",RegexOptions.NonBacktracking);
    // Feet and inches printed as two texts on one row (10' then - 3") are one value: without this a level
    // marker would be read as whole feet.
    public static List<TextPiece> JoinFeet(IReadOnlyList<TextPiece> pieces)
    {
        var inches=Enumerable.Range(0,pieces.Count).Where(j=>pieces[j].W>0 && pieces[j].Text.AsSpan().TrimStart() is {Length:>1} raw && raw[0] is '-' or '\u2013' or '\u2014' && InchesAlone.IsMatch(Normal(pieces[j].Text))).ToList();
        if(inches.Count==0) return pieces.ToList();
        var result=pieces.ToList();var used=new HashSet<int>();
        for(int i=0;i<pieces.Count;i++)
        {
            var a=pieces[i];
            if(a.Size<=0 || a.W<=0 || !FeetAlone.IsMatch(Normal(a.Text))) continue;
            var next=inches.Where(j=>!used.Contains(j) && Math.Abs(pieces[j].At.Y-a.At.Y)<=.6*a.Size
                && pieces[j].At.X-pieces[j].W/2-(a.At.X+a.W/2) is var gap && gap>-.5*a.Size && gap<=1.5*a.Size).ToList();
            if(next.Count!=1) continue;
            var b=pieces[next[0]];used.Add(next[0]);
            double left=a.At.X-a.W/2,right=b.At.X+b.W/2;
            result[i]=a with {Text=a.Text.Trim()+" "+b.Text.Trim(),At=new((left+right)/2,a.At.Y),W=right-left};
        }
        return result.Where((_,k)=>!used.Contains(k)).ToList();
    }

    static readonly Regex OpenInches=new(@"\d'\s*-?\s*\d{1,2}$",RegexOptions.NonBacktracking);
    static readonly Regex InlineFraction=new(@"^(?<n>\d{1,2})\s*/\s*(?<d>\d{1,2})\s*""?$",RegexOptions.NonBacktracking);
    static readonly Regex Digits=new(@"^(?<v>\d{1,2})\s*""?$",RegexOptions.NonBacktracking);
    static bool Denominator(int d)=>d is 2 or 4 or 8 or 16 or 32 or 64;
    // A fraction printed as its own smaller text beside the inches (19'-1 then 1/2"),
    // or stacked as a numerator over a denominator, is joined back so 19'-1 1/2" is not
    // read as 19'-1". Only pieces just right of an open inch value, no larger than it, are used.
    public static List<TextPiece> JoinFractions(IReadOnlyList<TextPiece> pieces)
    {
        var result=pieces.ToList();
        var consumed=new HashSet<int>();
        for(int i=0;i<pieces.Count;i++)
        {
            var a=pieces[i];
            var text=a.Text.Trim();
            if(a.Size<=0 || consumed.Contains(i) || !OpenInches.IsMatch(text)) continue;
            double right=a.At.X+text.Length*a.Size*.3;
            bool Near(int j)=>j!=i && !consumed.Contains(j) && pieces[j].Size>0 && pieces[j].Size<=a.Size*1.05 && pieces[j].At.X>a.At.X
                && pieces[j].At.X-right<=1.5*a.Size && Math.Abs(pieces[j].At.Y-a.At.Y)<=.8*a.Size;
            string? joined=null;var take=new List<int>();
            var inline=Enumerable.Range(0,pieces.Count).Where(j=>Near(j) && InlineFraction.Match(pieces[j].Text.Trim()) is {Success:true} m
                && Denominator(int.Parse(m.Groups["d"].Value)) && int.Parse(m.Groups["n"].Value) is var n && n>0 && n<int.Parse(m.Groups["d"].Value)).ToList();
            if(inline.Count==1)
            {
                var m=InlineFraction.Match(pieces[inline[0]].Text.Trim());
                joined=$"{m.Groups["n"].Value}/{m.Groups["d"].Value}";take.Add(inline[0]);
            }
            else if(inline.Count==0)
            {
                var small=Enumerable.Range(0,pieces.Count).Where(j=>Near(j) && pieces[j].Size<a.Size*.85 && Digits.IsMatch(pieces[j].Text.Trim())).ToList();
                if(small.Count==2)
                {
                    int top=pieces[small[0]].At.Y<=pieces[small[1]].At.Y?small[0]:small[1];
                    int bottom=top==small[0]?small[1]:small[0];
                    int n=int.Parse(Digits.Match(pieces[top].Text.Trim()).Groups["v"].Value),d=int.Parse(Digits.Match(pieces[bottom].Text.Trim()).Groups["v"].Value);
                    if(pieces[bottom].At.Y-pieces[top].At.Y>=.3*pieces[top].Size && Math.Abs(pieces[top].At.X-pieces[bottom].At.X)<=a.Size && Denominator(d) && n>0 && n<d)
                    {joined=$"{n}/{d}";take.AddRange(small);}
                }
            }
            if(joined==null) continue;
            result[i]=a with {Text=text+" "+joined+"\""};
            consumed.UnionWith(take);
        }
        return result.Where((_,k)=>!consumed.Contains(k)).ToList();
    }

    // Finish tags such as GWB-1 or ACT-1 printed with a height in millimetres.
    static readonly Regex TagCode=new(@"^(?<code>[A-Z]{2,5}-\d{1,2}[A-Z]?)\b",RegexOptions.NonBacktracking);
    static readonly Regex TagPairs=new(@"^(?:[A-Z]{2,5}-\d{1,2}[A-Z]?\s*@?\s*\d{4}\s*)+$",RegexOptions.NonBacktracking);
    static readonly Regex TagPair=new(@"[A-Z]{2,5}-\d{1,2}[A-Z]?\s*@?\s*\d{4}",RegexOptions.NonBacktracking);
    static readonly Regex CodeAlone=new(@"^[A-Z]{2,5}-\d{1,2}[A-Z]?$",RegexOptions.NonBacktracking);
    // A tag legend: a code printed alone with its description next to it. The nearest
    // descriptive text within eight character heights is taken; codes defined twice with
    // different words are dropped. Meanings are never carried from one drawing set to another.
    public static Dictionary<string,string> Legend(IReadOnlyList<TextPiece> pieces)
    {
        var found=new Dictionary<string,HashSet<string>>();
        for(int i=0;i<pieces.Count;i++)
        {
            var code=Normal(pieces[i].Text);
            if(!CodeAlone.IsMatch(code) || pieces[i].Size<=0) continue;
            var a=pieces[i];
            // Same row to the right first (legend tables), otherwise the nearest text close by.
            var near=Enumerable.Range(0,pieces.Count).Where(j=>j!=i)
                .Select(j=>(j,d:pieces[j].At.Distance(a.At),row:Math.Abs(pieces[j].At.Y-a.At.Y)<=.6*a.Size && pieces[j].At.X>a.At.X,t:Normal(pieces[j].Text)))
                .Where(x=>x.t.Length>=6 && Regex.IsMatch(x.t,"[A-Z]{4}") && !TagCode.IsMatch(x.t) && !CodeAlone.IsMatch(x.t)).ToList();
            var best=near.Where(x=>x.row && x.d<=30*a.Size).OrderBy(x=>x.d).ThenBy(x=>x.t,StringComparer.Ordinal).FirstOrDefault();
            if(best.t==null) best=near.Where(x=>x.d<=8*a.Size).OrderBy(x=>x.d).ThenBy(x=>x.t,StringComparer.Ordinal).FirstOrDefault();
            if(best.t==null) continue;
            if(!found.TryGetValue(code,out var set)) found[code]=set=[];
            set.Add(best.t);
        }
        return found.Where(x=>x.Value.Count==1).ToDictionary(x=>x.Key,x=>x.Value.Single());
    }
    public static string Material(string description)
    {
        // Gypsum board with acoustic insulation or sealant behind it is still gypsum board.
        var d=Regex.Replace(Normal(description),@"\bACOUSTIC(?:AL)? (?:INSULATION|BATTS?|SEALANT|SEAL|CAULKING|BLANKET|BACKING|SEPARATION)\b"," ");
        if(Regex.IsMatch(d,@"\b(?:ACOUSTIC(?:AL)?|T-BAR|TBAR|LAY-IN|ACT|CEILING TILES?|MINERAL FIBRE|MINERAL FIBER|SUSPENDED TILE)\b")) return "Acoustic";
        if(Regex.IsMatch(d,@"\b(?:GYPSUM|GWB|GYP|DRYWALL|PLASTERBOARD|GB)\b")) return "Gypsum";
        return "Other";
    }
    // Gives each tagged note the meaning its own drawing set defines. Without a legend
    // entry the note keeps its abbreviation-based surface but is marked so it is never applied.
    public static HeightNote Meaning(HeightNote n,IReadOnlyDictionary<string,string>? page,IReadOnlyDictionary<string,string> set)
    {
        if(n.Tag is not string code) return n;
        string? text=page!=null && page.TryGetValue(code,out var p)?p:set.TryGetValue(code,out var s)?s:null;
        // A height printed as a ceiling's stays one without the meaning of the code over it: its finish is not known.
        if(text==null) return n.Surface=="Ceiling" && n.Finish==CeilingNotes.NotKnown?n with {Tag=null}:n with {Unit=(n.Unit??"")+NoLegend};
        return Material(text) switch
        {
            "Gypsum"=>n with {Surface="Ceiling",Legend=text,Finish=null},
            "Acoustic"=>n with {Surface="Acoustic",Legend=text,Finish=null},
            _=>n with {Surface="Other finish",Legend=text,Finish=null}
        };
    }
    public const string NoLegend="; tag not in legend";

    // Caller explicitly selects applicable evidence for one scope and surface.
    public static string Status(IEnumerable<HeightNote> notes)
    {
        var a=notes.Distinct().ToArray();
        if(a.Length==0) return "Missing";
        if(a.Any(x=>x.Surface!=a[0].Surface)) return "Different surfaces";
        if(a.Max(x=>x.Feet)-a.Min(x=>x.Feet)>.001m) return "Conflict";
        // The same limits as Auto heights: uncertain notes alone are Low, and only exact printed notes confirm one another.
        if(a.All(Uncertain)) return "Low confidence";
        return a.Where(Confirms).Select(x=>x.Page).Distinct().Count()>1?"High confidence":"Medium confidence";
    }
    // Read by text recognition, for a ceiling not known to be drywall, worked out from two elevations, with an arrow to another place,
    // or lower than a whole room usually is.
    public static bool Uncertain(HeightNote n)=>OcrText.Unconfirmed(n) || n.Finish!=null || n.From!=null || n.Pointed || CeilingNotes.Low(n);
    // Only a note read from printed text, without a tolerance (+/-), can confirm another sheet, and only one for a drywall ceiling
    // or a wall: the height of a ceiling of another or unknown finish says nothing about drywall.
    public static bool Confirms(HeightNote n)=>n.Method is not (OcrText.Method or OcrText.Suggested) && !n.Approximate && n.Finish==null && !n.Pointed;

    // Storey intervals between consecutive level or floor elevations printed on one page. Unconfirmed OCR suggestions take no part.
    public static IEnumerable<(string From,string To,decimal Feet,int Page)> Intervals(IEnumerable<HeightNote> notes)=>
        notes.Where(n=>n.Surface is "Level" or "Floor" && !n.General && n.Method!=OcrText.Suggested).GroupBy(n=>n.Page).SelectMany(g=>
        {
            var levels=g.GroupBy(n=>Normal(n.Level??Regex.Replace(Normal(n.Line),@"[-+]?\d.*$","").Trim()))
                .Select(x=>(Name:x.Key,Feet:x.First().Feet)).Where(x=>x.Name.Length>0)
                .GroupBy(x=>x.Feet).Select(x=>x.First()).OrderBy(x=>x.Feet).ToArray();
            return levels.Zip(levels.Skip(1),(a,b)=>(a.Name,b.Name,decimal.Round(b.Feet-a.Feet,4),g.Key));
        });
}
