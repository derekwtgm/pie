namespace Drywall;

public static class CeilingTools
{
    public static Trace[] Vault(Trace lid,Calibration scale,int edge,decimal run,decimal rise,decimal eave)
    {
        Rules.Require(lid.Ceiling && lid.Points.Length==4 && edge is >=0 and <4,"Select a rectangular ceiling.");
        Pt P(int i)=>lid.Points[(edge+i)%4];
        for(int i=0;i<4;i++)
        {
            var a=P(i);var b=P(i+1);var c=P(i+2);
            double dot=(a.X-b.X)*(c.X-b.X)+(a.Y-b.Y)*(c.Y-b.Y);
            Rules.Require(Math.Abs(dot)<1e-6*a.Distance(b)*c.Distance(b),"Use a rectangle or trace individual planes.");
        }
        decimal span=(decimal)P(0).Distance(P(1))*scale.Factor;
        Rules.Require(run>0 && run<span && rise>0 && eave>0 && eave+rise<=500,"Check run, rise and eave level.");
        double f=(double)(run/span);
        Pt Cut(Pt a,Pt b)=>new(a.X+(b.X-a.X)*f,a.Y+(b.Y-a.Y)*f);
        var u=Cut(P(0),P(1));var v=Cut(P(3),P(2));
        var first=lid with {Reviewed=false,Points=[P(0),u,v,P(3)],RisePer12=12*rise/run,CeilingLevel=eave,
            HeightSource=$"Manual vault • eave {eave} ft • ridge {eave+rise} ft"};
        var second=first with {Id=Guid.NewGuid(),Points=[u,P(1),P(2),v],RisePer12=12*rise/(span-run)};
        first.Quantify(scale);
        second.Quantify(scale);
        return [first,second];
    }

    public static Trace Drop(Trace lid,int edge,decimal drop)
    {
        Rules.Require(lid.Ceiling && lid.RisePer12==0 && edge>=0 && edge<lid.Points.Length && drop>0 && drop<=500,
            "Select a flat underside and enter a positive drop.");
        return new Trace(Guid.NewGuid(),lid.Page,false,[lid.Points[edge],lid.Points[(edge+1)%lid.Points.Length]],drop,1,[])
            {HeightSource="Manual bulkhead side",FaceA=lid.FaceA,AssemblyReference=lid.AssemblyReference};
    }
}
