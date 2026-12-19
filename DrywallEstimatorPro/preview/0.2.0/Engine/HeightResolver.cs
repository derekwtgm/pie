namespace Drywall;

public static class HeightStatus
{
    public const string Confirmed="Confirmed", High="High confidence", Medium="Medium confidence",
        Low="Low confidence", Conflict="Conflict", Missing="Missing";
    public static readonly string[] All=[Confirmed,High,Medium,Low,Conflict,Missing];
}

// A proposed height for one trace. Feet is the wall height or ceiling level;
// Rise applies to ceilings only. Sources are the notes behind the value.
public record HeightProposal(Guid Trace,string Status,decimal? Feet,decimal? Rise,string Method,HeightNote[] Sources,string Explanation)
{
    public bool Applicable => Feet!=null && Status is HeightStatus.High or HeightStatus.Medium or HeightStatus.Low;
    public string Source()=>$"{Status} • {Method} • "+string.Join(" / ",Sources.Select(x=>x.ToString()));
}

public static class HeightResolver
{
    const decimal Same=1m/192;   // one sixteenth of an inch, in feet
    const double Touch=6;        // page units: a wall lies on a room outline

    public static bool Inside(Pt p,IReadOnlyList<Pt> polygon)
    {
        bool inside=false;
        for(int i=0,j=polygon.Count-1;i<polygon.Count;j=i++)
        {
            var a=polygon[i];var b=polygon[j];
            if((a.Y>p.Y)!=(b.Y>p.Y) && p.X<(b.X-a.X)*(p.Y-a.Y)/(b.Y-a.Y)+a.X) inside=!inside;
        }
        return inside;
    }
    static double ToSegment(Pt p,Pt a,Pt b)
    {
        double dx=b.X-a.X,dy=b.Y-a.Y,l=dx*dx+dy*dy;
        double t=l==0?0:Math.Clamp(((p.X-a.X)*dx+(p.Y-a.Y)*dy)/l,0,1);
        return p.Distance(new(a.X+t*dx,a.Y+t*dy));
    }
    static bool OnOutline(Pt p,IReadOnlyList<Pt> polygon)
    {
        for(int i=0;i<polygon.Count;i++)
            if(ToSegment(p,polygon[i],polygon[(i+1)%polygon.Count])<=Touch) return true;
        return false;
    }
    static bool Closed(Trace t)=>!t.Ceiling && t.Points.Length>=4 && t.Points[0].Distance(t.Points[^1])<=Touch;

    // Rooms that bound a trace on its own page: its own outline, a closed wall
    // run, or a ceiling whose outline carries every wall point.
    public static List<Pt[]> Rooms(Trace t,IEnumerable<Trace> page)
    {
        var rooms=new List<Pt[]>();
        if(t.Ceiling){rooms.Add(t.Points);return rooms;}
        if(Closed(t)) rooms.Add(t.Points);
        foreach(var other in page)
        {
            if(other.Id==t.Id) continue;
            var outline=other.Ceiling?other.Points:Closed(other)?other.Points:null;
            if(outline==null) continue;
            if(t.Points.All(p=>OnOutline(p,outline))) rooms.Add(outline);
        }
        return rooms;
    }

    // Evidence that may apply to the trace: positioned notes inside one of its
    // rooms, room-name matches on the same storey, and typical notes on its own page.
    public static List<(HeightNote Note,string Why)> Evidence(Trace t,IEnumerable<Trace> traces,IReadOnlyList<HeightNote> notes,Func<int,string?> level)
    {
        var page=traces.Where(x=>x.Page==t.Page).ToList();
        var rooms=Rooms(t,page);
        string? storey=level(t.Page);
        var result=new List<(HeightNote,string)>();
        foreach(var n in notes)
        {
            if(n.Surface is "Level" or "Floor" or "Floor AFF" or "Board note" or "Roof slope") continue;
            if(n.Page==t.Page && n.At is Pt at && rooms.Any(r=>Inside(at,r))) {result.Add((n,"inside the room"));continue;}
            if(n.Room!=null && t.ScannedRoom!=null && storey!=null && n.Level==storey &&
               t.ScannedRoom.Split(" / ").Any(r=>Vertical.Normal(r)==Vertical.Normal(n.Room))) {result.Add((n,$"room name {n.Room} on {storey}"));continue;}
            if(n.General && n.Page==t.Page) result.Add((n,"typical note on this page"));
        }
        return result;
    }

