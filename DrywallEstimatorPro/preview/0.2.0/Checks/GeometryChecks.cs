using Drywall;
using Trace = Drywall.Trace;

static class GeometryChecks
{
    // A 50 ft square at 20 pixels per foot. Generate strokes independently
    // from the scanner so these cases can also run on the Windows build.
    static readonly Calibration Scale=new(new(0,0),new(200,0),10);
    static Raster Paper() => new(Enumerable.Repeat((byte)255,4000000).ToArray(),1000,1000,1);

    static void Stroke(Raster image,Pt a,Pt b,int thickness=3)
    {
        int steps=(int)Math.Ceiling(a.Distance(b)*2);
        for (int i=0;i<=steps;i++)
        {
            int x=(int)Math.Round(a.X+(b.X-a.X)*i/steps);
            int y=(int)Math.Round(a.Y+(b.Y-a.Y)*i/steps);
            for (int j=y-thickness/2;j<y+(thickness+1)/2;j++)
            for (int k=x-thickness/2;k<x+(thickness+1)/2;k++)
                Array.Clear(image.Pixels,(j*1000+k)*4,3);
        }
    }

    static Raster Draw(Pt[] outline,int thickness=3)
    {
        var image=Paper();
        for (int i=0;i<outline.Length;i++) Stroke(image,outline[i],outline[(i+1)%outline.Length],thickness);
        return image;
    }

    static void Entries(Action<string,bool> test)
    {
        foreach (int sign in new[]{1,-1})
        for (int rotation=0;rotation<4;rotation++)
        {
            Pt Map(double x,double y)
            {
                x*=sign;
                for(int i=0;i<rotation;i++) (x,y)=(-y,x);
                return new(500+x,500+y);
            }
            Pt[] Box(int left,int top,int right,int bottom)
            {
                Pt[] q=[Map(left,top),Map(right,top),Map(right,bottom),Map(left,bottom)];
                if (sign<0) Array.Reverse(q);
                return q;
            }
            var big=Box(0,0,240,200);
            var small=Box(0,-110,110,-10);
            // Wall positions are deliberately different from the starting
            // corner after reflection. Check the centre, not the edge index.
            var entry=new Space(small,27.5m,[]);
            var large=new Space(big,120,[new(3,3,2){ProjectedTag="A"}]);
            var image=Draw([Map(0,-110),Map(60,-110),Map(60,0),Map(240,0),Map(240,200),Map(0,200)]);
            Stroke(image,Map(60,-5),Map(110,-5),6);
            var joined=Alcoves.Join([entry,large],image,Scale,default).Single();
            string id=$"{90*rotation}° reflection {sign}";
            test($"Join entry {id}",joined.RepairedEntry && joined.Corners.Length==6 &&
                joined.Contains(Map(30,-45)) && !joined.Contains(Map(95,-45)) && Math.Abs(joined.Area-136.5m)<.1m);
            Pt Center(Space room)
            {
                var gap=room.Gaps.Single();
                var a=room.Corners[gap.Edge];var b=room.Corners[(gap.Edge+1)%room.Corners.Length];
                double t=(double)((gap.Offset+gap.Width/2)/Scale.Factor)/a.Distance(b);
                return new(a.X+t*(b.X-a.X),a.Y+t*(b.Y-a.Y));
            }
            test($"Preserve opening {id}",joined.Gaps.Single().ProjectedTag=="A" && Center(joined).Distance(Center(large))<1.0);
            Stroke(image,Map(0,-5),Map(60,-5));
            test($"Do not merge through partition {id}",Alcoves.Join([large,entry],image,Scale,default).Count==2);
        }
    }

