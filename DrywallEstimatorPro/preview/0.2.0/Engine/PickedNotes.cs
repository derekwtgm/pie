namespace Drywall;

// What the Heights window decides from the notes a contractor picks or the number typed there, and
// what it saves. The window itself only shows the answer, so the rules can be checked without it.
public static class PickedNotes
{
    public const string Direct="Direct", TopMinusFloor="Top minus floor • verify common datum and full coverage";

    // Why a ceiling, wall or plate reading is never used as a height by itself; null when it may be.
    public static string? Refused(HeightNote n)=>
        n.Datum || Vertical.IsElevation(n)?"an elevation from the project datum, not a height above this floor":
        n.Point is string point?point+", not the height of a flat ceiling":
        n.Unit?.Contains(Vertical.NoLegend,StringComparison.Ordinal)==true?"tag not in legend":
        n.Unit is null or Vertical.MetricDrawing or Vertical.MetresMetric or Vertical.FeetImperial?null:
        n.Unit=="m assumed" && n.From==null?"a bare number with three decimals, taken as an elevation in metres":
        "unit not printed and the drawing set does not settle it";

    // Feet is null when the picked notes give no height; Message then says why.
    public record Choice(decimal? Feet,string Status,string Method,string Message)
    {
        public string Source(IEnumerable<HeightNote> notes)=>Method+" • "+string.Join(" / ",notes.Select(x=>x.ToString()));
    }
    public static Choice Read(bool ceiling,IReadOnlyList<HeightNote> notes)
    {
        string status=Vertical.Status(notes);
        Choice None(string message)=>new(null,status,"",message);
        if(notes.Count==0) return None("");
        if(!ceiling && notes.Count==2 && notes.FirstOrDefault(x=>x.Surface=="Top") is {} top && notes.FirstOrDefault(x=>x.Surface is "Floor" or "Level") is {} floor)
            return Datums.Difference(Marked(floor),Marked(top)) is decimal between and >0
                ?new(between,HeightStatus.Low,TopMinusFloor,HeightStatus.Low+" • "+TopMinusFloor)
                :None("Not used: the two notes must be on the same sheet and in the same unit system, with the top of wall above the floor. Enter the height by hand.");
        if(notes.Any(x=>!Fits(ceiling,x)))
            return None(ceiling?"Only ceiling heights can be picked for a ceiling. Enter any other height by hand."
                :"Only wall heights, or one top of wall and one floor or level note, can be picked for a wall. Enter any other height by hand.");
        if(notes.FirstOrDefault(x=>Refused(x)!=null) is {} bad) return None($"Not used: {bad.Line} ({Refused(bad)}). Enter the height by hand.");
        if(status==HeightStatus.Conflict) return None("Conflict • the picked notes disagree. Pick fewer notes or enter the height by hand.");
        return new(notes[0].Feet,status,Direct,status+Doubt(notes));
    }

    // Why notes that are all uncertain are only Low.
    static string Doubt(IReadOnlyList<HeightNote> notes)=>
        !notes.All(Vertical.Uncertain)?"":
        notes.All(OcrText.Unconfirmed)?" • read by text recognition: check every digit against the drawing":
        notes.All(x=>x.From!=null)?" • worked out from two elevations: check that both are measured from the same level":
        notes.All(x=>x.Finish!=null)?" • the drawing does not say that this ceiling is drywall":
        notes.All(x=>x.Pointed)?" • a line with an arrow or a dot runs from the note to another place on the drawing: check which ceiling it means":
        notes.All(CeilingNotes.Low)?" • "+LowCeiling:
        " • none of these notes is certain by itself: check the drawing";
    // Said of a height at or under CeilingNotes.LowForRoom, here and in Auto heights.
    internal const string LowCeiling="this is low for the ceiling of a whole room and may be only a bulkhead or a lowered strip: check the drawing";
    // The kinds of notes that give a height directly, the same as in Auto heights.
    static bool Fits(bool ceiling,HeightNote n)=>ceiling?n.Surface is "Ceiling" or "Ceiling datum":n.Surface is "Wall" or "Top AFF";
    // Two levels of one sheet are both elevations, whether or not the line says EL.: the contractor who picks them checks the datum.
    static HeightNote Marked(HeightNote n)=>n.Unit==Vertical.Elevation?n with {Unit=null}:n;

