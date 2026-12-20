using Drywall;
static class PlacementChecks
{
    public static void Run(Action<string,bool> test)
    {
        var scale=new Calibration(new(0,0),new(100,0),10);
        Gap gap=new(0,2,3);
        Space room=new([new(0,100),new(100,100),new(100,200),new(0,200)],100,[gap]);
        ScheduleSize door=new(3,"Door","12",36,80);
        PlanMark mark=new("12",new(35,110));
        Placement Match(params ScheduleSize[] sizes)=>OpeningPlacement.Match(room,gap,scale,8,[mark],sizes);
        test("nearby scheduled door",Match(door) is { Strong:true,Center.X:35,Center.Y:100 });
        test("wrong tag",Match(door with {Tag="21"}).Size==null);
        test("ambiguous schedule",Match(door,door with {Page=4}).Size==null);
        test("height conflict",Match(door with {HeightInches=100}).Size==null);
        test("width conflict",Match(door with {WidthInches=30}).Size==null);
        test("remote tag",OpeningPlacement.Match(room,gap,scale,8,[new("12",new(35,145))],[door]).Size==null);
        ScheduleSize window=new(2,"Window","A",36,48);
        var projected=OpeningPlacement.ProjectWindows([room],scale,[new("A",new(35,90)),new("A",new(75,90))],[window]);
        test("project only non-overlapping windows",projected[0].Gaps.Length==2 && projected[0].Gaps[1].Offset==6);
        test("window needs verification",!OpeningPlacement.Match(projected[0],projected[0].Gaps[1],scale,8,[new("A",new(75,90))],[window]).Strong);
        var opening=new Opening(3,7,1){Segment=0,Offset=2,ReturnDepth=.5m};
        var wall=new Trace(Guid.NewGuid(),1,false,room.Corners[..2],8,1,[opening]);
        test("three sided return",wall.Quantify(scale).Net==67.5m);
        test("four sided return with threshold",(wall with {Openings=[opening with {BottomReturn=true,DeductMinimum=22}]}).Quantify(scale).Net==90);
        Space diamond=new([new(100,60),new(160,140),new(80,200),new(20,120)],100,[]);
        Space adjacent=new([new(180,0),new(240,80),new(160,140),new(100,60)],100,[]);
        test("angled containment",diamond.Contains(new(110,105)) && !diamond.Contains(new(45,70)));
        test("angled partition length",BuildingTakeoff.Shared([diamond,adjacent],scale).Single().Length==10);
        var pair=BuildingTakeoff.Mirror([new(1,"A",diamond,8,0,0,[opening]),new(1,"B",adjacent,8,0,0,[])],scale);
        test("angled mirror without doubling return",pair[1].Openings.Single() is {Offset:5,ReturnDepth:0});
        var pixels=Enumerable.Repeat((byte)255,1000*200*4).ToArray();
        for(int j=0;j<=100;j++)
        {
            double a=Math.PI*j/200;
            pixels[4*((100+(int)Math.Round(30*Math.Sin(a)))*1000+20+(int)Math.Round(30*Math.Cos(a)))]=0;
            pixels[4*((100+30*j/100)*1000+20)]=0;
        }
        test("quarter arc and leaf",OpeningPlacement.Match(room,gap,scale,8,[],[],new(pixels,1000,200,.2)).Evidence.Contains("swing"));
    }
}
