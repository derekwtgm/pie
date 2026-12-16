namespace Drywall;

// Findings are advisory for existing projects. A partition may be shared,
// heights can change, and some stacked scopes are intentional.
public static class GeometryAudit
{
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
                foreach (var t in group) Flag(t,"Scanned wall and ceiling corners differ after editing");
            }

            var runs=new List<Run>();
            foreach (var t in items.Where(t=>!t.Ceiling && t.ArcThrough==null))
            {
                var p=t.Points;
                var closed=p[0]==p[^1];
                if (!closed && p.Length>=4 && p[0].Distance(p[^1])*(double)scale.Factor<=1)
                    Flag(t,"Nearly closed wall run • check the last return");
                int face=closed && t.Sides==1 ?
                    Math.Sign(p.Zip(p.Skip(1),(a,b)=>a.X*b.Y-b.X*a.Y).Sum()) : 0;
                for (int i=1;i<p.Length;i++) runs.Add(new(t,i,p[i-1],p[i],face));
            }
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
}