    // One saved entry. Source is null for a typed height; Picked is set when Source comes from picked notes.
    public record Entry(decimal[] Feet,decimal Rise,string? Source,Choice? Picked,IReadOnlyList<HeightNote> Notes,bool Locked);
    public static Trace Save(Trace t,Entry e,string? drawing)
    {
        // Locked is confirmed; a typed height has no status; otherwise the status of the picked notes, or the measurement's own.
        string? status=e.Locked?HeightStatus.Confirmed:e.Source==null?null:e.Picked!=null?e.Picked.Status:t.HeightStatus==HeightStatus.Confirmed?null:t.HeightStatus;
        var evidence=e.Picked!=null && e.Source!=null?HeightResolver.Evidence(drawing,e.Source,status!,e.Notes):t.HeightEvidence;
        var changed=t with {HeightSource=e.Source??ByHand(t),Locked=e.Locked,HeightStatus=status,HeightEvidence=evidence};
        return t.Ceiling?changed with {CeilingLevel=e.Feet[0],RisePer12=e.Rise}:changed with {Height=e.Feet.Max(),Tops=e.Feet.Length==1?null:e.Feet};
    }
    // The same height given to another wall of the page: value, source and status, but never the lock.
    public static Trace SaveAlso(Trace other,Trace t,Entry e,string? drawing)
    {
        var open=Save(t,e with {Locked=false},drawing);
        return other with {Height=open.Height,HeightStatus=open.HeightStatus,HeightEvidence=open.HeightEvidence,
            HeightSource=open.HeightSource?.StartsWith("Manual",StringComparison.Ordinal)==true?"Manual":open.HeightSource};
    }

    // The source of a height typed by hand. Bulkhead sides, gable faces and vault planes keep the mark of the
    // tool that made them: the area split and Auto heights tell them from ordinary walls and ceilings by it.
    public static string ByHand(Trace t)=>
        t.HeightSource=="Manual bulkhead side"?t.HeightSource:
        t.Ceiling && VaultPlane(t)?"Manual vault • level changed by hand":
        !t.Ceiling && t.HeightSource?.StartsWith("Manual gable",StringComparison.Ordinal)==true?"Manual gable • changed by hand":"Manual";
    public static bool VaultPlane(Trace t)=>t.Ceiling && t.HeightSource?.StartsWith("Manual vault",StringComparison.Ordinal)==true;

    // The contractor set this height: typed it, picked its notes, or confirmed it. A conflict flagged later changes the status, not that.
    public static bool SetByHand(Trace t)=>t.HeightSource is string s && (t.HeightStatus is null or HeightStatus.Confirmed ||
        s.StartsWith("Manual",StringComparison.Ordinal) || Picked(s));
    static bool Picked(string source)=>source.StartsWith(Direct+" • ",StringComparison.Ordinal) || source.StartsWith(TopMinusFloor,StringComparison.Ordinal);
    // Rows of Auto heights that can be ticked, and those that start ticked: never one over a height set by hand, and never a ceiling
    // with both a height and a slope, because only one of the two can be true of the whole ceiling.
    public static bool CanTick(HeightProposal p,Trace t)=>p.Applicable && !t.Locked && HeightResolver.Protected(t)==null;
    public static bool StartsTicked(HeightProposal p,Trace t)=>CanTick(p,t) && !SetByHand(t) && p.Rise==null && p.Status is HeightStatus.High or HeightStatus.Medium;

    // A height taken from drawing notes that are no longer among the readings (ignored or corrected since).
    // A note still counts when it has the same value at the same place, or with the same text, on its page.
    // Raw is every reading before the contractor's corrections and unread the pages that gave no usable text this time
    // (Windows OCR missing or failed): a reading from such a page is not lost, unless it was read and then ignored.
    public static bool Unsupported(Trace t,IReadOnlyList<HeightNote> notes,IReadOnlyList<HeightNote>? raw=null,IReadOnlyCollection<int>? unread=null)
    {
        if(t.Locked || t.HeightSource is not string s || t.HeightStatus is null or HeightStatus.Confirmed || s.StartsWith("Manual",StringComparison.Ordinal)) return false;
        bool In(IReadOnlyList<HeightNote> read,SourceRef x)=>read.Any(n=>n.Page==x.Page && Math.Abs(n.Feet-x.Value)<=.002m &&
            (Vertical.Normal(n.Line)==Vertical.Normal(x.Line) || n.At is Pt a && x.At is Pt b && a.Distance(b)<3));
        // The same tag is often printed in many rooms. One in another room does not stand in for the one that was ignored or corrected here.
        bool Here(IReadOnlyList<HeightNote> read,SourceRef x)=>read.Any(n=>n.Page==x.Page && Math.Abs(n.Feet-x.Value)<=.002m && n.At is Pt a && x.At is Pt b && a.Distance(b)<3);
        bool Taken(SourceRef x)=>raw!=null && Here(raw,x) && !Here(notes,x);
        bool Found(SourceRef x)=>!Taken(x) && In(notes,x) || unread?.Contains(x.Page)==true && !In(raw??notes,x);
        var items=t.Evidence().Where(x=>x.Surface!="Slope").ToArray();
        // Without recorded readings (jobs from before 0.2.3.2) nothing can be compared, so nothing is said.
        return items.Length>0 && (s.StartsWith(TopMinusFloor,StringComparison.Ordinal)?!items.All(Found):!items.Any(Found));
    }
}