    public static HeightProposal Propose(Trace t,IEnumerable<Trace> traces,IReadOnlyList<HeightNote> notes,Func<int,string?> level)
    {
        if(t.Locked) return new(t.Id,HeightStatus.Confirmed,t.Ceiling?t.CeilingLevel:t.Height,t.Ceiling?t.RisePer12:null,"Contractor confirmed",[],"Locked. Automatic heights never change this measurement.");
        var found=Evidence(t,traces,notes,level);
        var direct=new List<(HeightNote Note,string Why)>();
        var inferred=new List<(HeightNote Note,string Why)>();
        var warnings=new List<string>();
        decimal? rise=null;
        foreach(var (n,why) in found)
        {
            switch(n.Surface)
            {
                case "Acoustic":
                    warnings.Add($"Acoustic ceiling noted ({n.Line}). Not drywall and not a wall height.");
                    break;
                case "Open to below":
                    warnings.Add("Open to below. Exclude the void from ceiling area.");
                    break;
                case "Vault":
                    warnings.Add($"Vaulted or sloped ceiling noted ({n.Line}). Enter slope and ridge.");
                    break;
                case "Slope" when t.Ceiling:
                    if(rise!=null && rise!=n.Rise) warnings.Add("Different slopes noted.");
                    rise??=n.Rise;
                    break;
                case "Bulkhead":
                    warnings.Add($"Bulkhead at {n.Feet:0.###} ft ({n.Line}). Trace it separately.");
                    break;
                case "Ceiling" or "Ceiling datum" when t.Ceiling:
                    direct.Add((n,why));break;
                case "Wall" or "Top" or "Top AFF" when !t.Ceiling:
                    direct.Add((n,why));break;
                case "Ceiling" or "Ceiling datum" when !t.Ceiling:
                    inferred.Add((n,why+" • wall assumed to stop at the drywall ceiling"));break;
                case "Plate" or "Structure" or "Structure AFF" when !t.Ceiling && n.Unit==null && n.Feet<=40:
                    inferred.Add((n,why+$" • {n.Surface.ToLowerInvariant()} level, verify finished ceiling below it"));break;
            }
        }
        string notesText=warnings.Count==0?"":" "+string.Join(" ",warnings.Distinct());
        var used=direct.Count>0?direct:inferred;
        if(used.Count==0)
            return new(t.Id,HeightStatus.Missing,null,rise,"No applicable height",[],"No drawing note applies to this measurement. Enter the height from the drawings."+notesText);
        // Local notes outrank typical notes when both exist.
        var local=used.Where(x=>!x.Note.General).ToList();
        if(local.Count>0 && local.Count<used.Count){notesText+=" A typical note was overridden by a room-specific note.";used=local;}
        var values=used.Select(x=>x.Note.Feet).Distinct().OrderBy(x=>x).ToArray();
        var sources=used.Select(x=>x.Note).Distinct().ToArray();
        if(values[^1]-values[0]>Same)
            return new(t.Id,HeightStatus.Conflict,null,rise,"Conflicting notes",sources,
                "Notes disagree: "+string.Join(", ",used.Select(x=>$"{x.Note.Feet:0.###} ft on p{x.Note.Page} ({x.Why})"))+". Confirm which applies."+notesText);
        string status=direct.Count==0?HeightStatus.Low:
            used.All(x=>x.Note.General)?HeightStatus.Low:
            sources.Select(x=>x.Page).Distinct().Count()>1?HeightStatus.High:HeightStatus.Medium;
        string method=direct.Count==0?"Inferred":used.All(x=>x.Note.General)?"Typical note":"Direct note";
        return new(t.Id,status,values[0],rise,method,sources,string.Join("; ",used.Select(x=>x.Why).Distinct())+"."+notesText);
    }

    public static List<HeightProposal> ProposeAll(Project job,IReadOnlyList<HeightNote> notes,Func<int,string?> level)=>
        job.Traces.Where(t=>t.ArcThrough==null||!t.Ceiling).Select(t=>Propose(t,job.Traces,notes,level)).ToList();

    // Records unresolved results without changing any height: a conflict marks
    // any unlocked trace; missing marks only traces that have no height source yet.
    public static Project Mark(Project job,IEnumerable<HeightProposal> all)
    {
        var map=all.Where(p=>p.Status is HeightStatus.Conflict or HeightStatus.Missing).ToDictionary(p=>p.Trace);
        return job with {Traces=job.Traces.Select(t=>
            t.Locked || !map.TryGetValue(t.Id,out var p) ? t :
            p.Status==HeightStatus.Conflict ? t with {HeightStatus=HeightStatus.Conflict} :
            t.HeightSource==null ? t with {HeightStatus=HeightStatus.Missing} : t).ToArray()};
    }

    // Applies chosen proposals. Locked traces, profiled walls and unresolved
    // proposals are never changed. Every applied height records its status and sources.
    public static Project Apply(Project job,IEnumerable<HeightProposal> chosen,List<string>? skipped=null)
    {
        var map=chosen.Where(p=>p.Applicable).ToDictionary(p=>p.Trace);
        var numbers=job.Traces.GroupBy(t=>t.Page).SelectMany(g=>g.Select((t,i)=>(t.Id,N:$"p{t.Page} #{i+1}"))).ToDictionary(x=>x.Id,x=>x.N);
        var traces=job.Traces.Select(t=>
        {
            if(!map.TryGetValue(t.Id,out var p)) return t;
            if(t.Locked){skipped?.Add(numbers[t.Id]+" is locked.");return t;}
            if(!t.Ceiling && t.Tops!=null){skipped?.Add(numbers[t.Id]+" has a variable profile. Edit its vertex heights.");return t;}
            var changed=t.Ceiling
                ? t with {CeilingLevel=p.Feet,RisePer12=p.Rise??t.RisePer12,HeightSource=p.Source(),HeightStatus=p.Status,Reviewed=false}
                : t with {Height=p.Feet!.Value,HeightSource=p.Source(),HeightStatus=p.Status,Reviewed=false};
            try{changed.Quantify(job.Scales[t.Page]);return changed;}
            catch(ArgumentException e){skipped?.Add($"{numbers[t.Id]}: {e.Message}");return t;}
        }).ToArray();
        var result=job with {Traces=traces};
        result.Calculate();
        return result;
    }
}
