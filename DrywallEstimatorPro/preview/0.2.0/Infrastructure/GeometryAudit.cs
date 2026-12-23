namespace Drywall;

// Findings are advisory for existing projects. A partition may be shared,
// heights can change, and some stacked scopes are intentional.
public static class GeometryAudit
{
    // Three different things are reported; each has its own name on the readiness list.
    public const string Unclosed="Nearly closed wall run • check the last return", Moved="Scanned wall and ceiling corners differ after editing";
    // The two faces of a partition are at least about 2 1/2 in apart, so walls closer than Beside are one
    // wall traced twice. When both runs are closed rooms and face the same way they cannot be two faces.
    public const double Beside=2/12.0, SameFacing=4/12.0;
    const string BesideText=" in beside ";
    public static bool IsBeside(string reason)=>reason.Contains(BesideText);
    public static bool IsRepeat(string reason)=>reason!=Unclosed && reason!=Moved;

    readonly record struct Run(Trace Trace,int Index,Pt A,Pt B,int Face);

    public static Dictionary<Guid,List<string>> Inspect(Project project)
    {
        Dictionary<Guid,List<string>> issues=[];
        void Flag(Trace t,string reason)
        {
            if (!issues.TryGetValue(t.Id,out var list)) issues[t.Id]=list=[];
            if (list.Count<8 && !list.Contains(reason)) list.Add(reason);
        }
        foreach (var page in project.Traces.GroupBy(t=>t.Page))
        {
            var scale=project.Scales[page.Key];
            var items=page.ToArray();
            var numbers=items.Select((t,i)=>(t.Id,N:i+1)).ToDictionary(x=>x.Id,x=>x.N);
            var ceilings=items.Where(t=>t.Ceiling).ToArray();
            var outlines=ceilings.Select(t=>new Space(t.Points,0,[])).ToArray();
            foreach (var conflict in Footprints.Conflicts(outlines,scale))
            {
                var a=ceilings[conflict.First];
                var b=ceilings[conflict.Second];
                Flag(a,$"Ceiling overlaps #{numbers[b.Id]} by {conflict.Area:N2} sq ft in plan");
                Flag(b,$"Ceiling overlaps #{numbers[a.Id]} by {conflict.Area:N2} sq ft in plan");
            }

            foreach (var group in items.Where(t=>t.ScannedRoom!=null).GroupBy(t=>t.ScannedRoom))
            {
                var wall=group.FirstOrDefault(t=>!t.Ceiling);
                var ceiling=group.FirstOrDefault(t=>t.Ceiling);
                if (wall==null || ceiling==null || wall.Points.SkipLast(1).SequenceEqual(ceiling.Points)) continue;
                foreach (var t in group) Flag(t,Moved);
            }

            var runs=new List<Run>();
            foreach (var t in items.Where(t=>!t.Ceiling && t.ArcThrough==null))
            {
                var p=t.Points;
                var closed=p[0]==p[^1];
                if (!closed && p.Length>=4 && p[0].Distance(p[^1])*(double)scale.Factor<=1)
                    Flag(t,Unclosed);
                int face=closed && t.Sides==1 ?
                    Math.Sign(p.Zip(p.Skip(1),(a,b)=>a.X*b.Y-b.X*a.Y).Sum()) : 0;
                for (int i=1;i<p.Length;i++) runs.Add(new(t,i,p[i-1],p[i],face));
            }
            Near(runs,(double)scale.Factor,numbers,Flag);
            var sorted=runs.OrderBy(r=>Math.Min(r.A.X,r.B.X)).ToArray();
            for (int i=0;i<sorted.Length;i++)
            {
                var a=sorted[i];
                double length=a.A.Distance(a.B), dx=(a.B.X-a.A.X)/length,dy=(a.B.Y-a.A.Y)/length;
                double Across(Pt p)=>(p.X-a.A.X)*dy-(p.Y-a.A.Y)*dx;
                double Along(Pt p)=>(p.X-a.A.X)*dx+(p.Y-a.A.Y)*dy;
                for (int j=i+1;j<sorted.Length;j++)
                {
                    var b=sorted[j];
                    if (Math.Min(b.A.X,b.B.X)>Math.Max(a.A.X,a.B.X)+1e-6) break;
                    if (a.Trace.Id==b.Trace.Id || Math.Abs(Across(b.A))>1e-6 || Math.Abs(Across(b.B))>1e-6) continue;
                    double from=Along(b.A), to=Along(b.B);
                    if (a.Face*b.Face*Math.Sign(to-from)<0) continue; // opposite room faces
                    double shared=Math.Min(length,Math.Max(from,to))-Math.Max(0,Math.Min(from,to));
                    if (shared<=0) continue;
                    decimal feet=(decimal)shared*scale.Factor;
                    if (feet<.05m) continue;
                    Flag(a.Trace,$"S{a.Index} coincides with #{numbers[b.Trace.Id]} S{b.Index} for {feet:N2} ft");
                    Flag(b.Trace,$"S{b.Index} coincides with #{numbers[a.Trace.Id]} S{a.Index} for {feet:N2} ft");
                }
            }
        }
        return issues;
    }

