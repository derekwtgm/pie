namespace Drywall;

public static class CeilingTools
{
    public static Trace[] Vault(Trace lid,Calibration scale,int edge,decimal run,decimal rise,decimal eave)
    {
        Rules.Require(lid.Ceiling && lid.Points.Length==4 && edge is >=0 and <4,"Select a rectangular ceiling.");
        Rules.Require(!PickedNotes.VaultPlane(lid),"This is already a vault plane. Undo the vault, or delete its planes and gables and trace the ceiling again.");
        Pt P(int i)=>lid.Points[(edge+i)%4];
        for(int i=0;i<4;i++)
        {
            var a=P(i);var b=P(i+1);var c=P(i+2);
            double dot=(a.X-b.X)*(c.X-b.X)+(a.Y-b.Y)*(c.Y-b.Y);
            // Corners clicked by hand are square to within a degree (sine .0175). The outline stays as traced.
            Rules.Require(Math.Abs(dot)<.0175*a.Distance(b)*c.Distance(b),"The corners are not square. Outline the room with Find room or Guide room, or trace each plane.");
        }
        decimal span=(decimal)P(0).Distance(P(1))*scale.Factor;
        Rules.Require(run>0 && run<span && rise>0 && eave>0 && eave+rise<=500,"Check run, rise and eave level.");
        double f=(double)(run/span);
        Pt Cut(Pt a,Pt b)=>new(a.X+(b.X-a.X)*f,a.Y+(b.Y-a.Y)*f);
        var u=Cut(P(0),P(1));var v=Cut(P(3),P(2));
        var first=lid with {Reviewed=false,Locked=false,HeightStatus=null,Points=[P(0),u,v,P(3)],RisePer12=12*rise/run,CeilingLevel=eave,
            HeightSource=$"Manual vault • eave {eave} ft • ridge {eave+rise} ft"};
        var second=first with {Id=Guid.NewGuid(),Points=[u,P(1),P(2),v],RisePer12=12*rise/(span-run)};
        first.Quantify(scale);
        second.Quantify(scale);
        return [first,second];
    }

    // What the vault dialog creates: the two planes and, when asked, the two gable faces.
    public static Trace[] VaultWithGables(Trace lid,Calibration scale,int edge,decimal run,decimal rise,decimal eave,bool gables)
    {
        var planes=Vault(lid,scale,edge,run,rise,eave);
        return gables?[..planes,..Gables(lid,scale,edge,run,rise,eave)]:planes;
    }

    // Triangular gable faces above the eave on the two end walls of a rectangular
    // vault: the same edge, run and rise as Vault. Each face is a separate wall
    // trace with a 0 / rise / 0 profile, so walls traced to the eave keep their area.
    // CeilingLevel on a gable face is the eave it stands on (used by the high work allowance and preview):
    // the eave entered for this vault, never a level stored on the ceiling earlier (0.2.3.3 defect 5.1).
    public static Trace[] Gables(Trace lid,Calibration scale,int edge,decimal run,decimal rise,decimal eave)
    {
        Rules.Require(lid.Ceiling && lid.Points.Length==4 && edge is >=0 and <4,"Select a rectangular ceiling.");
        Pt P(int i)=>lid.Points[(edge+i)%4];
        decimal span=(decimal)P(0).Distance(P(1))*scale.Factor;
        Rules.Require(run>0 && run<span && rise>0 && eave>0 && eave+rise<=500,"Check run, rise and eave level.");
        double f=(double)(run/span);
        Pt Cut(Pt a,Pt b)=>new(a.X+(b.X-a.X)*f,a.Y+(b.Y-a.Y)*f);
        Trace Face(Pt a,Pt b)=>new(Guid.NewGuid(),lid.Page,false,[a,Cut(a,b),b],rise,1,[])
            {Tops=[0,rise,0],CeilingLevel=eave,HeightSource=$"Manual gable above eave {eave:0.###} ft • rise {rise:0.###} ft",HeightStatus=HeightStatus.Low,FaceA=lid.FaceA,AssemblyReference=lid.AssemblyReference};
        var faces=new[]{Face(P(0),P(1)),Face(P(3),P(2))};
        foreach(var face in faces) face.Quantify(scale);
        return faces;
    }

    public static Trace Drop(Trace lid,int edge,decimal drop)
    {
        Rules.Require(lid.Ceiling && lid.RisePer12==0 && edge>=0 && edge<lid.Points.Length && drop>0 && drop<=500,
            "Select a flat underside and enter a positive drop.");
        return new Trace(Guid.NewGuid(),lid.Page,false,[lid.Points[edge],lid.Points[(edge+1)%lid.Points.Length]],drop,1,[])
            {HeightSource="Manual bulkhead side",FaceA=lid.FaceA,AssemblyReference=lid.AssemblyReference};
    }
}
