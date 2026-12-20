namespace Drywall;

public static class Alcoves
{
    // Use coordinates along the candidate wall and into the room. Starting
    // at either endpoint covers rotations and reflections without rotating
    // the drawing or resampling its ink.
    readonly record struct Frame(Pt Origin, double X, double Y, int Hand)
    {
        public Pt Page(double u,double v) => new(Origin.X+X*u-Hand*Y*v,Origin.Y+Y*u+Hand*X*v);
        public Pt Local(Pt p) => new((p.X-Origin.X)*X+(p.Y-Origin.Y)*Y,
            Hand*((p.Y-Origin.Y)*X-(p.X-Origin.X)*Y));
    }

    static bool Rectangle(Space s) => s.Corners.Length==4 &&
        s.Corners.Select((a,i)=>(a,b:s.Corners[(i+1)%4])).All(e=>e.a.X==e.b.X || e.a.Y==e.b.Y);

    public static List<Space> Join(List<Space> rooms, Raster image, Calibration scale, CancellationToken token)
    {
        double f=(double)scale.Factor;
        var smallRooms=rooms.Where(s=>s.Area is >=18 and <45 && Rectangle(s)).ToList();
        if (smallRooms.Count==0) return rooms;
        var options=new List<(Space Large,Space Small,Space Joined)>();
        foreach (var big in rooms.Where(s=>s.Area>=80 && Rectangle(s)))
        for (int edge=0;edge<4;edge++)
        foreach (int hand in new[]{1,-1})
        {
            token.ThrowIfCancellationRequested();
            var p=big.Corners;
            Pt a=p[edge], b=p[(edge+1)%4];
            if (hand<0) (a,b)=(b,a);
            var frame=new Frame(a,Math.Sign(b.X-a.X),Math.Sign(b.Y-a.Y),hand);
            double width=a.Distance(b), depth=p[edge].Distance(p[(edge+3)%4]);
            foreach (var small in smallRooms)
            {
                var q=small.Corners.Select(frame.Local).ToArray();
                double left=q.Min(t=>t.X), right=q.Max(t=>t.X), top=q.Min(t=>t.Y), bottom=q.Max(t=>t.Y);
                if (Math.Abs(left)*f>.2 || -bottom*f is <.12 or >.75 ||
                    (bottom-top)*f is <3 or >8 || (right-left)*f is <4 or >8 || right>=width) continue;

                bool Ink(double u,double v)
                {
                    var point=frame.Page(u,v);
                    int x=(int)Math.Floor(point.X*image.Width/1000);
                    int y=(int)Math.Floor(point.Y*image.Height/(1000*image.Ratio));
                    return x>=0 && x<image.Width && y>=0 && y<image.Height &&
                        image.Pixels[4*(y*image.Width+x)]<128;
                }
                int Across(double start,double end) => Enumerable.Range(1,24).Count(k=>
                    Enumerable.Range(1,5).Any(j=>Ink(start+(end-start)*k/25,bottom*(1-j/6d))));
                double step=frame.X==0 ? 1000*image.Ratio/image.Height : 1000d/image.Width;
                for (double x=left+2.4/f;x<right-1.25/f;x+=step)
                {
                    int support=Enumerable.Range(1,24).Count(k=>Ink(x,top+(bottom-top)*k/25));
                    if (support<20 || Across(left,x)>1 || Across(x,right)<19) continue;
                    Pt[] outline=[frame.Page(0,top),frame.Page(x,top),frame.Page(x,0),b,
                        frame.Page(width,depth),frame.Page(0,depth)];
                    if (hand<0) Array.Reverse(outline);
                    try { outline=GuidedRoom.Fit(image,outline,scale).Corners; }
                    catch (ArgumentException) { break; }
                    decimal area=Geometry.Measure(outline,true,scale);
                    if (area<=big.Area || area>big.Area+small.Area*1.1m) break;
                    var gaps=Remap(big,outline,scale).Concat(Remap(small,outline,scale))
                        .Distinct().OrderBy(g=>g.Edge).ThenBy(g=>g.Offset).ToArray();
                    options.Add((big,small,new Space(outline,area,gaps) { RepairedEntry=true }));
                    break;
                }
            }
        }
        // Multiple plausible repairs at either end can mean separate rooms.
        // Retain both originals rather than picking one based on scan order.
        var result=rooms.ToList();
        foreach (var match in options)
        {
            if (options.Count(o=>o.Large==match.Large || o.Small==match.Small)!=1) continue;
            if (rooms.Any(other=>other!=match.Large && other!=match.Small &&
                Footprints.Intersection(match.Joined.Corners,other.Corners,scale)>=.01m)) continue;
            result[result.IndexOf(match.Large)]=match.Joined;
            result.Remove(match.Small);
        }
        return result;
    }

    // A gap belongs to its original physical span, even when the beginning
    // of the host wall moves. Do not transfer a gap across a new corner.
    static IEnumerable<Gap> Remap(Space original,Pt[] outline,Calibration scale)
    {
        decimal f=scale.Factor;
        foreach (var gap in original.Gaps)
        {
            Pt a=original.Corners[gap.Edge], b=original.Corners[(gap.Edge+1)%original.Corners.Length];
            int dx=Math.Sign(b.X-a.X),dy=Math.Sign(b.Y-a.Y);
            for (int i=0;i<outline.Length;i++)
            {
                Pt c=outline[i], d=outline[(i+1)%outline.Length];
                if (Math.Sign(d.X-c.X)!=dx || Math.Sign(d.Y-c.Y)!=dy) continue;
                if (Math.Abs((a.X-c.X)*dy-(a.Y-c.Y)*dx)*(double)f>.34) continue;
                decimal offset=decimal.Round(gap.Offset+(decimal)((a.X-c.X)*dx+(a.Y-c.Y)*dy)*f,6);
                if (offset<0 || offset+gap.Width>(decimal)c.Distance(d)*f) continue;
                yield return gap with { Edge=i,Offset=offset };
                break;
            }
        }
    }
}