    // Walls traced twice a little apart: nearly parallel, close together and side by side for a foot or more.
    // Gable faces above a wall do not repeat it, and a bulkhead side with no level may hang anywhere.
    static void Near(List<Run> runs,double feet,Dictionary<Guid,int> numbers,Action<Trace,string> flag)
    {
        var sorted=runs.Where(r=>!HighWork.Unplaced(r.Trace)).OrderBy(r=>Math.Min(r.A.X,r.B.X)).ToArray();
        for (int i=0;i<sorted.Length;i++)
        {
            var a=sorted[i];
            double length=a.A.Distance(a.B), dx=(a.B.X-a.A.X)/length,dy=(a.B.Y-a.A.Y)/length;
            double Across(Pt p)=>(p.X-a.A.X)*dy-(p.Y-a.A.Y)*dx;
            double Along(Pt p)=>(p.X-a.A.X)*dx+(p.Y-a.A.Y)*dy;
            for (int j=i+1;j<sorted.Length;j++)
            {
                var b=sorted[j];
                if (Math.Min(b.A.X,b.B.X)>Math.Max(a.A.X,a.B.X)+SameFacing/feet) break;
                if (a.Trace.Id==b.Trace.Id || !Level(a.Trace,b.Trace)) continue;
                double from=Along(b.A), to=Along(b.B), start=Across(b.A), end=Across(b.B);
                // Within about 6 degrees of parallel.
                if (Math.Abs(end-start)>.1*Math.Abs(to-from)) continue;
                if (a.Face*b.Face*Math.Sign(to-from)<0) continue; // opposite room faces
                double low=Math.Max(0,Math.Min(from,to)), high=Math.Min(length,Math.Max(from,to));
                if ((high-low)*feet<1) continue;
                double At(double s)=>start+(end-start)*(s-from)/(to-from);
                double gap=Math.Max(Math.Abs(At(low)),Math.Abs(At(high)));
                // On the same line is reported with its own words.
                if (gap<=1e-6 || gap*feet>(a.Face*b.Face!=0?SameFacing:Beside)) continue;
                string how=$" is {gap*feet*12:0.##}{BesideText}", over=$" for {(high-low)*feet:N2} ft";
                flag(a.Trace,$"S{a.Index}{how}#{numbers[b.Trace.Id]} S{b.Index}{over}");
                flag(b.Trace,$"S{b.Index}{how}#{numbers[a.Trace.Id]} S{a.Index}{over}");
            }
        }
    }
    static bool Level(Trace a,Trace b)
    {
        decimal low=a.CeilingLevel??0, other=b.CeilingLevel??0;
        return low<other+(b.Tops?.Max()??b.Height) && other<low+(a.Tops?.Max()??a.Height);
    }
}
