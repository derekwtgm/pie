namespace Drywall;

public static class HeightStatus
{
    public const string Confirmed="Confirmed", High="High confidence", Medium="Medium confidence",
        Low="Low confidence", Ambiguous="Ambiguous", Conflict="Conflict", Missing="Missing";
    public static readonly string[] All=[Confirmed,High,Medium,Low,Ambiguous,Conflict,Missing];
    // Results that must be settled by the contractor before a customer document.
    public static bool Unresolved(string? s)=>s is Ambiguous or Conflict;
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
    internal static double ToSegment(Pt p,Pt a,Pt b)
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
    internal static double Area(IReadOnlyList<Pt> p)
    {
        double a=0;
        for(int i=0,j=p.Count-1;i<p.Count;j=i++) a+=(p[j].X+p[i].X)*(p[j].Y-p[i].Y);
        return Math.Abs(a/2);
    }

    // Measurements that automatic heights never change: bulkhead sides (their
    // height is the drop), gable and other profiled faces, and vault planes.
    public static string? Protected(Trace t)=>
        t.HeightSource=="Manual bulkhead side"?"is a bulkhead side. Edit the drop.":
        !t.Ceiling && t.Tops!=null?"has a variable profile. Edit its vertex heights.":
        t.Ceiling && t.HeightSource?.StartsWith("Manual vault")==true?"is a vault plane. To change it, delete the vault, trace the ceiling again and repeat Vault / soffit.":null;

    static List<(Pt[] Outline,bool Run)> RoomsOf(Trace t,IEnumerable<Trace> page)
    {
        var rooms=new List<(Pt[],bool)>();
        if(t.Ceiling){rooms.Add((t.Points,false));return rooms;}
        if(Closed(t)) rooms.Add((t.Points,true));
        foreach(var other in page)
        {
            if(other.Id==t.Id) continue;
            var outline=other.Ceiling?other.Points:Closed(other)?other.Points:null;
            if(outline==null) continue;
            if(t.Points.All(p=>OnOutline(p,outline))) rooms.Add((outline,!other.Ceiling));
        }
        return rooms;
    }
    // Rooms that bound a trace on its own page: its own outline, a closed wall
    // run, or a ceiling whose outline carries every wall point.
    public static List<Pt[]> Rooms(Trace t,IEnumerable<Trace> page)=>RoomsOf(t,page).Select(r=>r.Outline).ToList();

