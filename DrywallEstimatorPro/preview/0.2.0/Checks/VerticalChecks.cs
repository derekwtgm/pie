using Drywall;
using System.Text.Json;

static class VerticalChecks
{
    public static void Run(Action<string,bool> test,Action<string,Action> reject)
    {
        Calibration scale=new(new(0,0),new(10,0),10);
        Trace wall=new(Guid.NewGuid(),1,false,[new(0,0),new(20,0)],12,1,[]){Tops=[8,12]};
        Trace room=wall with {Points=[new(0,0),new(12,0),new(12,16),new(0,16),new(0,0)],Tops=null,Height=9};
        Trace lid=room with {Id=Guid.NewGuid(),Ceiling=true,Points=room.Points[..4]};
        var flat=room.Quantify(scale)+lid.Quantify(scale);
        test("A perimeter",flat.Length==56);
        test("A walls",flat.Gross==504);
        test("A ceiling",flat.Ceiling==192);
        test("A total",flat.Installed==696);
        var vault=room with {Height=11,Points=[new(0,0),new(6,0),new(12,0),new(12,16),new(6,16),new(0,16),new(0,0)],Tops=[8,11,8,8,11,8,8]};
        var b=vault.Quantify(scale)+(lid with {RisePer12=6}).Quantify(scale);
        test("B gables",b.Gross==448+36);
        test("B ceiling",decimal.Round(b.Ceiling,2)==214.66m);
        test("B total",decimal.Round(b.Installed,2)==698.66m);
        test("C variable",wall.Quantify(scale).Net==200);
        var soffit=lid with {Points=[new(0,0),new(20,0),new(20,2),new(0,2)]};
        var sides=wall with {Sides=2,Height=1,Tops=null};
        test("D bulkhead",(soffit.Quantify(scale)+sides.Quantify(scale)).Installed==80);
        var split=CeilingTools.Vault(lid,scale,0,6,3,8);
        test("Vault two planes",decimal.Round(split.Sum(x=>x.Quantify(scale).Ceiling),2)==214.66m);
        test("Ridge line",split[0].Points[1]==split[1].Points[0] && split[0].Points[2]==split[1].Points[3]);
        var skew=CeilingTools.Vault(lid,scale,1,4,3,9);
        test("Short slope",skew[0].Quantify(scale).Ceiling==60);
        test("Long slope",decimal.Round(skew[1].Quantify(scale).Ceiling,2)==148.43m);
        test("Direction",skew[0].Points[1]==new Pt(12,4));
        test("Soffit sides",new[]{0,2}.Sum(i=>CeilingTools.Drop(soffit,i,1).Quantify(scale).Net)==40);
        reject("Ridge outside",()=>CeilingTools.Vault(lid,scale,0,13,3,8));
        reject("Zero drop",()=>CeilingTools.Drop(soffit,0,0));
        foreach(int h in new[]{8,9,10,12,14,16,22})
        foreach(var (label,kind) in new[]{("WALL HT","Wall"),("CLG HT","Ceiling"),("ACT","Acoustic"),("U/S STRUCTURE","Structure"),("FFE","Floor"),("T/O WALL","Top")})
        {
            var n=Vertical.Read(2,$"BUILDING SECTION\n{label}: {h}'-0\"").Single();
            test($"{label} {h}",n.Feet==h && n.Surface==kind && n.Page==2 && n.Sheet=="BUILDING SECTION");
        }
        foreach(var s in new[]{"2440 MM","2700 mm","3.6 m","10 FT","9' 1 1/2\"","8′-6″"})
        {
            var expected=s switch {"2440 MM"=>2440/304.8m,"2700 mm"=>2700/304.8m,"3.6 m"=>3.6m/.3048m,"10 FT"=>10,"8′-6″"=>8.5m,_=>9.125m};
            test(s,Vertical.Read(1,"WALL HEIGHT "+s+" AFF").Single().Feet==expected);
        }
        foreach(var s in new[]{"8","8'-12\"","3 ft approx","bad","7' 1/0\"","10 CM","9 FT OR 10 FT"})
            test("Ignore "+s,!Vertical.Read(1,"Wall ht "+s).Any());
        var note=new HeightNote(1,"Wall",8,"A","Plan");
        test("Missing",Vertical.Status([])=="Missing");
        test("Repeated note",Vertical.Status([note,note])=="Medium confidence");
        test("Cross sheet",Vertical.Status([note,note with {Page=3}])=="High confidence");
        test("Conflict",Vertical.Status([note,note with {Feet=9}])=="Conflict");
        test("Other surface",Vertical.Status([note,note with {Surface="Ceiling"}])=="Different surfaces");
        foreach(int start in new[]{0,4,8,12,20})
        foreach(int end in new[]{0,6,10,16,25})
        {
            if(start+end==0) continue;
            var slope=wall with {Tops=[start,end],Height=Math.Max(start,end),Sides=2};
            test($"Two faces {start} to {end}",slope.Quantify(scale).Net==20*(start+end));
        }
        var door=new Opening(3,9,1){Segment=0,Offset=5};
        var opened=wall with {Openings=[door],FaceA=[0,0],HeightSource="p3"};
        test("Placed at lower bound",opened.Quantify(scale).Net==173);
        foreach(var bad in new[]{door with {Offset=4},door with {Segment=null},door with {Sill=1},door with {Offset=18}})
            reject("Opening beyond profile "+bad,()=> (wall with {Openings=[bad]}).Quantify(scale));
        reject("Descending wall",()=> (opened with {Tops=[12,8],Openings=[door with {Offset=14}]}).Quantify(scale));
        foreach(decimal[] tops in new decimal[][]{[8],[8,11],[-1,12],[8,12,10]})
            reject("Profile "+string.Join(",",tops),()=> (wall with {Tops=tops}).Quantify(scale));
        Project job=new Project{Name="Test",Drawing="a",Pages=1}.Calibrate(1,scale).Add(opened);
        var copy=JsonSerializer.Deserialize<Project>(JsonSerializer.Serialize(job))!;
        test("Source persists",copy.Traces.Single().HeightSource=="p3");
        test("Layers",copy.Calculate().Materials.Single().Area==346);
        test("Order",copy.Calculate().Sheets==12);
        var edits=new History();
        var changed=job with {Traces=[room]};
        edits.Save(job,changed,_=>{});
        test("Undo slope",edits.Move(changed,false,_=>{}).Calculate().Area.Net==173);
        test("Redo slope",edits.Move(job,true,_=>{}).Calculate().Area.Net==504);
    }
}