    public static void Run(Action<string,bool> test,Action<string,Action> reject)
    {
        Entries(test);
        Arcs(test,reject);
        Pt[] a=[new(100,100),new(300,100),new(300,300),new(100,300)];
        Pt[] l=[new(100,100),new(500,100),new(500,300),new(300,300),new(300,500),new(100,500)];
        Pt[] u=[new(100,100),new(300,100),new(300,300),new(500,300),new(500,100),new(700,100),new(700,600),new(100,600)];
        Pt[] bay=[new(100,200),new(200,100),new(400,100),new(500,200),new(500,500),new(100,500)];
        Pt[] angle=[new(100,100),new(450,170),new(530,490),new(210,610),new(80,345)];
        Pt[] triangle=[new(200,100),new(400,300),new(100,300)];
        var shifted=a.Select(p=>new Pt(p.X+100,p.Y+100)).ToArray();
        test("Coincident footprints, reverse winding",Footprints.Intersection(a,a.Reverse().ToArray(),Scale)==100);
        test("Partial overlap",Footprints.Intersection(a,shifted,Scale)==25);
        test("Shared border has no area",Footprints.Intersection(a,a.Select(p=>p with { X=p.X+200 }).ToArray(),Scale)==0);
        test("Contained room",Footprints.Intersection(u,a,Scale)==100);
        test("Concave void",Footprints.Intersection(u,a.Select(p=>p with { X=p.X+200 }).ToArray(),Scale)==0);
        test("Two separate overlap spans",Footprints.Intersection(u,[new(70,150),new(730,150),new(730,250),new(70,250)],Scale)==100);
        test("Diagonal cut",Footprints.Intersection(a,bay,Scale)==87.5m);
        test("Crossing diagonals",Footprints.Intersection([new(100,100),new(300,300),new(100,300)],
            [new(100,100),new(300,100),new(100,300)],Scale)==25);
        var project=new Project { Name="Test", Drawing="Test.pdf", Pages=1 }.Calibrate(1,Scale);
        var one=new RoomSelection(1,"First",new(a,100,[]),8,0,0,[]);
        reject("Duplicate scan",()=>BuildingTakeoff.Apply(project,[one,one]));
        reject("Nested double ceiling",()=>BuildingTakeoff.Apply(project,[one,one with { Room=new(u,650,[]),WallBoard=-1 }]));
        reject("Overlapping closed wall rooms",()=>BuildingTakeoff.Apply(project,[one,one with { Room=new(shifted,100,[]),CeilingBoard=-1 }]));
        test("Complementary scopes permitted",BuildingTakeoff.Apply(project,[one with { WallBoard=-1 },one with { CeilingBoard=-1 }]).Calculate().Area.Installed==420);
        Trace Wall(Pt[] pts)=>new(Guid.NewGuid(),1,false,pts,8,1,[]);
        var left=Wall([..a,a[0]]);
        var right=Wall(left.Points.Select(p=>p with { X=p.X+200 }).Reverse().ToArray());
        var adjoining=project.Add(left).Add(right);
        test("Opposite faces are not duplicates",GeometryAudit.Inspect(adjoining).Count==0);
        test("Flag both sides repeated on shared face",GeometryAudit.Inspect(project.Add(left with { Sides=2 }).Add(right)).Count==2);
        var open=Wall([new(300,200),new(300,120)]);
        test("Repeated partial wall",GeometryAudit.Inspect(project.Add(open).Add(left)).Values.All(l=>l.Single().Contains("4.00 ft")) &&
            GeometryAudit.Inspect(project.Add(open).Add(left)).Count==2);
        test("Short missing return",GeometryAudit.Inspect(project.Add(Wall([..a,new(100,110)]))).Count==1);
        var ceiling=Wall(a) with { Ceiling=true,Height=0 };
        test("Overlapping edited ceilings",GeometryAudit.Inspect(project.Add(ceiling).Add(ceiling with { Id=Guid.NewGuid(),Points=shifted })).Count==2);
        test("Edited scanned pair",GeometryAudit.Inspect(project.Add(ceiling with {ScannedRoom="1"}).Add(right with {ScannedRoom="1"})).Count==2);
        test("Matched pair",GeometryAudit.Inspect(BuildingTakeoff.Apply(project,[one])).Count==0);
        foreach(var (name,points,area) in new[]{("L",l,300m),("U",u,650m),("Bay",bay,375m)})
        {
            var rooms=BuildingScan.Detect(Draw(points),Scale,diagonals:name=="Bay");
            var found=rooms.Single();
            test($"Automatic {name} outline",found.Corners.Length==points.Length && Math.Abs(found.Area/area-1)<.02m);
        }
        test("Thin partitions opt in",BuildingScan.Detect(Draw(a,2),Scale,fineLines:true).Single().Area==100);
        test("Automatic angle routing",AngledRoom.NeedsAngles(bay) && !AngledRoom.NeedsAngles(l));
        foreach(var points in new[]{angle,bay,triangle})
        {
            var image=Draw(points);
            var clicks=points.Select((p,i)=>new Pt(p.X+(i%2==0?3:-2),p.Y-2)).ToArray();
            var fit=AngledRoom.Fit(image,clicks,Scale);
            var inverse=AngledRoom.Fit(image,clicks.Reverse().ToArray(),Scale);
            var area=Geometry.Measure(fit.Corners,true,Scale);
            test($"Fitted {points.Length} angles",fit.Unconfirmed.Length==0 &&
                Math.Abs(area/Geometry.Measure(points,true,Scale)-1)<.02m);
            test($"Reverse fit {points.Length} corners",Math.Abs(Geometry.Measure(inverse.Corners,true,Scale)-area)<.001m);
        }
        reject("No wall evidence for angled sketch",()=>AngledRoom.Fit(Paper(),angle,Scale));
        reject("Folded outline",()=>AngledRoom.Fit(Draw(a),[a[0],a[2],a[1],a[3]],Scale));
    }

