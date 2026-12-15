using Drywall;
using System.Text.Json;
static class InventoryChecks
{
    public static void Run(Action<string,bool> test,Action<string,Action> reject)
    {
        const string row="|A|3'-0\"|4'-6\"|SINGLEHUNG|2|VINYL|6'-8\"|LIVINGROOM|";
        var a=ScheduleSize.Parse(4,row,true).Single();
        var compact=ScheduleSize.ParseCombined(5,"|A|WINDOW|5'-0\"X4'-0\"|SLIDING|1|DOOR|2'-10\"×6'-8\"|").ToArray();
        test("combined schedule and opening style",compact.Length==2 && compact[0].Style=="SLIDING" && compact[1].WidthInches==34);
        test("reject combined invalid inches",!ScheduleSize.ParseCombined(2,"|C|WINDOW|4'-13X5'-0|").Any());
        test("reject dimension note",!ScheduleSize.ParseCombined(2,"|A|ROOM|5'-0X6'-8|").Any());
        test("head elevation less height",a.SillInches==26);
        test("no assumed sill",ScheduleSize.Parse(4,row).Single().SillInches==null);
        test("negative sill not used",ScheduleSize.Parse(4,row.Replace("6'-8","3'-0"),true).Single().SillInches==null);
        foreach(var (text,style) in new[]{("POCKETDOOR","Pocket"),("SLIDINGDOOR","Sliding"),("DOUBLEDOORS","Double"),
            ("OVERHEADGARAGEDOOR","Overhead"),("BI-FOLDDOOR","Bifold"),("ARCHWAY","Archway"),("FULLHEIGHTOPENING","Full height")})
            test(style+" schedule",ScheduleSize.Parse(2,$"|D1|{text}|3'-0|7'-0|").Single().Style==style);
        var scale=new Calibration(new(0,0),new(100,0),10);
        var door=new ScheduleSize(2,"Door","1",36,84);
        var image=new Raster(Enumerable.Repeat((byte)255,1000*400*4).ToArray(),1000,400,.4);
        Space first=new([new(0,100),new(100,100),new(100,200),new(0,200)],100,[new(0,2,3)]);
        Space second=new([new(0,0),new(100,0),new(100,95),new(0,95)],95,[new(2,5,3)]);
        var survey=OpeningSurvey.Inspect([first,second],scale,8,[new("1",new(35,101))],[door],image);
        test("opposite faces one physical opening",survey.Physical.Length==1 && survey.Faces.Length==2);
        var saved=survey.Findings(1);
        var project=new Project{Findings=saved};
        test("inventory survives project JSON",JsonSerializer.Deserialize<Project>(JsonSerializer.Serialize(project))!.Findings.Single()==saved[0]);
        test("recalibration clears stale findings",project.Calibrate(1,scale).Findings.Length==0);
        var trace=new Trace(Guid.NewGuid(),1,false,first.Corners[..2],8,1,[]);
        test("locate near wall",saved[0].Locate(trace,scale)==(0,2m));
        test("locate reversed wall",saved[0].Locate(trace with {Points=trace.Points.Reverse().ToArray()},scale)==(0,5m));
        test("ignore other page",saved[0].Locate(trace with {Page=2},scale)==null);
        test("no automatic cost",trace.Quantify(scale).Net==80);
        var arch=new Opening(4,8,1){Shape=OpeningShape.RoundHead,ReturnDepth=.5m};
        var q=(trace with {Openings=[arch]}).Quantify(scale);
        test("semicircular area",Math.Abs(q.Deduction-30.2831853m)<.00001m);
        test("curved return",Math.Abs(q.Returns-9.14159265m)<.00001m);
        reject("impossible arch",()=> (trace with {Openings=[arch with {Height=1}]}).Quantify(scale));
        var full=arch with {Shape=OpeningShape.FullHeight};
        test("full opening lacks head",(trace with {Openings=[full]}).Quantify(scale).Returns==8);
        reject("partial full-height opening",()=> (trace with {Openings=[full with {Height=7}]}).Quantify(scale));
        test("interior window tag",OpeningPlacement.ProjectWindows([first with {Gaps=[]}],scale,[new("A",new(35,106))],[a])[0].Gaps.Length==1);
        test("deep interior tag ignored",OpeningPlacement.ProjectWindows([first],scale,[new("A",new(75,119))],[a])[0].Gaps.Length==1);
    }
}
