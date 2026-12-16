namespace Drywall;

public static class AngledRoom
{
    readonly record struct Line(Pt A,Pt B,int Hits)
    {
        // Intersect consecutive fitted lines in pixel space. A very shallow
        // bend can move the intersection far outside both sampled spans.
        public Pt Intersect(Line next)
        {
            var u=new Pt(B.X-A.X,B.Y-A.Y);
            var v=new Pt(next.B.X-next.A.X,next.B.Y-next.A.Y);
            double det=u.X*v.Y-u.Y*v.X;
            Rules.Require(Math.Abs(det)>.08*A.Distance(B)*next.A.Distance(next.B),
                "Two edges are nearly parallel. Remove the extra point or trace manually.");
            double t=((next.A.X-A.X)*v.Y-(next.A.Y-A.Y)*v.X)/det;
            return new(A.X+t*u.X,A.Y+t*u.Y);
        }
    }

    public static bool NeedsAngles(Pt[] points)
    {
        if (points.Length%2!=0) return true;
        bool? previous=null;
        for (int i=0;i<points.Length;i++)
        {
            Pt a=points[i], b=points[(i+1)%points.Length];
            double dx=Math.Abs(b.X-a.X), dy=Math.Abs(b.Y-a.Y);
            if (Math.Min(dx,dy)>.10*Math.Max(dx,dy) || previous==(dx>dy)) return true;
            previous=dx>dy;
        }
        return false;
    }

    public static RoomCandidate Fit(Raster image,Pt[] sketch,Calibration scale)
    {
        Rules.Require(sketch.Length is >=3 and <=100,"Mark 3 to 100 corners in order.");
        Geometry.Measure(sketch,true,scale);
        var points=sketch.Select(p=>new Pt(p.X*image.Width/1000,p.Y*image.Height/(1000*image.Ratio))).ToArray();
        int radius=(int)Math.Clamp(image.Width/(3000*(double)scale.Factor),2,60);
        int count=points.Length;
        var edges=new Line[count];
        for (int i=0;i<count;i++)
            edges[i]=FitEdge(image,points[i],points[(i+1)%count],radius);
        var weak=Enumerable.Range(0,count).Where(i=>edges[i].Hits<60).ToArray();
        Rules.Require(weak.Length<=count/2,"Too few clear walls. Zoom in and check the outline.");
        var result=new Pt[count];
        for (int i=0;i<count;i++)
        {
            var p=edges[(i+count-1)%count].Intersect(edges[i]);
            Rules.Require(p.Distance(points[i])<=radius*1.6 && p.X>=0 && p.X<=image.Width && p.Y>=0 && p.Y<=image.Height,
                $"Unstable corner {i+1}. Click closer to the wall or trace manually.");
            result[i]=new(p.X*1000/image.Width,p.Y*1000*image.Ratio/image.Height);
        }
        for (int i=0;i<count;i++)
        {
            int j=(i+1)%count;
            Rules.Require((result[j].X-result[i].X)*(sketch[j].X-sketch[i].X)+
                (result[j].Y-result[i].Y)*(sketch[j].Y-sketch[i].Y)>0,"A short edge collapsed. Check the corners.");
        }
        Geometry.Measure(result,true,scale);
        return new(result,edges.Min(e=>e.Hits)){Unconfirmed=weak};
    }

    // Search both endpoints along the edge normal. Average the support on
    // the centre line and its neighbours to favour a continuous stroke over
    // isolated text. Keep the original sketch through an uncertain doorway.
    static Line FitEdge(Raster image,Pt a,Pt b,int radius)
    {
        if (a.X>b.X || (a.X==b.X && a.Y>b.Y))
        {
            var reverse=FitEdge(image,b,a,radius);
            return new(reverse.B,reverse.A,reverse.Hits);
        }
        double length=a.Distance(b);
        Rules.Require(length>=10,"An edge is too short. Zoom in or trace manually.");
        double nx=(a.Y-b.Y)/length, ny=(b.X-a.X)/length;
        Pt Offset(Pt p,double t)=>new(p.X+nx*t,p.Y+ny*t);
        bool Ink(double x,double y)
        {
            if (x<0 || y<0 || x>=image.Width || y>=image.Height) return false;
            int k=4*((int)y*image.Width+(int)x);
            return image.Pixels[k]+image.Pixels[k+1]+image.Pixels[k+2]<510;
        }
        double best=double.NegativeInfinity;
        int first=0,last=0,hits=0;
        void Search(int start,int end,int range,int step)
        {
            for (int u=start-range;u<=start+range;u+=step)
            for (int v=end-range;v<=end+range;v+=step)
            {
                if (Math.Abs(u)>radius || Math.Abs(v)>radius || Math.Abs(u-v)>.25*length) continue;
                var p=Offset(a,u);
                var q=Offset(b,v);
                int support=0,near=0;
                for (int k=0;k<100;k++)
                {
                    double t=.05+.009*(k+.5);
                    double x=p.X+(q.X-p.X)*t,y=p.Y+(q.Y-p.Y)*t;
                    if (Ink(x,y)) support++;
                    if (Ink(x+nx,y+ny)) near++;
                    if (Ink(x-nx,y-ny)) near++;
                }
                double score=support+.22*near-.45*(Math.Abs(u)+Math.Abs(v))-.3*Math.Abs(u-v);
                if (score>best) { best=score; first=u; last=v; hits=support; }
            }
        }
        int stride=Math.Max(1,radius/8);
        Search(0,0,radius/stride*stride,stride);
        if (stride>1) Search(first,last,stride,1);
        return hits<40 ? new(a,b,hits) : new(Offset(a,first),Offset(b,last),hits);
    }
}
