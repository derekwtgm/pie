namespace Drywall;

public record OpeningFinding(int Page, Pt Center, Pt Mark, int SchedulePage, string Kind,
    string Tag, string? Style, decimal Width, decimal Height, decimal? Sill, bool Strong,
    bool NeedsWall, string Evidence)
{
    public override string ToString()=>
        $"p{Page} • {Kind} {Tag} {Style} • {Width:0.###} × {Height:0.###} ft • "+
        (NeedsWall?"Check span or partition":Strong?"Suggested":"Review")+$" • schedule p{SchedulePage}";

    // Only offer a location when the whole width lies on a unique nearby
    // segment. Never move a deduction silently to an adjacent wall.
    public (int Segment,decimal Offset)? Locate(Trace trace,Calibration scale)
    {
        if(trace.ArcThrough!=null || trace.Ceiling || trace.Page!=Page || Height+(Sill??0)>trace.Height) return null;
        (int,decimal)? result=null;
        double f=(double)scale.Factor;
        for(int i=0;i<trace.Points.Length-1;i++)
        {
            Pt a=trace.Points[i],b=trace.Points[i+1];
            double len=a.Distance(b),dx=(b.X-a.X)/len,dy=(b.Y-a.Y)/len;
            double x=Center.X-a.X,y=Center.Y-a.Y;
            if(Math.Abs(x*dy-y*dx)*f>.75) continue;
            decimal offset=decimal.Round((decimal)((x*dx+y*dy)*f)-Width/2,6);
            if(offset<0 || offset+Width>trace.SegmentFeet(i,scale)) continue;
            if(result.HasValue) return null;
            result=(i,offset);
        }
        return result;
    }
}
