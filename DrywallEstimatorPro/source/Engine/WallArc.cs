namespace Drywall;

// One independently measured circular wall face. Length and offsets are
// analytical. Only the on-screen polyline is sampled.
public readonly record struct WallArc(Pt Centre,double Radius,double Start,double Sweep)
{
    public static WallArc Through(Pt a,Pt via,Pt b)
    {
        a.Check(); via.Check(); b.Check();
        double ux=via.X-a.X, uy=via.Y-a.Y, vx=b.X-a.X, vy=b.Y-a.Y;
        double u=ux*ux+uy*uy, v=vx*vx+vy*vy, det=2*(ux*vy-uy*vx);
        Rules.Require(Math.Min(a.Distance(via),Math.Min(via.Distance(b),a.Distance(b)))>.001 &&
            Math.Abs(det)>1e-5*Math.Max(u,v),"Mark three distinct points on a circular wall. Use Wall for straight runs.");
        var c=new Pt(a.X+(u*vy-v*uy)/det,a.Y+(v*ux-u*vx)/det);
        double start=Math.Atan2(a.Y-c.Y,a.X-c.X);
        double end=Math.Atan2(b.Y-c.Y,b.X-c.X);
        double sweep=end-start;
        if (det>0 && sweep<0) sweep+=Math.Tau;
        if (det<0 && sweep>0) sweep-=Math.Tau;
        Rules.Require(Math.Abs(sweep)>=.01,"Arc is nearly straight. Use Wall or move the middle marker.");
        var arc=new WallArc(c,a.Distance(c),start,sweep);
        arc.CheckBounds(100000);
        return arc;
    }

    public Pt At(double fraction) => new(Centre.X+Radius*Math.Cos(Start+Sweep*fraction),
        Centre.Y+Radius*Math.Sin(Start+Sweep*fraction));

    public void CheckBounds(double maxY)
    {
        // Axis extrema may lie outside the sheet even if all three
        // clicked points lie inside it.
        for (int i=-6;i<=6;i++)
        {
            double t=(i*Math.PI/2-Start)/Sweep;
            if (t<0 || t>1) continue;
            var p=At(t);
            Rules.Require(p.X>=-1e-7 && p.X<=1000+1e-7 && p.Y>=-1e-7 && p.Y<=maxY+1e-7,
                "The curve leaves the page. Check the middle marker.");
        }
    }

    public decimal Feet(Calibration scale)
    {
        decimal feet=decimal.Round((decimal)(Radius*Math.Abs(Sweep))*scale.Factor,8,MidpointRounding.AwayFromZero);
        Rules.Require(feet is >0 and <=1000000000,"Check the arc and drawing scale.");
        return feet;
    }

    public Pt[] Display(double from=0,double to=1)
    {
        int count=Math.Max(2,(int)Math.Ceiling(Math.Abs(Sweep*(to-from))*48));
        var points=new Pt[count+1];
        for (int i=0;i<=count;i++) points[i]=At(from+(to-from)*i/count);
        return points;
    }
}
