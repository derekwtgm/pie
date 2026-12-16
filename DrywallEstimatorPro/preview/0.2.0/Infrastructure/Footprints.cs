namespace Drywall;

public record RoomConflict(int First, int Second, decimal Area)
{
    public string Description => $"Areas {First+1} and {Second+1} overlap by {Area:N2} sq ft";
}

public static class Footprints
{
    readonly record struct Segment(Pt A, Pt B)
    {
        public double Y(double x) => A.Y + (x-A.X)*(B.Y-A.Y)/(B.X-A.X);
    }

    static Segment[] Edges(Pt[] polygon)
    {
        var edges = new List<Segment>();
        for (int i=0; i<polygon.Length; i++)
        {
            var a=polygon[i];
            var b=polygon[(i+1)%polygon.Length];
            if (a.X!=b.X) edges.Add(a.X<b.X ? new(a,b) : new(b,a));
        }
        return edges.ToArray();
    }

    // Vertices and edge crossings partition the intersection into strips.
    // Within each strip the covered height is linear, so its midpoint gives
    // the exact integral, including disjoint spans in a U-shaped room.
    public static decimal Intersection(Pt[] a, Pt[] b, Calibration scale)
    {
        double left=Math.Max(a.Min(p=>p.X),b.Min(p=>p.X));
        double right=Math.Min(a.Max(p=>p.X),b.Max(p=>p.X));
        if (left>=right || a.Max(p=>p.Y)<=b.Min(p=>p.Y) || b.Max(p=>p.Y)<=a.Min(p=>p.Y)) return 0;
        var first=Edges(a);
        var second=Edges(b);
        var cuts=new SortedSet<double>{left,right};
        foreach (var p in a.Concat(b))
            if (p.X>left && p.X<right) cuts.Add(p.X);
        foreach (var u in first)
        foreach (var v in second)
        {
            double lo=Math.Max(u.A.X,v.A.X), hi=Math.Min(u.B.X,v.B.X);
            if (lo>=hi) continue;
            double start=u.Y(lo)-v.Y(lo), end=u.Y(hi)-v.Y(hi);
            if (start*end<0) cuts.Add(lo+(hi-lo)*start/(start-end));
        }

        static double[] Slice(Segment[] edges,double x) => edges
            .Where(e=>e.A.X<=x && e.B.X>x).Select(e=>e.Y(x)).Order().ToArray();

        double area=0, previous=left;
        foreach (double x in cuts)
        {
            double width=x-previous;
            previous=x;
            if (width<1e-10) continue;
            double mid=x-width/2;
            var p=Slice(first,mid);
            var q=Slice(second,mid);
            for (int i=0,j=0; i+1<p.Length && j+1<q.Length;)
            {
                double top=Math.Max(p[i],q[j]), bottom=Math.Min(p[i+1],q[j+1]);
                if (bottom>top) area+=(bottom-top)*width;
                if (p[i+1]<=q[j+1]) i+=2; else j+=2;
            }
        }
        return decimal.Round((decimal)area*scale.Factor*scale.Factor,8);
    }

    public static List<RoomConflict> Conflicts(IReadOnlyList<Space> rooms, Calibration scale,
        CancellationToken token=default)
    {
        var result=new List<RoomConflict>();
        var boxes=rooms.Select((s,i)=>(Id:i, Left:s.Corners.Min(p=>p.X), Right:s.Corners.Max(p=>p.X),
            Top:s.Corners.Min(p=>p.Y), Bottom:s.Corners.Max(p=>p.Y))).OrderBy(b=>b.Left).ToArray();
        for (int i=0;i<boxes.Length;i++)
        {
            token.ThrowIfCancellationRequested();
            var a=boxes[i];
            for (int j=i+1;j<boxes.Length && boxes[j].Left<a.Right;j++)
            {
                var b=boxes[j];
                if (a.Top>=b.Bottom || a.Bottom<=b.Top) continue;
                var area=Intersection(rooms[a.Id].Corners,rooms[b.Id].Corners,scale);
                if (area>=.01m) result.Add(new(a.Id,b.Id,area));
            }
        }
        return result;
    }

    public static void Validate(Project project, IReadOnlyList<RoomSelection> selected)
    {
        foreach (var group in selected.GroupBy(s=>s.Page))
        {
            var items=group.ToArray();
            var scale=project.Scales[group.Key];
            foreach (var item in items) Geometry.Measure(item.Room.Corners,true,scale);
            foreach (var conflict in Conflicts(items.Select(s=>s.Room).ToArray(),scale))
            {
                var a=items[conflict.First];
                var b=items[conflict.Second];
                if ((a.CeilingBoard>=0 && b.CeilingBoard>=0) || (a.WallBoard>=0 && b.WallBoard>=0))
                    throw new ArgumentException($"Page {group.Key} • {a.Name} and {b.Name} overlap by {conflict.Area:N2} sq ft. Deselect one outline or exclude the repeated scope before saving.");
            }
        }
    }
}