    static void Arcs(Action<string,bool> test,Action<string,Action> reject)
    {
        Pt a=new(100,200), via=new(200,100), b=new(300,200);
        var door=new Opening(3,7,1){Segment=0,Offset=11};
        var wall=new Trace(Guid.NewGuid(),1,false,[a,b],8,1,[door]){ArcThrough=via};
        var job=new Project{Name="Curve",Pages=1,Drawing="Test",Traces=[wall]}.Calibrate(1,Scale);
        var q=job.Calculate();
        test("Arc length and opening beyond chord",Math.Abs(q.Area.Length-5*(decimal)Math.PI)<.000001m &&
            q.Area.Deduction==21 && Math.Abs(q.Area.Net-104.663706m)<.00001m);
        test("Arc pricing and purchase",q.FinishSale==88.96m && q.Sheets==4);
        test("Layout uses one developed run",WallOrder.Plan(job).Single().Separate==4);
        test("No corner allowance for arc samples",FinishTakeoff.Measure(job,new()) is {Inside:0,Outside:0});
        test("Arc midway marker",wall.Arc()!.Value.At(.5).Distance(via)<1e-6);
        var reverse=wall with { Id=Guid.NewGuid(),Points=[b,a] };
        test("Arc reversed",reverse.SegmentFeet(0,Scale)==q.Area.Length);
        reject("Duplicate reversed arc",()=>job.Add(reverse).Calculate());
        var opposite=reverse with {ArcThrough=new(200,300)};
        test("Arcs sharing endpoints",job.Add(opposite).Calculate().Area.Length==2*q.Area.Length);
        var longWay=WallArc.Through(a,new(200,300),via);
        test("Major arc",Math.Abs(longWay.Feet(Scale)-7.5m*(decimal)Math.PI)<.000001m);
        test("Arc recalibration",job.Calibrate(1,Scale with {Feet=20}).Calculate().Area.Length==31.41592654m);
        reject("Collinear arc",()=>WallArc.Through(a,new(200,200),b));
        reject("Off-sheet arc",()=>WallArc.Through(new(100,150),new(250,200),new(400,150)).CheckBounds(190));
        reject("Coincident arc endpoints",()=>WallArc.Through(a,b,a));
        reject("Curve used as ceiling",()=>(wall with {Ceiling=true,Openings=[]}).Quantify(Scale));
        reject("Curve with two faces",()=>(wall with {Sides=2}).Quantify(Scale));
        reject("Opening past arc",()=>(wall with {Openings=[door with {Offset=13}]}).Quantify(Scale));
        var finding=new OpeningFinding(1,new(200,200),new(210,200),1,"Door","1",null,3,7,0,true,false,"Sample");
        test("No chord-based auto deduction",finding.Locate(wall,Scale)==null);
        var restored=System.Text.Json.JsonSerializer.Deserialize<Project>(System.Text.Json.JsonSerializer.Serialize(job))!;
        test("Arc round trip",restored.Calculate()==q);
    }
}
