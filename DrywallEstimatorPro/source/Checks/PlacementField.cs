using Drywall;
using System.Diagnostics;

static class PlacementField
{
    public static async Task Run(string folder)
    {
        Console.WriteLine("file,page,rooms,gaps,marks,physical,strong,faces,unresolved,elapsed_ms,process_peak_bytes");
        foreach(var name in new[]{"add0","add1","add2","add3","add4","set0","river"})
        {
            var timer=Stopwatch.StartNew();
            using var doc=await Blueprint.Open(output=>{
                using var file=File.OpenRead(Path.Combine(folder,name+".pdf"));
                file.CopyTo(output);
            });
            int page=name is "add0" or "add1"?3:9;
            var scale=new Calibration(new(0,0),new(1000,0),144);
            var sizes=doc.IndexPlans(default).Sizes;
            var raster=await doc.Render(page);
            var rooms=BuildingScan.Detect(raster,scale);
            var marks=doc.OpeningMarks(page,raster.Ratio,sizes,default);
            rooms=OpeningPlacement.ProjectWindows(rooms,scale,marks,sizes);
            var survey=OpeningSurvey.Inspect(rooms,scale,8,marks,sizes,raster);
            var results=survey.Physical;
            if(name=="add0") CheckWindows(results);
            Console.WriteLine($"{name},{page},{rooms.Count},{results.Length},{marks.Length},{results.Count(x=>x.Size!=null)},{results.Count(x=>x.Strong)},{survey.Faces.Length},{survey.Unhosted.Length},{timer.ElapsedMilliseconds},{Process.GetCurrentProcess().PeakWorkingSet64}");
            foreach(var match in results.Where(x=>x.Size!=null))
                Console.Error.WriteLine($"{name} {match.Center} {match.Size} strong={match.Strong}");
        }
    }

    // Manually read on the p3 Craftsman floor view, rendered at 0.55 pixel
    // per PDF point starting at x=1170 pt. Use wall centres, not tag centres.
    static void CheckWindows(Placement[] results)
    {
        (string Tag,double X,double Y)[] truth=[
            ("C",235,112),("C",295,112),("D",353,220),("E",353,307),
            ("B",353,375),("F",353,461),("A",315,504),("A",215,504),("B",179,380)];
        var remaining=results.Where(p=>p.Size?.Kind=="Window").ToList();
        foreach(var (tag,x,y) in truth)
        {
            Pt expected=new((1170+x/.55)/2.592,y/.55/2.592);
            var hit=remaining.SingleOrDefault(p=>p.Size!.Tag==tag && p.Center.Distance(expected)*.144<.75);
            Rules.Require(hit!=null,$"Missed window {tag} at {x},{y}");
            remaining.Remove(hit!);
        }
        Rules.Require(remaining.Count==0,"Extra window proposals in Moreno Valley plan 3");
    }
}