    // Evidence that may apply to the trace: positioned notes inside one of its
    // rooms, room-name matches on the same storey, and typical notes on its own page.
    public static List<(HeightNote Note,string Why)> Evidence(Trace t,IEnumerable<Trace> traces,IReadOnlyList<HeightNote> notes,Func<int,string?> level)
    {
        var page=traces.Where(x=>x.Page==t.Page).ToList();
        var rooms=RoomsOf(t,page);
        // Every outline on the page, so a note counts only for the smallest room around it.
        var outlines=page.Where(x=>x.Ceiling||Closed(x)).Select(x=>x.Points).ToList();
        string? storey=level(t.Page);
        var result=new List<(HeightNote,string)>();
        foreach(var n in notes)
        {
            if(n.Surface is "Level" or "Floor" or "Floor AFF" or "Roof slope") continue;
            // GYP BD 13MM is the thickness of a board. A number that can be a height is named in the row as not used.
            if(n.Surface=="Board note" && n.Tag==null && n.Feet<3) continue;
            if(n.Page==t.Page && n.At is Pt at)
            {
                var around=outlines.Where(o=>Inside(at,o)).ToList();
                double inner=around.Count==0?0:around.Min(Area);
                var room=rooms.Where(r=>Inside(at,r.Outline) && Area(r.Outline)<=inner*1.0001).ToList();
                // A note that names another measured room and is lettered outside it (PWDR 8'-0" CLG in the hall) is that room's, not this one's.
                if(room.Count>0 && n.Room!=null && !Names(t,n) && page.Where(x=>Names(x,n)).ToList() is {Count:>0} meant
                    && !meant.Any(x=>RoomsOf(x,page).Any(r=>Inside(at,r.Outline)))) continue;
                if(room.Count>0) {result.Add((n,room.All(r=>r.Run)?"inside the wall run":"inside the room"));continue;}
            }
            bool named=n.Room!=null && Names(t,n);
            if(named && (storey!=null && n.Level==storey || n.Page==t.Page))
            {
                // A room name alone never picks one room when several rooms carry it.
                int same=NamedRooms(n,storey!=null && n.Level==storey?storey:null,t.Page,traces,level);
                string where=storey!=null && n.Level==storey?$"on {storey}":"on this page";
                result.Add((n,same>1?$"room name {n.Room} {where} ({Ambiguous}: {same} rooms carry this name)":$"room name {n.Room} {where}"));
                continue;
            }
            if(n.General && n.Room==null && n.Page==t.Page) result.Add((n,"typical note on this page"));
        }
        return Canonical(result);
    }
    // Independent sources: the same text at the same spot on another page (a repeated or
    // reissued sheet) is one source, so duplicates never raise confidence.
    public static int Independent(IEnumerable<HeightNote> sources)=>sources
        .GroupBy(x=>(Vertical.Normal(x.Line),x.At is Pt a?Math.Round(a.X/10):-1,x.At is Pt b?Math.Round(b.Y/10):-1))
        .Select(g=>g.Select(x=>x.Page).Min()).Distinct().Count();
    const string Ambiguous="ambiguous";
    public static bool IsAmbiguous(string why)=>why.Contains($"({Ambiguous}:",StringComparison.Ordinal);
    // Suite, unit, apartment, townhouse or building words that tell repeated rooms apart.
    static readonly System.Text.RegularExpressions.Regex Unit=new(@"\b(SUITE|UNIT|APT|APARTMENT|TOWNHOUSE|TH|DWELLING|BLDG|BUILDING)\b\.?\s*(?:NO\.?\s*)?#?\s*([A-Z0-9]{1,6}(?:-[A-Z0-9]{1,4})?)\b",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    static readonly System.Text.RegularExpressions.Regex AreaNumber=new(@"^\d{1,3} (?=\S)",System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    static string Kind(string word)=>word.ToUpperInvariant() switch{"APT" or "APARTMENT"=>"UNIT","TH"=>"TOWNHOUSE","BLDG"=>"BUILDING",var w=>w};
    // The room's identity: its unit qualifiers (e.g. SUITE A) and its names with those qualifiers removed.
    public static (string[] Units,string[] Names) Identity(string label)
    {
        var units=new SortedSet<string>(StringComparer.Ordinal);
        var names=new List<string>();
        // Scan building saves a room as its number in the list and its name ("3 BEDROOM 2"). That one number is no part of the name.
        foreach(var part in AreaNumber.Replace(label,"").Split(" / "))
        {
            foreach(System.Text.RegularExpressions.Match m in Unit.Matches(part)) units.Add(Kind(m.Groups[1].Value)+" "+m.Groups[2].Value.ToUpperInvariant());
            string rest=Vertical.Normal(Unit.Replace(part," "));
            if(rest.Length>0) names.Add(rest);
        }
        return (units.ToArray(),names.Distinct().ToArray());
    }
    // A room-name note applies to a trace when the trace carries that name and every unit the
    // note names (a note for SUITE A BEDROOM 2 never reaches SUITE B BEDROOM 2).
    static bool Names(Trace t,HeightNote n)
    {
        if(t.ScannedRoom==null || n.Room==null) return false;
        var room=Identity(t.ScannedRoom);
        var note=Identity(n.Room+" / "+n.Line);
        string name=Vertical.Normal(Unit.Replace(n.Room," "));
        return name.Length>0 && room.Names.Contains(name) && note.Units.All(room.Units.Contains);
    }
    // Distinct rooms that this note's name could mean, counted across every page of the storey
    // (or on the given page when the storey is unknown). One room drawn on several aligned sheets
    // (same unit, same place) counts once; rooms in different units always count separately.
    // A room's wall run and ceiling share one outline, so they count once.
    public static int NamedRooms(HeightNote n,string? storey,int page,IEnumerable<Trace> traces,Func<int,string?> level)
    {
        var list=traces as IReadOnlyCollection<Trace> ?? traces.ToList();
        return list.Where(x=>Names(x,n) && (storey!=null?level(x.Page)==storey:x.Page==page))
            .Select(x=>
            {
                // A wall belongs to the room outline it lies on; otherwise it stands for itself.
                var outline=RoomsOf(x,list.Where(y=>y.Page==x.Page)).Select(r=>r.Outline).OrderByDescending(Area).FirstOrDefault()??x.Points;
                return (string.Join("|",Identity(x.ScannedRoom!).Units),Math.Round((outline.Min(p=>p.X)+outline.Max(p=>p.X))/10),Math.Round((outline.Min(p=>p.Y)+outline.Max(p=>p.Y))/10));
            }).Distinct().Count();
    }
    // Evidence is put in a fixed order (page, position, text) so the result never depends
    // on the order in which a PDF happens to store its text objects.
    public static List<(HeightNote Note,string Why)> Canonical(IEnumerable<(HeightNote Note,string Why)> items)=>items
        .OrderBy(x=>x.Note.Page).ThenBy(x=>x.Note.At?.Y??double.MaxValue).ThenBy(x=>x.Note.At?.X??double.MaxValue)
        .ThenBy(x=>x.Note.Line,StringComparer.Ordinal).ThenBy(x=>x.Note.Surface,StringComparer.Ordinal).ThenBy(x=>x.Note.Feet).ThenBy(x=>x.Why,StringComparer.Ordinal).ToList();

    // Why a printed value cannot be used as a height above this floor, or null when it can.
    static string? Unusable(HeightNote n)=>PickedNotes.Refused(n)??(n.Feet is <3 or >60?"outside 3 to 60 ft":null);

    // True for a height whose own words name another storey than the sheet shows, false for one that names this storey or none,
    // null when the app cannot tell. A dimension or a difference of two elevations stands at its floor and names nothing by itself,
    // but on a sheet that marks several storeys a dimension from a floor to the top of its walls is for the walls on that floor.
    static bool? Elsewhere(HeightNote n,string? storey,IReadOnlyList<HeightNote> notes)=>
        n.Surface=="Top AFF" && n.Level!=null && n.From==null && n.Corrected==null && Datums.Several(notes,n.Page)?storey==null?null:!Datums.SameStorey(n.Level,storey):
        n.Surface is not ("Ceiling" or "Wall" or "Plate" or "Bulkhead" or "Acoustic") || n.Level==null || n.From!=null || n.Corrected!=null || n.Datum || n.Line.Contains(" to ",StringComparison.Ordinal) || n.Line.Contains(" minus ",StringComparison.Ordinal)
            || !Vertical.Normal(n.Line).Contains(Vertical.Normal(n.Level),StringComparison.Ordinal)?false:
        storey==null?null:!Datums.SameStorey(n.Level,storey);

    // What other sheets say about a room whose own page gives no height (RoomLinks). One height for one ceiling is offered, and it always
    // starts unticked. Everything else is only said: two heights, tile, a slope, a room that cannot be told from another.
    static (List<(HeightNote Note,string Why)> Offered,string Said) Away(RoomLinks.Found far,Trace t,IReadOnlyList<(HeightNote Note,string Why)> found,Func<int,string?> level,IReadOnlyList<HeightNote> notes)
    {
        var links=far.Links.Where(l=>Elsewhere(l.Note,level(t.Page),notes)!=true).ToList();
        var heights=links.Where(l=>l.Note.Surface=="Ceiling" && l.Note.Point==null && Unusable(l.Note)==null).ToList();
        var others=links.Where(l=>l.Note.Surface!="Ceiling" || l.Note.Point!=null).ToList();
        if(heights.Count+others.Count==0) return ([],far.Unsure.Count==0?"":" "+string.Join(" ",far.Unsure)+" Its height is not used.");
        // Each height once, with the first place that gives it.
        string List(IEnumerable<RoomLinks.Linked> some)=>string.Join("; ",some.DistinctBy(l=>(l.Note.Surface,l.Note.Feet,l.Note.Page)).Take(4).Select(RoomLinks.Sentence));
        if(heights.Count==0) return ([],others.Any(l=>l.Note.Surface=="Acoustic")?$" Not used: {List(others.Where(l=>l.Note.Surface=="Acoustic"))}. That is no drywall ceiling and no wall height.":"");
        var values=heights.Select(l=>l.Note.Feet).ToList();
        // A code that nothing explains can stand for the same ceiling, as long as its height is the same.
        bool Kind(HeightNote n)=>n.Surface is "Acoustic" or "Other finish" || n.Surface=="Finish tag" && values.Any(v=>Math.Abs(v-n.Feet)>Same);
        string? why=values.Max()-values.Min()>Same || others.Any(l=>Kind(l.Note))?"The drawings give more than one height or more than one kind of ceiling here."
            :others.Any(l=>l.Note.Surface!="Finish tag")?"The drawings also show a sloped or open ceiling here."
            :found.Any(x=>x.Note.Surface is "Vault" or "Ceiling varies" or "Open to above" or "Open to below" || x.Note.Point!=null)?"This page says that the ceiling here is sloped, open or not of one height."
            :found.Any(x=>x.Note.Surface=="Acoustic")?"This page shows an acoustic or suspended ceiling here."
            :far.Unsure.Count>0?string.Join(" ",far.Unsure):null;
        if(why!=null) return ([],$" Not used: {List(heights.Concat(others.Where(l=>Kind(l.Note))))}. {why}");
        string all=List(heights);
        return (heights.Select(l=>(l.Note,all)).ToList(),(heights.All(l=>l.Words==RoomLinks.Outside)?" It may be the height of only one part of this ceiling.":"")
            +(far.OneStorey?" The app found the storey on only one of these two pages. Check that both show the same storey.":""));
    }

    public static HeightProposal Propose(Trace t,IEnumerable<Trace> traces,IReadOnlyList<HeightNote> notes,Func<int,string?> level,RoomLinks.Found? far=null)
    {
        if(t.Locked) return new(t.Id,HeightStatus.Confirmed,t.Ceiling?t.CeilingLevel:t.Height,t.Ceiling?t.RisePer12:null,"Contractor confirmed",[],"Locked. Automatic heights never change this measurement.");
        var all=Evidence(t,traces,notes,level);
        var unsure=all.Where(x=>IsAmbiguous(x.Why)).ToList();
        var found=all.Where(x=>!IsAmbiguous(x.Why)).ToList();
        var direct=new List<(HeightNote Note,string Why)>();
        var inferred=new List<(HeightNote Note,string Why)>();
        var warnings=new List<string>();
        var slopes=new List<(HeightNote Note,string Why)>();
        foreach(var (n,why) in found)
        {
            // LEVEL 2 CEILING 9'-0" is the ceiling of that storey, wherever it is lettered.
            if(Elsewhere(n,level(t.Page),notes)==true){warnings.Add($"Not used: {n.Line}. This is a height on {n.Level}, and this sheet shows {level(t.Page)}.");continue;}
            // An elevation whose height above the floor is listed too is not listed a second time as not used.
            if(found.Any(x=>x.Note.From?.Upper==n)) continue;
            switch(n.Surface)
            {
                case "Acoustic":
                    warnings.Add((CeilingNotes.OnlySuspended(n)?$"Suspended ceiling noted ({n.Line}). The note does not say whether it is acoustic tile or drywall, so its height is not used: check the drawing."
                        :$"Acoustic ceiling noted ({n.Line}). Not drywall and not a wall height.")+(t.Ceiling?" If this ceiling is traced for drywall, it stays in the estimate until you delete it.":""));
                    break;
                case "Open to below":
                    warnings.Add("Open to below. Exclude the void from ceiling area.");
                    break;
                case "Open to above":
                    warnings.Add("Open to above: a double-height space. Walls and ceiling here are taller than the storey; check the sections.");
                    break;
                // The high or low point of a slope: the row says what the number is, and it sets nothing.
                case "Ceiling" when n.Point!=null:
                    warnings.Add($"Not used: {n.Line}. This is {n.Point}, not the height of a flat ceiling or of a wall. The ceiling is sloped"+(CeilingNotes.Stepped(n.Point)?" or has more than one height."+(t.Ceiling?" Check the sections.":""):".")+(t.Ceiling?CeilingNotes.Stepped(n.Point) || found.Any(x=>x.Note.Surface=="Vault")?"":" Enter slope and ridge.":" Check the wall height on the sections."));
                    break;
                case "Vault":
                    warnings.Add($"Vaulted or sloped ceiling noted ({n.Line}). Enter slope and ridge.");
                    break;
                case "Ceiling varies":
                    warnings.Add($"The drawing says that the ceiling height varies here ({n.Line}). Check the sections.");
                    break;
                case "Slope" when t.Ceiling:
                    slopes.Add((n,why));
                    break;
                case "Pony wall" or "Foundation wall":
                    warnings.Add($"Short wall noted ({n.Line}). Trace it separately at that height.");
                    break;
                case "Bulkhead":
                    warnings.Add(Unusable(n) is string no?$"Bulkhead noted ({n.Line}): {no}. Trace it separately.":$"Bulkhead at {n.Feet:0.###} ft ({n.Line}). Trace it separately.");
                    break;
                case "Other finish":
                    warnings.Add($"Another ceiling finish noted ({n.Line}; {n.Tag} = {n.Legend}). Its height is not used for drywall.");
                    break;
                case "Board note" when n.Tag==null:
                    warnings.Add($"Not used: {n.Line}. The note does not say whether this is the height of a ceiling or about the board on a wall. If it is the height you need, enter it by hand.");
                    break;
                case "Board note" or "Finish tag":
                    warnings.Add($"Not used: {n.Line} (tag not in legend).");
                    break;
                case "Ceiling" or "Ceiling datum" or "Wall" or "Top AFF" or "Top" or "Plate" or "Structure" or "Structure AFF" when Unusable(n) is string reason:
                    warnings.Add($"Not used: {n.Line} ({reason}).");
                    break;
                case "Ceiling" or "Ceiling datum" when t.Ceiling:
                    direct.Add((n,why));break;
                case "Wall" or "Top AFF" when !t.Ceiling:
                    direct.Add((n,why));break;
                case "Ceiling" or "Ceiling datum" when !t.Ceiling:
                    inferred.Add((n,why+(n.Finish==null?" • wall assumed to stop at the drywall ceiling":" • wall assumed to stop at this ceiling")));break;
                case "Plate" or "Top" or "Structure" or "Structure AFF" when !t.Ceiling && n.Feet<=40:
                    inferred.Add((n,why+$" • {n.Surface.ToLowerInvariant()} level, verify it is measured from this floor and the finished ceiling below it"));break;
            }
        }
        // An acoustic ceiling in the room means the walls may stop above it: a ceiling note is no wall height.
        // One noted for the whole page only does that to ceiling notes for the whole page: a note in the room says more.
        bool tile=found.Any(x=>x.Note.Surface=="Acoustic" && !x.Why.StartsWith("typical note",StringComparison.Ordinal)),tiles=found.Any(x=>x.Note.Surface=="Acoustic");
        if(!t.Ceiling && tiles && inferred.RemoveAll(x=>x.Note.Surface is "Ceiling" or "Ceiling datum" && (tile || x.Note.General))>0)
            warnings.Add(tile?"Ceiling notes are not used for walls because an acoustic or suspended ceiling is noted here.":"Typical ceiling notes are not used for walls because this page has a typical acoustic or suspended ceiling note.");
        // Contradictory slopes are never chosen between: the contractor confirms one.
        var rises=slopes.Select(x=>x.Note.Rise).Distinct().ToList();
        if(rises.Count>1)
            return new(t.Id,HeightStatus.Conflict,null,null,"Conflicting slopes",slopes.Select(x=>x.Note).Concat(direct.Select(x=>x.Note)).Distinct().ToArray(),
                "Slopes disagree: "+string.Join(", ",slopes.Select(x=>$"{x.Note.Rise:0.##}/12 on p{x.Note.Page} ({x.Note.Line}; {x.Why})"))+". Confirm the slope before quantities change."+(warnings.Count==0?"":" "+string.Join(" ",warnings.Distinct())));
        decimal? rise=rises.Count==1?rises[0]:null;
        if(rise is decimal slope) warnings.Add($"Slope {slope:0.##}/12 from the drawings.");
        string notesText=warnings.Count==0?"":" "+string.Join(" ",warnings.Distinct());
        var used=direct.Count>0?direct:inferred;
        if(used.Count==0 && unsure.Count>0)
            return new(t.Id,HeightStatus.Ambiguous,null,rise,"Ambiguous room name",unsure.Select(x=>x.Note).Distinct().ToArray(),
                "A note names this room, but several rooms carry that name: "+string.Join(", ",unsure.Select(x=>$"{x.Note.Line} on p{x.Note.Page} ({x.Why})"))+". Confirm which room it belongs to (unit, building, grid or position) and enter the height."+notesText);
        if(unsure.Count>0) notesText+=" Notes naming several rooms were not used: "+string.Join(", ",unsure.Select(x=>x.Note.Line).Distinct())+".";
        bool away=false;
        if(used.Count==0 && far!=null)
        {
            var (offered,said)=Away(far,t,found,level,notes);
            away=offered.Count>0;used=offered;notesText=said+(away && far.Tiles is string grid?" "+grid:"")+notesText;
        }
        // The schedule or a tag with this room's number says something else than this page. Nothing is taken from there, but nothing starts ticked either.
        var against=used.Count>0 && !away && far!=null && (t.Ceiling || direct.Count==0)?far.Links.Where(l=>l.How==RoomLinks.ByNumber && l.Note.HasValue && l.Note.Point==null
            && (l.Note.Surface=="Acoustic" || l.Note.Surface=="Ceiling" && Unusable(l.Note)==null && used.All(x=>Math.Abs(x.Note.Feet-l.Note.Feet)>Same)) && Elsewhere(l.Note,level(t.Page),notes)!=true)
            .DistinctBy(l=>(l.Note.Surface,l.Note.Feet,l.Note.Page)).Take(4).ToList():[];
        if(against.Count>0) notesText+=$" The drawings also give this room another ceiling: {string.Join("; ",against.Select(RoomLinks.Sentence))}. Check which one is right.";
        if(far!=null) foreach(var b in far.Bulkheads.Where(b=>Elsewhere(b.Note,level(t.Page),notes)!=true && !found.Any(x=>x.Note.Surface=="Bulkhead" && Math.Abs(x.Note.Feet-b.Note.Feet)<=Same)).DistinctBy(b=>(b.Note.Feet,b.Note.Page)).Take(4))
            notesText+=$" {(Unusable(b.Note)==null?$"Bulkhead at {b.Note.Feet:0.###} ft":"Bulkhead noted")} ({b.Note.Line}) on the ceiling plan on page {b.Note.Page}, {b.Words}. Trace it separately.";
        if(used.Count==0)
            return new(t.Id,HeightStatus.Missing,null,rise,"No applicable height",[],"No drawing note applies to this measurement. Enter the height from the drawings."+notesText);
        // Local notes outrank typical notes when both exist.
        var local=used.Where(x=>!x.Note.General).ToList();
        if(local.Count>0 && local.Count<used.Count)
        {
            // A closed wall run can enclose several rooms: its notes are not specific enough to overrule a typical note.
            if(local.All(x=>x.Why.StartsWith("inside the wall run")) && local.Any(x=>Math.Abs(x.Note.Feet-used.First(y=>y.Note.General).Note.Feet)>Same))
                return new(t.Id,HeightStatus.Conflict,null,rise,"Conflicting notes",used.Select(x=>x.Note).Distinct().ToArray(),
                    "A typical note and a note inside this wall run disagree, and a wall run can enclose several rooms: "+string.Join(", ",used.Select(x=>$"{x.Note.Feet:0.###} ft ({x.Why})"))+". Split the run by room or confirm the height."+notesText);
            notesText+=" A typical note was overridden by a room-specific note.";used=local;
        }
        // A typical note does not hide a different room-specific ceiling note.
        if(used.All(x=>x.Note.General) && direct.Count>0 && inferred.Where(x=>!x.Note.General).Any(x=>Math.Abs(x.Note.Feet-used[0].Note.Feet)>Same))
            return new(t.Id,HeightStatus.Conflict,null,rise,"Conflicting notes",used.Concat(inferred).Select(x=>x.Note).Distinct().ToArray(),
                "The typical wall height differs from a ceiling note for this room: "+string.Join(", ",used.Concat(inferred.Where(x=>!x.Note.General)).Select(x=>$"{x.Note.Feet:0.###} ft ({x.Why})"))+". Confirm which applies."+notesText);
        var values=used.Select(x=>x.Note.Feet).Distinct().OrderBy(x=>x).ToArray();
        var sources=used.Select(x=>x.Note).Distinct().ToArray();
        if(values[^1]-values[0]>Same)
            return new(t.Id,HeightStatus.Conflict,null,rise,"Conflicting notes",sources,
                "Notes disagree: "+string.Join(", ",used.Select(x=>$"{x.Note.Feet:0.###} ft on p{x.Note.Page} ({x.Why})"))+". "+
                (t.Ceiling?"Check which height is the main ceiling and enter it. A lower height may be only a bulkhead or a lowered strip, for example over cabinets.":"Confirm which applies.")+notesText);
        // OCR readings never raise confidence: alone they are Low, and they do not count as an
        // independent confirmation of a note read from embedded text.
        bool scanned=sources.All(OcrText.Unconfirmed);
        // A ceiling that is not known to be drywall never starts ticked, and it confirms no other note. Nor does the
        // difference of two elevations, which is only right when both are measured from one level. Notes that are each
        // uncertain do not make one another certain: together they still start unticked (Vertical.Uncertain).
        bool unknown=sources.All(x=>x.Finish!=null),subtracted=sources.All(x=>x.From!=null),
            pointed=!scanned && !unknown && !subtracted && sources.All(x=>x.Pointed),
            // So low that it may not be the ceiling of the whole room.
            low=sources.All(CeilingNotes.Low),
            mixed=!scanned && !unknown && !subtracted && !pointed && !low && sources.All(Vertical.Uncertain);
        // The drawing says that this room has more than one ceiling height: a single printed one is not the whole ceiling's.
        // A height beside a slope (6:12 VAULTED CLG) keeps its status, because both are printed, but never starts ticked (PickedNotes.StartsTicked).
        bool uneven=found.Any(x=>x.Note.Surface=="Open to above" || t.Ceiling && (x.Note.Surface is "Ceiling varies" or "Vault" || x.Note.Point!=null));
        // An acoustic ceiling at another height noted in the same room, or by its name: the drywall may be only a strip or a border of it.
        bool shared=t.Ceiling && found.Any(x=>x.Note.Surface=="Acoustic" && !x.Note.General && !(x.Note.HasValue && Math.Abs(x.Note.Feet-values[0])<=Same) && Elsewhere(x.Note,level(t.Page),notes)!=true);
        var unplaced=sources.Where(x=>Elsewhere(x,level(t.Page),notes)==null).ToList();
        // A line of a schedule on another sheet found by the room's name alone is no more certain than one found by its number (Away).
        bool table=sources.All(x=>x.Mark!=null && x.Page!=t.Page);
        string status=direct.Count==0 || uneven || shared || table || against.Count>0 || unplaced.Count==sources.Length || sources.All(Vertical.Uncertain)?HeightStatus.Low:
            used.All(x=>x.Note.General)?HeightStatus.Low:
            Independent(sources.Where(Vertical.Confirms))>1?HeightStatus.High:HeightStatus.Medium;
        // A value printed with a tolerance (+/-) is approximate on the drawing itself: it confirms nothing, so it never makes High.
        bool approximate=sources.Any(x=>x.Approximate);
        string method=away?used.All(x=>x.Note.Page==t.Page)?"Elsewhere on this sheet":"Another sheet":direct.Count==0?"Inferred":used.All(x=>x.Note.General)?"Typical note":subtracted?"Two elevations":"Direct note";
        if(scanned) method+=" (OCR)";
        return new(t.Id,status,values[0],rise,method,[..sources,..slopes.Select(x=>x.Note).Distinct()],(away?char.ToUpperInvariant(used[0].Why[0])+used[0].Why[1..]+". Check that it is this room."+(t.Ceiling?"":" The wall is assumed to stop at this ceiling.")
                    +(sources.All(CeilingNotes.AboutBoard)?" That note is about gypsum board ceilings: check on the ceiling plan that this room has one.":"")
                :string.Join("; ",used.Select(x=>x.Why).Distinct())+".")+
            (scanned?" Read by OCR from a scanned page: check every digit against the drawing.":"")+
            (unknown?" "+string.Join(" ",sources.Select(x=>x.Finish).Distinct().Select(f=>f==CeilingNotes.TileElsewhere
                ?"The drawings also have acoustic ceilings, and this note does not say that this one is drywall: check the drawing before you use this height."
                :f==CeilingNotes.NotKnown
                ?"The app does not know what this ceiling is made of. It may be acoustic tile, not drywall: check the drawing before you use this height."
                :$"The drawing gives this ceiling as {f}.")):"")+
            (subtracted?" Worked out from two elevations on the drawing: check that both are measured from the same level.":"")+
            (sources.FirstOrDefault(x=>x.From?.Upper.Unit is Vertical.MetresByFloors or Vertical.FeetByFloors)?.From?.Upper.Unit is string by?$" The drawing prints no unit for them: they are taken as {(by==Vertical.MetresByFloors?"metres":"feet")}, because the distances between the marks do not fit {(by==Vertical.MetresByFloors?"feet":"metres")}.":"")+
            (pointed?(sources.Length==1?" A line with an arrow or a dot runs from this note to another place on the drawing: check which ceiling it means.":" Lines with an arrow or a dot run from these notes to other places on the drawing: check which ceilings they mean."):"")+
            (unplaced.Count>0 && unplaced.Count==sources.Length?$" This height is for {string.Join(" or ",unplaced.Select(x=>x.Level).Distinct())}, and the app does not know "+(level(t.Page) is string shown?$"whether that is the {shown} this sheet shows":"which storey this sheet shows")+": check that it is this room's storey.":"")+
            (low?" "+char.ToUpperInvariant(PickedNotes.LowCeiling[0])+PickedNotes.LowCeiling[1..]+".":"")+
            (shared?" An acoustic or suspended ceiling is noted for the same area too, so the drywall may be only a part of it: check where it is.":"")+
            (t.Ceiling && rise!=null?" The drawing gives this ceiling both a height and a slope, so this row starts unticked: check which part of the ceiling the height is for.":"")+
            (mixed?(sources.Any(x=>x.Pointed || CeilingNotes.Low(x))?" None of these notes is certain by itself":sources.Any(x=>x.From!=null)?" Part of this was worked out from two elevations, and the rest is not certain either":" Part of this was read by OCR from a scanned page, and the rest does not say that the ceiling is drywall")+
                ": check the drawing before you use this height.":"")+
            (approximate?(sources.All(x=>x.Approximate)?" The drawing gives this height as approximate (+/-)":" One of the notes gives this height as approximate (+/-)")+": measure it on site before ordering.":"")+notesText);
    }

    // OCR correction candidates are never proposed: the contractor picks them by hand in Height review.
    // Links are the heights of other sheets (RoomLinks.Link, from the same notes). They count only where a page itself gives none.
    public static List<HeightProposal> ProposeAll(Project job,IReadOnlyList<HeightNote> notes,Func<int,string?> level,IReadOnlyDictionary<Guid,RoomLinks.Found>? links=null)
    {
        var usable=notes.Where(n=>n.Method!=OcrText.Suggested).ToList();
        return job.Traces.Where(t=>(t.ArcThrough==null||!t.Ceiling) && (t.Locked || Protected(t)==null)).Select(t=>Propose(t,job.Traces,usable,level,links?.GetValueOrDefault(t.Id))).ToList();
    }

    // Records unresolved results without changing any height: a conflict marks
    // any unlocked trace; missing marks traces that have no height source yet and, when the
    // readings are given, those whose height came from readings that are no longer there.
    public static Project Mark(Project job,IEnumerable<HeightProposal> all,IReadOnlyList<HeightNote>? notes=null,
        IReadOnlyList<HeightNote>? raw=null,IReadOnlyCollection<int>? unread=null)
    {
        var map=all.Where(p=>p.Status is HeightStatus.Conflict or HeightStatus.Ambiguous or HeightStatus.Missing).ToDictionary(p=>p.Trace);
        return job with {Traces=job.Traces.Select(t=>
            t.Locked ? t :
            !map.TryGetValue(t.Id,out var p) ? Lost(t) ? t with {HeightStatus=HeightStatus.Missing} : t :
            HeightStatus.Unresolved(p.Status) ? t with {HeightStatus=p.Status,
                ConflictEvidence=p.Status is HeightStatus.Conflict or HeightStatus.Ambiguous && p.Sources.Length>0?Evidence(job.Drawing,p.Method,p.Status,p.Sources):null} :
            t.HeightSource==null || Lost(t) ? t with {HeightStatus=HeightStatus.Missing} : t).ToArray()};
        bool Lost(Trace t)=>notes!=null && PickedNotes.Unsupported(t,notes,raw,unread);
    }

    public static SourceEvidence Evidence(string? file,string source,string status,IEnumerable<HeightNote> notes)=>
        new(source,notes.Select(n=>new SourceRef(file,n.Page,n.At,n.Method??"PDF text",status,n.Surface,n.Feet,n.Line){Corrected=n.Corrected}).ToArray());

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
            if(Protected(t) is string why){skipped?.Add(numbers[t.Id]+" "+why);return t;}
            var changed=t.Ceiling
                ? t with {CeilingLevel=p.Feet,RisePer12=p.Rise??t.RisePer12,HeightSource=p.Source(),HeightStatus=p.Status,Reviewed=false}
                : t with {Height=p.Feet!.Value,HeightSource=p.Source(),HeightStatus=p.Status,Reviewed=false};
            changed=changed with {HeightEvidence=Evidence(job.Drawing,p.Source(),p.Status,p.Sources),ConflictEvidence=null};
            try{changed.Quantify(job.Scales[t.Page]);return changed;}
            catch(ArgumentException e){skipped?.Add($"{numbers[t.Id]}: {e.Message}");return t;}
        }).ToArray();
        var result=job with {Traces=traces};
        result.Calculate();
        return result;
    }
}
