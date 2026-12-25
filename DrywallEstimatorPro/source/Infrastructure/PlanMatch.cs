namespace Drywall;

public sealed partial class Blueprint
{
    // Where two sheets lie over one another does not change while the drawing is open. Asked again, it costs nothing.
    readonly System.Collections.Concurrent.ConcurrentDictionary<(int Plan,int Other),List<RoomLinks.Overlay>> overlays=new();

    // Heights printed on other sheets of this drawing for the measurements of a project (RoomLinks).
    // Notes are the readings Auto heights uses, with the project's corrections.
    public Dictionary<Guid,RoomLinks.Found> HeightsElsewhere(Project job,IReadOnlyList<HeightNote> notes,IReadOnlyDictionary<int,string> levels,CancellationToken cancel=default)
    {
        RoomLinks.Sheet? Sheet(int page)
        {
            cancel.ThrowIfCancellationRequested();
            if(page<1 || page>Count) return null;
            try{return Pieces(page).Lines is not {Count:>0} lines?null:new(page,lines,levels.GetValueOrDefault(page),()=>Strokes(page).Strokes);}
            catch(Exception e) when(Unreadable(e)){return null;}
        }
        List<RoomLinks.Overlay> Lay(RoomLinks.Sheet plan,RoomLinks.Sheet other)
        {
            cancel.ThrowIfCancellationRequested();
            if(overlays.TryGetValue((plan.Page,other.Page),out var known)) return known;
            try{return overlays[(plan.Page,other.Page)]=RoomLinks.Lay(plan,other);}
            // The lines of a page that cannot be read give no place to compare.
            catch(Exception e) when(Unreadable(e)){return overlays[(plan.Page,other.Page)]=[];}
        }
        return RoomLinks.Link(job.Traces,notes,Sheet,Lay,page=>job.Scales.TryGetValue(page,out var scale)?(double)scale.Factor:null);
    }
}
