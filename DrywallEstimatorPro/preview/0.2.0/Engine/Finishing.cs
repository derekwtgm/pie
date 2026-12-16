namespace Drywall;

// The schedule reflects the selected contractor's operations, not an
// assertion about compliance with any manufacturer's finishing system.
public record FinishBand(int Level, decimal? LabourRate,decimal? MaterialsRate,decimal? CompoundCoverage);
public record Operation(string Name,int FromLevel,decimal PerCrewHour);
public record FinishProfile
{
    public FinishBand[] Bands {get;init;}=[];
    public Operation[] Operations {get;init;}=[];
    public decimal? FastenersPerFoot {get;init;}
    public decimal ExtraBead {get;init;}
}
public record FinishScenario(decimal? Labour,decimal? Material,decimal? CompoundPackages,
    decimal Skim,Dictionary<string,decimal> Hours);
public record FinishTakeoff(decimal Area,decimal BoardArea,decimal Factory,decimal Butt,decimal Inside,
    decimal Outside,decimal CeilingAngles,decimal Returns,decimal? Fasteners,decimal Bead)
{
    public FinishScenario For(FinishBand band,Operation[] operations)
    {
        Rules.Require(band.Level is >=0 and <=5 && (band.CompoundCoverage==null || band.CompoundCoverage>0),"Check finishing level and package coverage.");
        Rules.Rate(band.LabourRate,"Labour");
        Rules.Rate(band.MaterialsRate,"Materials");
        var hours=new Dictionary<string,decimal>();
        foreach(var op in operations)
        {
            Rules.Require(op.FromLevel is >=0 and <=5 && op.PerCrewHour>=.01m,"Check operation rate and starting level.");
            if(band.Level>=op.FromLevel) hours.Add(op.Name,(op.Name=="Boarding"?BoardArea:Area)/op.PerCrewHour);
        }
        return new(band.LabourRate*Area,band.MaterialsRate*Area,
            band.CompoundCoverage is decimal coverage?decimal.Ceiling(Area/coverage):null,
            band.Level==5?Area:0,hours);
    }

    public static FinishTakeoff Measure(Project project, FinishProfile settings)
    {
        var q=project.Calculate();
        Rules.Rate(settings.FastenersPerFoot,"Fastener rate");
        Rules.Require(settings.ExtraBead>=0,"Check extra bead length.");
        decimal factory=0,butt=0,inside=0,outside=0,angles=0,returns=0;
        foreach(var trace in project.Traces.Where(t=>!t.Ceiling))
        {
            var scale=project.Scales[trace.Page];
            var pts=trace.Points;
            bool closed=pts[0]==pts[^1];
            double signed=pts.Zip(pts.Skip(1),(a,b)=>a.X*b.Y-b.X*a.Y).Sum();
            if(closed && project.Traces.Any(c=>c.Ceiling && c.Page==trace.Page &&
                c.Points.Length==pts.Length-1 && c.Points.SequenceEqual(pts.SkipLast(1))))
                angles+=Geometry.Measure(pts,false,scale);
            foreach(var o in trace.Openings.Where(o=>o.ReturnDepth>0))
                returns+=o.Count*o.ReturnLength();
            for(int i=0;i<pts.Length-1;i++)
            {
                decimal run=trace.SegmentFeet(i,scale);
                decimal peak=Math.Max(trace.At(i),trace.At(i+1));
                foreach(int id in trace.Sides==2?new[]{trace.FaceA[^1],trace.FaceB[^1]}:new[]{trace.FaceA[^1]})
                {
                    var board=id==0?new Board("Default",project.Terms.Width,project.Terms.Length,null):project.Catalogue[id-1];
                    var plan=Layout.Compare(run,peak,board);
                    bool h=plan.Horizontal<=plan.Vertical;
                    decimal along=h?run:peak,depth=h?peak:run;
                    factory+=(decimal.Ceiling(depth/board.Width)-1)*along;
                    butt+=(decimal.Ceiling(along/board.Length)-1)*depth;
                }
                if(!closed || signed==0) continue;
                Pt a=pts[i==0?pts.Length-2:i-1],b=pts[i],c=pts[i+1];
                var turn=((b.X-a.X)*(c.Y-b.Y)-(b.Y-a.Y)*(c.X-b.X))*signed;
                if(turn==0) continue;
                if(turn>0 || trace.Sides==2) inside+=trace.At(i);
                if(turn<0 || trace.Sides==2) outside+=trace.At(i);
            }
        }
        decimal boardArea=q.Materials.Sum(m=>m.Area);
        return new(q.Area.Installed,boardArea,factory,butt,inside,outside,angles,returns,
            settings.FastenersPerFoot is decimal rate?decimal.Ceiling(boardArea*rate):null,
            outside+returns+settings.ExtraBead);
    }
}
