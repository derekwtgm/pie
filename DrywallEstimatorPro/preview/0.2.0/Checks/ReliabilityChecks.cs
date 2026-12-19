using Drywall;

// 0.2.3.2: defects reported against 0.2.3.1 and order independence.
static class ReliabilityChecks
{
    static async Task<List<HeightNote>> Scan(string file)
    {
        using var doc=await Blueprint.Open(s=>{using var f=File.OpenRead(file);f.CopyTo(s);});
        var (notes,_,_,_)=await doc.Heights(null,CancellationToken.None);
        return notes;
    }
    static string Key(HeightNote n)=>$"{n.Page}|{n.Surface}|{n.Feet}|{n.Rise}|{n.Room}|{n.Level}|{n.General}|{n.Line}|{n.At}";

    // A 12 x 16 ft room drawn at 30 page units per foot, with a 9 ft ceiling note and the given notes.
    public static readonly Calibration Scale=new(new(200,150),new(680,150),16);
    public static Trace Room(bool ceiling=true)=>new(Guid.NewGuid(),1,ceiling,[new(200,150),new(680,150),new(680,510),new(200,510)],9,1,[]);

    public static async Task Run(Action<string,bool> test,string folder)
    {
        // 5.1 Two visually identical drawings whose slope notes are stored in a different order.
        (string,double,double,double)[] items=[("BEDROOM",300,260,12),("9'-0\" CLG",300,300,12),("SLOPED CLG 4/12",300,340,12),("SLOPED CLG 8/12",300,380,12)];
        string a=Path.Combine(folder,"slope-a.pdf"),b=Path.Combine(folder,"slope-b.pdf");
        Documents.WriteText(a,1000,750,items);
        Documents.WriteText(b,1000,750,items.Reverse());
        var na=await Scan(a);var nb=await Scan(b);
        test("Both slope drawings read the same notes in any storage order",na.Count==3 && na.Select(Key).Order().SequenceEqual(nb.Select(Key).Order()));
        var room=Room();
        var job=new Project{Name="Slope",Drawing="slope.pdf",Pages=1,Scales=new(){[1]=Scale},Traces=[room]};
        HeightProposal pa=HeightResolver.Propose(room,job.Traces,na,_=>null),pb=HeightResolver.Propose(room,job.Traces,nb,_=>null);
        var ra=HeightResolver.Apply(job,[pa]).Calculate();var rb=HeightResolver.Apply(job,[pb]).Calculate();
        Console.WriteLine($"INFO  slope drawing A: {pa.Status} rise {pa.Rise} area {ra.Area.Ceiling:0.00} sheets {ra.Sheets} labour {ra.FinishSale}; drawing B: {pb.Status} rise {pb.Rise} area {rb.Area.Ceiling:0.00} sheets {rb.Sheets} labour {rb.FinishSale}");
        test("Contradictory slopes give a Conflict",pa.Status==HeightStatus.Conflict && pb.Status==HeightStatus.Conflict);
        test("Neither slope is chosen",pa.Rise==null && pb.Rise==null && pa.Feet==null && !pa.Applicable);
        test("Conflict lists both slope notes",pa.Sources.Count(x=>x.Surface=="Slope")==2 && pa.Explanation.Contains("4/12") && pa.Explanation.Contains("8/12"));
        test("Same proposal whatever the storage order",pa.Status==pb.Status && pa.Explanation==pb.Explanation && pa.Sources.Select(Key).SequenceEqual(pb.Sources.Select(Key)));
        var ea=HeightResolver.Apply(job,[pa]).Calculate();var eb=HeightResolver.Apply(job,[pb]).Calculate();
        test("Confirmed geometry kept until resolved: ceiling stays flat at 192 sq ft",ea.Area.Ceiling==192 && eb.Area.Ceiling==192);
        test("Identical quantities and price for both drawings",ea.Sheets==eb.Sheets && ea.FinishSale==eb.FinishSale);
        var marked=HeightResolver.Mark(job,[pa]);
        test("Slope conflict is recorded on the ceiling",marked.Traces[0].HeightStatus==HeightStatus.Conflict);
        // After the contractor confirms 4/12 the quantities follow.
        var confirmed=job with {Traces=[room with {RisePer12=4,CeilingLevel=9,Locked=true,HeightStatus=HeightStatus.Confirmed}]};
        var ec=confirmed.Calculate();
        test("Confirmed 4/12 slope gives 202.39 sq ft",Math.Round(ec.Area.Ceiling,2)==202.39m && ec.FinishSale==172.03m);
        test("Single slope still applies",HeightResolver.Propose(room,job.Traces,na.Where(x=>x.Rise!=8).ToList(),_=>null) is {Status:HeightStatus.Medium,Rise:4,Feet:9});
        test("Same slope twice is not a conflict",HeightResolver.Propose(room,job.Traces,[..na.Where(x=>x.Rise!=8),na.First(x=>x.Rise==4) with {At=new Pt(500,400)}],_=>null) is {Status:HeightStatus.Medium,Rise:4});

        // 5.2 Two rooms named BEDROOM 2 on the same storey.
        Trace Box(double x,double y,string name,bool ceiling=true,int page=1)=>new(Guid.NewGuid(),page,ceiling,[new(x,y),new(x+150,y),new(x+150,y+120),new(x,y+120)],8,1,[]){ScannedRoom=name,Sides=1};
        string? Storey(int p)=>p is 1 or 3?"LEVEL 2":p==2?"LEVEL 3":null;
        HeightNote N(int page,string surface,decimal feet,string line,double x=-1,double y=-1,string? room=null,string? level=null,bool general=false)=>
            new(page,surface,feet,line,"A-"+page){At=x<0?null:new Pt(x,y),Room=room,Level=level,General=general};
        var bed1=Box(100,100,"BEDROOM 2");var bed2=Box(500,100,"BEDROOM 2");var other=Box(100,400,"BEDROOM 3");
        Trace[] flat=[bed1,bed2,other];
        var schedule=N(3,"Ceiling",9,"BEDROOM 2 9'-0\" CLG",room:"BEDROOM 2",level:"LEVEL 2");
        var p1=HeightResolver.Propose(bed1,flat,[schedule],Storey);var p2=HeightResolver.Propose(bed2,flat,[schedule],Storey);
        test("One note for two BEDROOM 2 rooms is Ambiguous for both",p1.Status==HeightStatus.Ambiguous && p2.Status==HeightStatus.Ambiguous && !p1.Applicable && !p2.Applicable);
        test("Ambiguous result explains why",p1.Explanation.Contains("2 rooms carry this name") && p1.Sources.Single()==schedule);
        test("Ambiguous is recorded on the measurement",HeightResolver.Mark(new Project{Traces=flat},[p1,p2]).Traces.Count(x=>x.HeightStatus==HeightStatus.Ambiguous)==2);
        test("A uniquely named room still matches by name",HeightResolver.Propose(other,flat,[N(3,"Ceiling",9,"BEDROOM 3 9'-0\" CLG",room:"BEDROOM 3",level:"LEVEL 2")],Storey) is {Status:HeightStatus.Medium,Feet:9});
        var inside=N(1,"Ceiling",10,"BEDROOM 2 10'-0\" CLG",150,150,"BEDROOM 2");
        test("A note inside one BEDROOM 2 applies to that room",HeightResolver.Propose(bed1,flat,[inside],Storey) is {Status:HeightStatus.Medium,Feet:10});
        test("…and is ambiguous for the other BEDROOM 2",HeightResolver.Propose(bed2,flat,[inside],Storey).Status==HeightStatus.Ambiguous);
        var unitA=Box(100,100,"UNIT 201 BEDROOM 2");var unitB=Box(500,100,"UNIT 202 BEDROOM 2");
        test("Suite numbers make repeated rooms distinct",HeightResolver.Propose(unitA,[unitA,unitB],[N(3,"Ceiling",9,"UNIT 201 BEDROOM 2 9'-0\" CLG",room:"UNIT 201 BEDROOM 2",level:"LEVEL 2")],Storey) is {Status:HeightStatus.Medium,Feet:9});
        var walls=bed1 with {Id=Guid.NewGuid(),Ceiling=false,Points=[..bed1.Points,bed1.Points[0]]};
        test("A room's walls and ceiling count as one room",HeightResolver.NamedRooms("BEDROOM 2","LEVEL 2",1,[bed1,walls,other],Storey)==1
            && HeightResolver.Propose(walls,[bed1,walls,other],[schedule],Storey) is {Status:HeightStatus.Low,Feet:9});
        var upstairs=Box(500,100,"BEDROOM 2",page:2);
        test("Same name on another storey is not a candidate",HeightResolver.Propose(bed1,[bed1,upstairs],[schedule],Storey).Status==HeightStatus.Medium);
        test("Ambiguous rooms are not applied",HeightResolver.Apply(new Project{Name="x",Drawing="x.pdf",Pages=1,Scales=new(){[1]=Scale},Traces=flat},[p1,p2]).Traces.All(x=>x.HeightSource==null));

        // Duplicated annotations do not raise confidence; independent sheets do.
        var plan=N(1,"Ceiling",9,"9'-0\" CLG",150,150);
        test("Reissued sheet with the same note stays Medium",HeightResolver.Propose(bed1,[bed1,Box(100,100,"BEDROOM 2",page:4)],[plan,plan with {Page=4}],Storey).Status==HeightStatus.Medium);
        test("Independent duplicate count",HeightResolver.Independent([plan,plan with {Page=4},plan with {Page=5,At=new Pt(600,600)}])==2);

        // Order independence across wall heights, conflicts, slopes and ambiguity.
        var rng=new Random(2032);
        var wallRun=Box(100,100,"LIVING",false) with {Points=[new(100,100),new(250,100),new(250,220),new(100,220),new(100,100)]};
        (Trace T,Trace[] All,HeightNote[] Notes)[] cases=[
            (wallRun,[wallRun],[N(1,"Wall",9,"WALL HT 9'-0\"",150,150),N(1,"Wall",10,"WALL HT 10'-0\"",200,150)]),
            (wallRun,[wallRun],[N(1,"Ceiling",9,"9'-0\" CLG",150,150),N(1,"Wall",8,"WALL HT 8'-0\" TYP",900,900,general:true),N(2,"Ceiling",9,"9'-0\" CLG",150,150)]),
            (room,[room],[..na,N(1,"Ceiling",10,"10'-0\" CLG",400,300)]),
            (bed1,flat,[schedule,inside,N(1,"Ceiling",9,"9'-0\" CLG TYP",900,900,general:true)]),
            (wallRun,[wallRun],[N(1,"Plate",9.09375m,"T.O. PLATE 9'-1 1/8\"",150,150),N(1,"Structure",9.5m,"U/S JOISTS 9'-6\"",160,150)])];
        bool same=true;
        foreach(var (tr,traces,notes) in cases)
        {
            var baseline=HeightResolver.Propose(tr,traces,notes,Storey);
            for(int i=0;i<12;i++)
            {
                var shuffled=notes.OrderBy(_=>rng.Next()).ToList();
                var again=HeightResolver.Propose(tr,traces.OrderBy(_=>rng.Next()).ToArray(),shuffled,Storey);
                same&=again.Status==baseline.Status && again.Feet==baseline.Feet && again.Rise==baseline.Rise && again.Explanation==baseline.Explanation
                    && again.Sources.Select(Key).SequenceEqual(baseline.Sources.Select(Key));
            }
        }
        test("Proposals identical under 60 shuffles of note and measurement order",same);
        test("Conflicting wall heights stay a conflict in any order",HeightResolver.Propose(wallRun,[wallRun],cases[0].Notes.Reverse().ToList(),Storey).Status==HeightStatus.Conflict);

        // Quantities do not depend on the order of measurements or openings.
        var big=new Project{Name="Order",Drawing="o.pdf",Pages=1,Scales=new(){[1]=Scale},Terms=new(SheetCost:15,Tax:5),Traces=[
            room,wallRun with {Height=9,Openings=[new(3,7,1),new(2.5m,6.67m,2),new(6,4,1){Shape=OpeningShape.Rectangle}]},
            Box(500,300,"KITCHEN") with {RisePer12=3},Box(500,450,"HALL",false) with {Height=10,Points=[new(500,450),new(650,450),new(650,570)],Sides=2}]};
        var e0=big.Calculate();bool steady=true;
        for(int i=0;i<10;i++)
        {
            var mixed=big with {Traces=big.Traces.OrderBy(_=>rng.Next()).Select(x=>x with {Openings=x.Openings.OrderBy(_=>rng.Next()).ToArray()}).ToArray()};
            var e=mixed.Calculate();
            steady&=e.Area==e0.Area && e.Sheets==e0.Sheets && e.FinishSale==e0.FinishSale && e.Total==e0.Total && e.Materials.Sum(x=>x.Sheets)==e0.Materials.Sum(x=>x.Sheets) && e.Materials.OrderBy(x=>x.ToString()).SequenceEqual(e0.Materials.OrderBy(x=>x.ToString()));
        }
        test("Areas, deductions, sheets and price identical under 10 shuffles",steady);
    }
}
