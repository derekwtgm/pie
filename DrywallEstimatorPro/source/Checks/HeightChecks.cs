using Drywall;
using System.Text.Json;

// 0.2.3.1: drawing height recognition, room association, conflicts, locks,
// gables and the optional high work allowance.
static class HeightChecks
{
    static HeightNote? One(string line)=>Vertical.Read(4,line).SingleOrDefault();

    public static void Run(Action<string,bool> test,Action<string,Action> reject)
    {
        // Recognition of printed forms. Each line must give exactly this surface and value.
        (string Line,string Surface,decimal Feet)[] forms=[
            ("9'-0\" CLG","Ceiling",9),("CLG. HT. 8'-0\"","Ceiling",8),("CLG @ 9'-0\"","Ceiling",9),
            ("CEILING: 2700 MM","Ceiling",2700/304.8m),("10' CEILING","Ceiling",10),("8'-1 1/8\" CLG HT","Ceiling",8.09375m),
            ("2440 MM CLG","Ceiling",2440/304.8m),("CEILING HEIGHT = 2.7 M","Ceiling",2.7m/.3048m),("8′-6½″ CLG","Ceiling",8.5m+.5m/12),
            ("FIN. CLG. 9'-6\"","Ceiling",9.5m),("T.O. PLATE 9'-1 1/8\"","Plate",9.09375m),("TOP OF PLATE 109'-1 1/8\"","Plate",109.09375m),
            ("PLATE HT. 8'-1\"","Plate",8+1/12m),("T/O PLATE EL. 10'-1 1/8\"","Plate",10.09375m),("BULKHEAD @6'9\"","Bulkhead",6.75m),
            ("B/H 7'-6\" A.F.F.","Bulkhead",7.5m),("DROPPED CLG 8'-0\"","Bulkhead",8),("7'-0\" SOFFIT","Bulkhead",7),
            ("SUSP. CLG 9'-0\"","Acoustic",9),("ACT CLG @ 10'-0\"","Acoustic",10),("U/S JOISTS 9'-6\"","Structure",9.5m),
            ("UNDERSIDE OF ROOF FRAMING 31.527","Structure",31.527m/.3048m),("U/S STRUCTURE 14'-0\" A.F.F.","Structure AFF",14),
            ("LEVEL 2 (SUB-FLOOR) 24.866","Level",24.866m/.3048m),("LEVEL 02 EL. 110.560","Level",110.56m/.3048m),
            ("Level 2 sub-floor 24.87 m","Level",24.87m/.3048m),("MAIN FLOOR 100'-0\"","Level",100),("FIN. FLR. 0'-0\"","Floor",0),
            ("T.O. WALL 12'-0\" A.F.F.","Top AFF",12),("WALL HT: 16'-0\"","Wall",16),("PARTITION HEIGHT 14'-0\"","Wall",14),
            ("T.O. SUBFLOOR 1'-2 7/8\"","Floor",1+2.875m/12),("FFL +0'-0\"","Floor",0),("floor-to-ceiling height 8'-0\"","Ceiling",8),("FLR TO CLG 9'-0\"","Ceiling",9)];
        foreach(var (line,surface,feet) in forms)
        {
            var n=One(line);
            test($"Reads {line} as {surface} {feet:0.####}",n!=null && n.Surface==surface && Math.Abs(n.Feet-feet)<.0000001m && n.Page==4);
        }
        var room=One("BEDROOM 2 9'-0\" CLG");
        test("Room tag keeps the room name",room is {Surface:"Ceiling",Feet:9,Room:"BEDROOM 2"});
        test("Room tag with size",One("BEDROOM 12'-0\" X 11'-6\" 9'-0\" CLG") is {Feet:9,Room:"BEDROOM"} && One("12'-0\" X 14'-0\" 9'-0\" CLG") is {Feet:9,Room:null});
        test("Typical ceiling note",One("9'-0\" CLG TYP.")!.General && One("CLG 9'-0\" U.N.O.")!.General && !One("9'-0\" CLG")!.General);
        test("Metre datum is flagged as assumed",One("LEVEL 3 27.917")!.Unit=="m assumed" && One("Level 3 27.917 m")!.Unit==null);
        test("Level name kept",One("LEVEL 2 (SUB-FLOOR) 24.866")!.Level=="LEVEL 2");
        (string Line,string Surface,decimal Rise)[] slopes=[("6:12 VAULTED CLG","Slope",6),("SLOPED CLG 4 IN 12","Slope",4),
            ("CLG SLOPE 2 1/2:12","Slope",2.5m),("ROOF PITCH 8/12","Roof slope",8),("CATHEDRAL CEILING 12:12","Slope",12)];
        foreach(var (line,surface,rise) in slopes)
        {
            var n=One(line);
            test($"Slope {line}",n!=null && n.Surface==surface && n.Rise==rise && n.Feet==0);
        }
        var degrees=One("Level 3 roof, 10°");
        test("Roof in degrees",degrees is {Surface:"Roof slope"} && Math.Abs((double)degrees.Rise!.Value-12*Math.Tan(Math.PI/18))<1e-4);
        test("Vault note",One("VAULTED CEILING")?.Surface=="Vault" && One("OPEN TO BELOW")?.Surface=="Open to below");
        foreach(var line in new[]{"12'-0\" X 14'-0\"","CLG 9","CEILING FAN","SEE 3/A5.1 FOR CLG","WINDOW 3'-0\" X 5'-0\"","CLG 9'-14\"",
            "LEVEL 2","LEVEL 2 24","CLG 250'-0\"","3:12","CEILING 24.866","STAIR 7 3/4\" RISER","9'-0\"",
            "CLG 9'-0\" OR 10'-0\"","WALL HT 10 CM","DIMENSION 1:12 SLOPE MAX RAMP 100'-0\""})
            test("Ignores "+line,One(line)==null);

        // Label and value printed as separate pieces are joined by position.
        TextPiece P(string s,double x,double y,double size=2)=>new(s,new(x,y),size);
        var joined=Vertical.Read(1,[P("T.O. PLATE",100,100),P("9'-1 1/8\"",100,104),P("12'-0\"",100,200)],"BUILDING SECTION").ToList();
        test("Marker over value",joined.Count==1 && joined[0] is {Surface:"Plate",Feet:9.09375m} && joined[0].At==new Pt(100,100));
        var side=Vertical.Read(1,[P("CLG HT",50,50),P("8'-0\"",62,50)],"").Single();
        test("Label beside value",side.Feet==8 && side.Surface=="Ceiling");
        var two=Vertical.Read(1,[P("T.O. PLATE",100,100),P("FIN. FLR.",100,300),P("0'-0\"",100,304),P("9'-1 1/8\"",100,104)],"").OrderBy(n=>n.Feet).ToList();
        test("Nearest value wins",two.Count==2 && two[0] is {Surface:"Floor",Feet:0} && two[1] is {Surface:"Plate",Feet:9.09375m});
        test("Distant value on the same line not joined",!Vertical.Read(1,[P("CLG HT",50,50),P("8'-0\"",100,50)],"").Any());
        var twice=Blueprint.PageHeights(2,[P("9'-0\" CLG",60,80),P("9'-0\" CLG",60,80),P("9'-0\" CLG",300,80)],"LEVEL 2 FLOOR PLAN");
        test("Overprinted duplicates removed, separate notes kept",twice.Count()==2 && twice.All(n=>n.Level=="LEVEL 2"));
        test("Page naming two storeys lends none",Blueprint.PageHeights(2,[P("9'-0\" CLG",60,80)],"LEVEL 2 PLAN LEVEL 3 PLAN").Single().Level==null);
        test("Far value not joined",!Vertical.Read(1,[P("CLG HT",50,50),P("8'-0\"",50,80)],"").Any());
        test("Sheet type",Vertical.SheetType("A3.1 BUILDING SECTION")=="BUILDING SECTION");
        var datums=Vertical.Intervals([One("LEVEL 2 24.866")!,One("LEVEL 3 27.917")!,One("GROUND FLOOR 21.939")!]).ToList();
        test("Storey intervals",datums.Count==2 && Math.Abs(datums[1].Feet-3.051m/.3048m)<.0001m && datums[0].From=="GROUND FLOOR");

        // Room association and status.
        Calibration scale=new(new(0,0),new(100,0),10);
        Pt[] square=[new(0,0),new(120,0),new(120,160),new(0,160)];
        var lid=new Trace(Guid.NewGuid(),1,true,square,0,1,[]){ScannedRoom="BEDROOM 2"};
        var wall=new Trace(Guid.NewGuid(),1,false,[new(0,0),new(120,0)],8,1,[]){ScannedRoom="BEDROOM 2"};
        var other=new Trace(Guid.NewGuid(),1,false,[new(300,0),new(400,0)],8,1,[]);
        Project job=new Project{Name="Heights",Drawing="a",Pages=3}.Calibrate(1,scale).Add(lid).Add(wall).Add(other);
        string? Storey(int page)=>page is 1 or 2?"LEVEL 2":null;
        HeightNote At(string line,double x,double y,int page=1)=>One(line)! with {Page=page,At=new Pt(x,y)};
        var inRoom=At("9'-0\" CLG",60,80);
        var outside=At("10'-0\" CLG",500,500);
        var p1=HeightResolver.Propose(lid,job.Traces,[inRoom,outside],Storey);
        test("Note inside the room",p1 is {Status:HeightStatus.Medium,Feet:9,Method:"Direct note"} && p1.Sources.Single()==inRoom);
        var schedule=One("BEDROOM 2 9'-0\" CLG")! with {Page=2,Level="LEVEL 2"};
        test("Second sheet agrees",HeightResolver.Propose(lid,job.Traces,[inRoom,schedule],Storey).Status==HeightStatus.High);
        test("Two notes on one sheet stay medium",HeightResolver.Propose(lid,job.Traces,[inRoom,At("CLG HT 9'-0\"",30,30)],Storey).Status==HeightStatus.Medium);
        test("Other storey ignored",HeightResolver.Propose(lid,job.Traces,[schedule with {Level="LEVEL 3"}],Storey).Status==HeightStatus.Missing);
        var clash=HeightResolver.Propose(lid,job.Traces,[inRoom,One("BEDROOM 2 8'-6\" CLG")! with {Page=2,Level="LEVEL 2"}],Storey);
        test("Conflict shows both and sets nothing",clash.Status==HeightStatus.Conflict && clash.Feet==null && clash.Sources.Length==2 && clash.Explanation.Contains("8.5 ft") && !clash.Applicable);
        test("Outside notes are missing",HeightResolver.Propose(lid,job.Traces,[outside],Storey) is {Status:HeightStatus.Missing,Feet:null});
        var w=HeightResolver.Propose(wall,job.Traces,[inRoom],Storey);
        test("Wall inferred from drywall ceiling",w is {Status:HeightStatus.Low,Feet:9,Method:"Inferred"});
        var wd=HeightResolver.Propose(wall,job.Traces,[inRoom,At("WALL HT 10'-0\"",50,50)],Storey);
        test("Wall note outranks ceiling",wd is {Status:HeightStatus.Medium,Feet:10});
        test("Wall outside the room is missing",HeightResolver.Propose(other,job.Traces,[inRoom],Storey).Status==HeightStatus.Missing);
        var act=HeightResolver.Propose(wall,job.Traces,[At("ACT CLG 9'-0\"",50,50)],Storey);
        test("Acoustic ceiling never sets a wall",act.Status==HeightStatus.Missing && act.Explanation.Contains("Acoustic"));
        var tile=HeightResolver.Propose(lid,job.Traces,[At("SUSP. CLG 8'-0\"",50,50)],Storey);
        test("Acoustic ceiling flagged on ceiling",tile.Status==HeightStatus.Missing && tile.Explanation.Contains("does not say whether it is acoustic tile or drywall"));
        var typical=At("9'-0\" CLG TYP.",900,900);
        test("Typical note is low",HeightResolver.Propose(lid,job.Traces,[typical],Storey) is {Status:HeightStatus.Low,Feet:9,Method:"Typical note"});
        var mixed=HeightResolver.Propose(lid,job.Traces,[typical,At("10'-0\" CLG",50,50)],Storey);
        test("Room note overrides typical",mixed is {Status:HeightStatus.Medium,Feet:10} && mixed.Explanation.Contains("overridden"));
        test("Typical note on another page ignored",HeightResolver.Propose(lid,job.Traces,[typical with {Page=2}],Storey).Status==HeightStatus.Missing);
        var vaulted=HeightResolver.Propose(lid,job.Traces,[inRoom,At("6:12 VAULTED CLG",40,40)],Storey);
        test("Slope note sets rise",vaulted.Rise==6 && vaulted.Feet==9);
        test("Plate is inferred and flagged",HeightResolver.Propose(wall,job.Traces,[At("T.O. PLATE 9'-1 1/8\"",50,50)],Storey) is {Status:HeightStatus.Low,Feet:9.09375m});
        test("Geodetic structure not used as a wall height",HeightResolver.Propose(wall,job.Traces,[At("U/S JOISTS 31.527",50,50)],Storey).Status==HeightStatus.Missing);
        test("Bulkhead flagged",HeightResolver.Propose(lid,job.Traces,[inRoom,At("BULKHEAD @7'-0\"",50,50)],Storey).Explanation.Contains("Bulkhead at 7"));
        var closed=new Trace(Guid.NewGuid(),3,false,[new(0,0),new(50,0),new(50,50),new(0,50),new(0,0)],8,1,[]);
        test("Closed wall run is a room",HeightResolver.Propose(closed,[closed],[At("WALL HT 9'-0\"",25,25,3)],_=>null).Feet==9);

        var locked=lid with {Locked=true,CeilingLevel=8};
        test("Locked is confirmed",HeightResolver.Propose(locked,job.Traces,[inRoom],Storey) is {Status:HeightStatus.Confirmed,Feet:8});
        var proposals=HeightResolver.ProposeAll(job,[inRoom,At("WALL HT 10'-0\"",50,50)],Storey);
        var skipped=new List<string>();
        var applied=HeightResolver.Apply(job,proposals,skipped);
        var aw=applied.Traces.Single(t=>t.Id==wall.Id);
        test("Apply sets wall height and status",aw is {Height:10,HeightStatus:HeightStatus.Medium} && aw.HeightSource!.StartsWith("Medium confidence • Direct note"));
        test("Apply sets ceiling level",applied.Traces.Single(t=>t.Id==lid.Id).CeilingLevel==9);
        test("Apply leaves missing alone",applied.Traces.Single(t=>t.Id==other.Id) is {Height:8,HeightStatus:null});
        test("Applied area recalculated",applied.Calculate().Area.Net==job.Calculate().Area.Net+12*2);
        var lockedJob=job with {Traces=job.Traces.Select(t=>t.Id==wall.Id?t with {Locked=true}:t).ToArray()};
        skipped.Clear();
        var kept=HeightResolver.Apply(lockedJob,HeightResolver.ProposeAll(job,[At("WALL HT 10'-0\"",50,50)],Storey),skipped);
        test("Apply never changes locked",kept.Traces.Single(t=>t.Id==wall.Id).Height==8 && skipped.Single().Contains("locked"));
        var profiled=job with {Traces=job.Traces.Select(t=>t.Id==wall.Id?t with {Height=12,Tops=[8,12]}:t).ToArray()};
        skipped.Clear();
        test("Apply skips profiled walls",HeightResolver.Apply(profiled,HeightResolver.ProposeAll(job,[At("WALL HT 10'-0\"",50,50)],Storey),skipped)
            .Traces.Single(t=>t.Id==wall.Id).Tops!.Length==2 && skipped.Single().Contains("variable profile"));
        var door=new Opening(3,8,1){Shape=OpeningShape.FullHeight};
        var full=job with {Traces=job.Traces.Select(t=>t.Id==wall.Id?t with {Openings=[door]}:t).ToArray()};
        skipped.Clear();
        test("Apply skips a change the wall cannot take",HeightResolver.Apply(full,HeightResolver.ProposeAll(full,[At("WALL HT 10'-0\"",50,50)],Storey),skipped)
            .Traces.Single(t=>t.Id==wall.Id).Height==8 && skipped.Single().Contains("full-height"));
        var marked=HeightResolver.Mark(job with {Traces=job.Traces.Select(t=>t.Id==other.Id?t with {HeightSource="Manual"}:t).ToArray()},
            [clash,HeightResolver.Propose(wall,job.Traces,[],Storey),HeightResolver.Propose(other,job.Traces,[],Storey)]);
        test("Conflict recorded without changing the height",marked.Traces.Single(t=>t.Id==lid.Id) is {HeightStatus:HeightStatus.Conflict,CeilingLevel:null});
        test("Missing recorded only where no source exists",marked.Traces.Single(t=>t.Id==wall.Id) is {HeightStatus:HeightStatus.Missing,Height:8}
            && marked.Traces.Single(t=>t.Id==other.Id).HeightStatus==null);
        test("Locked never marked",HeightResolver.Mark(job with {Traces=job.Traces.Select(t=>t with {Locked=true}).ToArray()},[clash]).Traces.All(t=>t.HeightStatus==null));
        test("Conflicts never applied",HeightResolver.Apply(job,[clash]).Traces.Single(t=>t.Id==lid.Id).CeilingLevel==null);

        // Saved data: new fields round-trip; projects saved without them load unchanged.
        var saved=JsonSerializer.Deserialize<Project>(JsonSerializer.Serialize(lockedJob with {Traces=lockedJob.Traces.Select(t=>t with {HeightStatus=HeightStatus.High}).ToArray()}))!;
        test("Lock and status persist",saved.Traces.Single(t=>t.Id==wall.Id) is {Locked:true,HeightStatus:HeightStatus.High});
        var legacy=JsonSerializer.Deserialize<Trace>("""{"Id":"6f1c2b9e-0000-4000-8000-000000000001","Page":1,"Ceiling":false,"Points":[{"X":0,"Y":0},{"X":100,"Y":0}],"Height":9,"Sides":2,"Openings":[],"HeightSource":"Manual"}""")!;
        test("Older trace loads unlocked without status",legacy is {Locked:false,HeightStatus:null,Height:9,HeightSource:"Manual"});

        // A database written by the published 0.2.3 build opens with every project intact.
        var fixture=Path.Combine(Path.GetTempPath(),"dep-0.2.3-"+Guid.NewGuid()+".db");
        File.Copy(Path.Combine(AppContext.BaseDirectory,"Projects-0.2.3.db"),fixture);
        try
        {
            var old=new Store(fixture);
            var entry=old.List().Single();
            var restored=old.Load(entry.Id);
            var e=restored.Calculate();
            test("0.2.3 database lists its project",entry.Name=="Saved by 0.2.3" && entry.Customer=="Compatibility");
            test("0.2.3 quantities unchanged",e.Area.Installed==1562.41252584m && e.Area.Net==1027.75m && e.Area.Ceiling==534.66252584m && e.Sheets==54 && e.Total==2165.50m);
            test("0.2.3 heights and sources kept",restored.Traces.Length==5 && restored.Traces.Count(t=>t.HeightSource!=null)==5 &&
                restored.Traces.Single(t=>t.Tops!=null).Tops!.SequenceEqual([8m,12m]) && restored.Traces.Single(t=>t.Ceiling && t.RisePer12==0).CeilingLevel==9);
            test("0.2.3 traces load unlocked without status",restored.Traces.All(t=>!t.Locked && t.HeightStatus==null));
            using(var pdf=new MemoryStream()){old.Extract(entry.Id,pdf);test("0.2.3 drawing intact",pdf.Length>4 && restored.Pages==2);}
            var upgraded=restored with {Traces=restored.Traces.Select(t=>t.Ceiling?t:t with {Locked=true,HeightStatus=HeightStatus.Confirmed}).ToArray()};
            old.Save(upgraded);
            var back=new Store(fixture).Load(entry.Id);
            test("Upgraded project saves and reopens",back.Traces.Count(t=>t.Locked)==2 && back.Calculate().Total==e.Total);
        }
        finally{File.Delete(fixture);}

        // Gables: example B as vault planes plus two triangular faces above the eave.
        var box=new Trace(Guid.NewGuid(),1,false,[new(0,0),new(120,0),new(120,160),new(0,160),new(0,0)],8,1,[]);
        var top=new Trace(Guid.NewGuid(),1,true,[new(0,0),new(120,0),new(120,160),new(0,160)],0,1,[]);
        var planes=CeilingTools.Vault(top,scale,0,6,3,8);
        var gables=CeilingTools.Gables(top,scale,0,6,3,8);
        test("Gable faces 18 sf each",gables.All(g=>g.Quantify(scale).Net==18) && gables.All(g=>g.Tops!.SequenceEqual([0m,3m,0m])));
        var b=box.Quantify(scale)+gables[0].Quantify(scale)+gables[1].Quantify(scale)+planes[0].Quantify(scale)+planes[1].Quantify(scale);
        test("Example B with gable tool",b.Gross==484 && decimal.Round(b.Installed,2)==698.66m);
        var lean=CeilingTools.Gables(top,scale,0,4,3,8);
        test("Off-centre ridge gable",lean.All(g=>g.Quantify(scale).Net==18) && lean[0].Points[1].Distance(new Pt(40,0))<1e-9);
        reject("Gable ridge outside",()=>CeilingTools.Gables(top,scale,0,12,3,8));
        reject("Gable on a wall",()=>CeilingTools.Gables(box,scale,0,6,3,8));
        var gjob=new Project{Name="Gable",Drawing="a",Pages=1}.Calibrate(1,scale).Add(box).Add(gables[0]).Add(gables[1]).Add(planes[0]).Add(planes[1]);
        var ge=gjob.Calculate();
        test("Gables reach the board order",decimal.Round(ge.Area.Installed,2)==698.66m && decimal.Round(ge.Materials.Sum(x=>x.Area),2)==698.66m && ge.Sheets>=decimal.Ceiling(698.66m/32));

        // High work allowance: blank by default, configurable, never assumed.
        var tall=new Trace(Guid.NewGuid(),1,false,[new(0,0),new(100,0)],14,1,[]);
        var low=new Trace(Guid.NewGuid(),1,false,[new(0,200),new(100,200)],8,1,[]);
        var hjob=new Project{Name="High",Drawing="a",Pages=1,Terms=new(Method:Pricing.Markup,LabourCost:1)}.Calibrate(1,scale).Add(tall).Add(low);
        test("No allowance by default",hjob.Calculate().Direct==220 && hjob.Calculate().HighArea==0);
        var priced=hjob with {Extras=new JobCosts{HighRate=.5m,HighAbove=10}};
        test("High area counts tall walls only",priced.Calculate().HighArea==140);
        test("High allowance added",priced.Calculate().Direct==220+70);
        test("High ceiling counted",(priced with {Traces=[..priced.Traces,new Trace(Guid.NewGuid(),1,true,[new(0,300),new(100,300),new(100,400)],0,1,[]){CeilingLevel=12}]}).Calculate().HighArea==140+50);
        reject("High rate without a height",()=>(hjob with {Extras=new JobCosts{HighRate=.5m}}).Calculate());
        reject("High rate with Level 4 rate pricing",()=>(priced with {Terms=new()}).Calculate());
        test("Threshold alone counts area without cost",(hjob with {Extras=new JobCosts{HighAbove=10}}).Calculate() is {HighArea:140,Direct:220});
        // 0.2.3.2 high work methods (P8). One method per job; all amounts entered, none assumed.
        JobCosts Mode(string m,decimal? rate=null,decimal? fixedAmount=null,decimal? percent=null,decimal above=10)=>
            new(){HighMode=m,HighRate=rate,HighFixed=fixedAmount,HighPercent=percent,HighAbove=above};
        test("P8 whole surface is the default method",HighWork.Mode(new JobCosts())==HighWork.Whole && (hjob with {Extras=Mode(HighWork.Whole,.5m)}).Calculate().Direct==290);
        var above=hjob with {Extras=Mode(HighWork.Above,.5m)};
        test("P8 area above the height: 10 ft run, 14 ft wall, above 10 ft = 40 sf",above.Calculate() is {HighArea:40,Direct:240});
        var twoFaces=hjob with {Traces=[tall with {Sides=2},low],Extras=Mode(HighWork.Above,.5m)};
        test("P8 area above counts both faces",twoFaces.Calculate().HighArea==80);
        var hwGable=new Trace(Guid.NewGuid(),1,false,[new(0,0),new(100,0)],4,1,[]){CeilingLevel=8};
        test("P8 gable face measured from its eave (8 + 4 ft, above 10 = 20 sf)",HighWork.WallAbove(hwGable,scale,10)==20);
        var hwProfile=new Trace(Guid.NewGuid(),1,false,[new(0,0),new(100,0),new(200,0)],14,1,[]){Tops=[8,14,8]};
        test("P8 sloped top cut at the height: two triangles of 13.33 sf",decimal.Round(HighWork.WallAbove(hwProfile,scale,10),4)==26.6667m);
        test("P8 whole method still counts the full profiled face",hwProfile.Quantify(scale).Net==220);
        var hwDoor=new Opening(3,7,1);
        var hwWindow=new Opening(4,3,1){Sill=8};
        var hwArch=new Opening(4,12,1){Shape=OpeningShape.RoundHead};
        test("P8 opening below the height deducts nothing above",HighWork.WallAbove(tall with {Openings=[hwDoor]},scale,10)==40);
        test("P8 hwWindow crossing the height deducts its upper 1 ft (4 sf)",HighWork.WallAbove(tall with {Openings=[hwWindow]},scale,10)==36);
        test("P8 round head springing at the height deducts the half disc",Math.Abs(HighWork.WallAbove(tall with {Openings=[hwArch]},scale,10)-(40-2*2*(decimal)Math.PI/2))<.0001m);
        test("P8 small opening under its deduction minimum not deducted",HighWork.WallAbove(tall with {Openings=[hwWindow with {DeductMinimum=20}]},scale,10)==40);
        test("P8 ceiling above the height counts whole in the above method",(above with {Traces=[..above.Traces,new Trace(Guid.NewGuid(),1,true,[new(0,300),new(100,300),new(100,400)],0,1,[]){CeilingLevel=12}]}).Calculate().HighArea==40+50);
        test("P8 fixed amount added once when any surface is high",(hjob with {Extras=Mode(HighWork.Fixed,fixedAmount:150)}).Calculate() is {HighArea:140,Direct:370});
        test("P8 fixed amount not added when nothing is high",(hjob with {Extras=Mode(HighWork.Fixed,fixedAmount:150,above:20)}).Calculate() is {HighArea:0,Direct:220});
        test("P8 percentage of the job's own finishing rate on the high area (140 x 0.85 x 10%)",(hjob with {Extras=Mode(HighWork.Percent,percent:10)}).Calculate().Direct==220+11.90m);
        test("P8 percentage includes the entered hanging rate",(hjob with {Extras=Mode(HighWork.Percent,percent:10) with {HangingRate=.15m}}).Calculate().Direct==220+.15m*220+14.00m);
        reject("P8 rate and fixed amount together refused (no duplicate premium)",()=>(hjob with {Extras=Mode(HighWork.Fixed,.5m,150)}).Calculate());
        reject("P8 rate with the percentage method refused",()=>(hjob with {Extras=Mode(HighWork.Percent,.5m,percent:10)}).Calculate());
        reject("P8 percentage with the whole method refused",()=>(hjob with {Extras=Mode(HighWork.Whole,.5m,percent:10)}).Calculate());
        reject("P8 unknown method refused",()=>(hjob with {Extras=Mode("Double",.5m)}).Calculate());
        reject("P8 fixed amount without a height refused",()=>(hjob with {Extras=new JobCosts{HighMode=HighWork.Fixed,HighFixed=150}}).Calculate());
        reject("P8 percentage over 100 refused",()=>(hjob with {Extras=Mode(HighWork.Percent,percent:150)}).Calculate());
        var savedMode=System.Text.Json.JsonSerializer.Deserialize<Project>(System.Text.Json.JsonSerializer.Serialize(above))!;
        test("P8 method and amounts save and reload",savedMode.Extras is {HighMode:HighWork.Above,HighRate:.5m,HighAbove:10} && savedMode.Calculate().Direct==240);
        test("P8 no default rate, amount or percentage",new JobCosts() is {HighRate:null,HighFixed:null,HighPercent:null,HighAbove:null,HighMode:null});

        // Review findings (0.2.3.1): each case below was wrong before the fix.
        test("Elevation kept as datum, not a height",One("T.O. WALL EL. 112'-0\"") is {Surface:"Top",Unit:"elevation"} && One("CLG EL. 109'-0\"")?.Unit=="elevation");
        test("Elevation never proposed",HeightResolver.Propose(wall,job.Traces,[At("T.O. WALL EL. 112'-0\"",50,50)],Storey) is {Status:HeightStatus.Missing} &&
            HeightResolver.Propose(lid,job.Traces,[At("CLG EL. 109'-0\"",50,50)],Storey).Explanation.Contains("elevation"));
        test("Paired elevation pieces stay an elevation",Vertical.Read(1,[P("T.O. WALL",100,100),P("EL. 112'-0\"",100,104)],"").Single().Unit=="elevation");
        test("Clearance to wall is no height",One("2'-0\" TO WALL")==null && One("CL OF TOILET 1'-3\" TO WALL")==null && One("T/O WALL -2'-0\"")==null);
        test("Plain top of wall is only a low inference",HeightResolver.Propose(wall,job.Traces,[At("T/O WALL 9'-1 1/8\"",50,50)],Storey) is {Status:HeightStatus.Low,Method:"Inferred"});
        test("Top of wall above floor is direct",HeightResolver.Propose(wall,job.Traces,[At("T.O. WALL 12'-0\" A.F.F.",50,50)],Storey) is {Status:HeightStatus.Medium,Feet:12});
        test("Unit-guessed top of wall not used",HeightResolver.Propose(wall,job.Traces,[At("T.O. WALL 10.00",50,50)],Storey).Status==HeightStatus.Missing);
        test("Tiny wall height not used",HeightResolver.Propose(wall,job.Traces,[At("WALL HT 0'-6\"",50,50)],Storey).Status==HeightStatus.Missing);
        foreach(var line in new[]{"CLG (ACT) 9'-0\"","CEILING HEIGHT (ACOUSTIC TILE) 8'-6\"","CLG (T-BAR) 8'-0\"","CLG (SUSPENDED) 8'-0\"","ACT CEILING 9'-0\"","ACOUSTICAL CLG 9'-0\""})
            test("Acoustic: "+line,One(line)?.Surface=="Acoustic");
        test("Room qualifier stays a drywall ceiling",One("CLG (BEDROOM) 9'-0\"")?.Surface=="Ceiling");
        test("Roof pitch on a ceiling line is a roof slope",One("6/12 ROOF PITCH W/ FLAT CLG")?.Surface=="Roof slope" && One("FLAT CEILING BELOW 12/12 ROOF")?.Surface=="Roof slope");
        test("Two ratios on one line are ambiguous",One("SCISSOR TRUSS ROOF 8/12 CLG 4/12")==null);
        test("Date is not a slope",One("REFLECTED CEILING PLAN 3/12/26")==null);
        var flat=HeightResolver.Propose(lid,job.Traces,[inRoom,At("6/12 ROOF PITCH W/ FLAT CLG",40,40)],Storey);
        test("Roof pitch never slopes a ceiling",flat is {Feet:9,Rise:null});
        test("Applied slope is explained",vaulted.Explanation.Contains("Slope 6/12"));
        var stacked=Vertical.Read(1,[P("WALL HT",50,420,8),P("9'-0\"",50,410,8),P("CLG HT",50,400,8),P("10'-0\"",50,430,8)],"").OrderBy(n=>n.Surface).ToList();
        test("Stacked tags pair with the value below",stacked.Count==2 && stacked[0] is {Surface:"Ceiling",Feet:9} && stacked[1] is {Surface:"Wall",Feet:10});
        test("Board note label takes no height",Vertical.Read(1,[P("CLG HT",50,50),P("9'-0\"",50,54),P("GWB",50,57)],"").Single() is {Surface:"Ceiling",Feet:9});
        test("Equidistant value is not guessed",!Vertical.Read(1,[P("WALL HT",30,50,8),P("9'-0\"",50,50,8),P("CLG HT",70,50,8)],"").Any(n=>n.Feet==9));
        test("Code minimum is not a height",One("MIN. 7'-0\" CLG.")==null && One("MAX 12'-0\" CLG")==null);
        test("Existing is not a room",One("EXISTING 8'-0\" CLG") is {Feet:8,Room:null});
        test("Room names with X kept",One("BOX ROOM 9'-0\" CLG")?.Room=="BOX ROOM");
        test("Open to above is a tall space",One("OPEN TO ABOVE")?.Surface=="Open to above" &&
            HeightResolver.Propose(lid,job.Traces,[inRoom,At("OPEN TO ABOVE",40,40)],Storey).Explanation.Contains("double-height"));
        var dropSide=CeilingTools.Drop(top with {CeilingLevel=9},0,1.5m);
        var sjob=new Project{Name="Side",Drawing="a",Pages=1}.Calibrate(1,scale).Add(top with {CeilingLevel=9}).Add(dropSide);
        test("Bulkhead side not proposed",HeightResolver.ProposeAll(sjob,[At("WALL HT 9'-0\"",50,50)],_=>null).All(x=>x.Trace!=dropSide.Id));
        skipped.Clear();
        var forced=HeightResolver.Apply(sjob,[new HeightProposal(dropSide.Id,HeightStatus.Medium,9,null,"Direct note",[],"")],skipped);
        test("Bulkhead side never changed",forced.Traces.Single(t=>t.Id==dropSide.Id).Height==1.5m && skipped.Single().Contains("bulkhead"));
        var vjob=new Project{Name="Vault",Drawing="a",Pages=1}.Calibrate(1,scale).Add(planes[0]).Add(planes[1]);
        test("Vault planes not proposed",HeightResolver.ProposeAll(vjob,[At("CLG HT 9'-0\"",100,80)],_=>null).Count==0);
        var big=new Trace(Guid.NewGuid(),3,false,[new(0,0),new(400,0),new(400,300),new(0,300),new(0,0)],8,1,[]);
        var perimeter=HeightResolver.Propose(big,[big],[At("WALL HT 8'-0\" TYP",300,250,3),At("WALL HT 12'-0\"",60,60,3)],_=>null);
        test("Wall run with typical and local notes is a conflict",perimeter.Status==HeightStatus.Conflict && perimeter.Explanation.Contains("several rooms"));
        var inner=new Trace(Guid.NewGuid(),3,true,[new(20,20),new(100,20),new(100,100),new(20,100)],0,1,[]);
        test("Note counts for the smallest room around it",HeightResolver.Propose(big,[big,inner],[At("WALL HT 12'-0\"",60,60,3)],_=>null).Status==HeightStatus.Missing);
        test("Plan title sets the storey",Blueprint.PageLevel(1,"A2.2 UPPER FLOOR PLAN\nBEDROOM\nOPEN TO MAIN FLOOR BELOW")=="UPPER FLOOR" &&
            Blueprint.PageLevel(1,"MAIN FLOOR PLAN\nSEE BASEMENT PLAN A1.2")=="MAIN FLOOR" && Blueprint.PageLevel(1,"BEDROOM 8'-0\" CLG")==null);
        var office=wall with {ScannedRoom="OFFICE"};
        var ojob=job with {Traces=[..job.Traces.Where(t=>t.Id!=wall.Id),office]};
        var acoustic=HeightResolver.Propose(office,ojob.Traces,[At("ACT CLG 9'-0\"",50,50),One("OFFICE 9'-0\" CLG")! with {Page=2,Level="LEVEL 2"}],Storey);
        test("Acoustic room never infers a wall height",acoustic.Status==HeightStatus.Missing && acoustic.Explanation.Contains("acoustic or suspended ceiling is noted"));
        test("Typical note naming a room is not page-wide",HeightResolver.Propose(other,job.Traces,[At("BEDROOMS 9'-0\" CLG TYP",900,900)],Storey).Status==HeightStatus.Missing);
        var hidden=HeightResolver.Propose(wall,job.Traces,[At("WALL HT 8'-0\" TYP",900,900),At("12'-0\" CLG",60,60)],Storey);
        test("Typical wall note does not hide a room ceiling note",hidden.Status==HeightStatus.Conflict && hidden.Explanation.Contains("12 ft"));
        var vault=new Project{Name="High vault",Drawing="a",Pages=1,Terms=new(Method:Pricing.Markup,LabourCost:1),Extras=new JobCosts{HighRate=.5m,HighAbove=10}}
            .Calibrate(1,scale).Add(box).Add(CeilingTools.Vault(top,scale,0,6,6,9)[0]).Add(CeilingTools.Vault(top,scale,0,6,6,9)[1]);
        var vg=CeilingTools.Gables(top,scale,0,6,6,9);
        var withGables=vault.Add(vg[0]).Add(vg[1]).Calculate();
        test("Gable faces above the eave count as high work",withGables.HighArea==2*36 && vg.All(g=>g.CeilingLevel==9));
        test("Sloped ceilings with a low eave reported as unchecked",withGables.HighUnchecked==2);
        test("Ceiling without a level reported as unchecked",(priced with {Traces=[..priced.Traces,new Trace(Guid.NewGuid(),1,true,[new(0,300),new(100,300),new(100,400)],0,1,[])]}).Calculate() is {HighArea:140,HighUnchecked:1});
        // Forms seen on development drawings (0.2.3.1 benchmark).
        test("Room size then C.H. tag",One("BATH 7'10\"x4'4\" C.H.7'7\"") is {Surface:"Ceiling",Feet:7+7m/12,Room:"BATH"});
        var row=Vertical.Read(1,"BULKHEAD @6'9\" BULKHEAD @6'10\"").ToList();
        test("Two notes on one line",row.Count==2 && row[0].Feet==6.75m && row[1].Feet==6+10m/12);
        test("Pony and foundation walls",One("PONY WALL @2'7\"")?.Surface=="Pony wall" && One("FOUNDATION WALL @4'0\"")?.Surface=="Foundation wall");
        test("Short wall never sets a room wall",HeightResolver.Propose(wall,job.Traces,[At("PONY WALL @2'7\"",50,50)],Storey) is {Status:HeightStatus.Missing} p && p.Explanation.Contains("Short wall"));
        test("Clear height in a section",One("8'-6\" CLEAR") is {Surface:"Ceiling",Feet:8.5m} && One("3'-0\" CLEAR")==null);
        test("Reduced and floor levels",One("RL 22.000") is {Surface:"Level",Unit:"m assumed"} && One("FL 13.75")?.Surface=="Floor");
        test("Voids are open to below",One("VOID")==null && One("VOID TO")==null && One("STAIRCASE VOID")?.Surface=="Open to below" && One("VOID TO LOBBY BELOW")?.Surface=="Open to below" && One("VOID ABOVE")?.Surface=="Open to above");
        test("Slope ceiling is a vault",One("SLOPE CEILING")?.Surface=="Vault");
        test("Underside of beams and roof",One("U/S BEAMS 15.55 m")?.Surface=="Structure" && One("U/S ROOF 21.425 m")?.Surface=="Structure");
        test("Vault planes reset lock and status",CeilingTools.Vault(top with {Locked=true,HeightStatus=HeightStatus.Medium},scale,0,6,3,8).All(x=>!x.Locked && x.HeightStatus==null));
    }
}
