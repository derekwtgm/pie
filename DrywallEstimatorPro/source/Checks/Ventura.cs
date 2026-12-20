using System.Diagnostics;
using System.Security.Cryptography;
using Drywall;

// Development fixture. Page 3 crop at (1250,420) PDF pt, 1.45 px/pt.
// Reference includes only tagged instances. Untagged door symbols are
// outside this test, so the score cannot describe all openings.
static class Ventura
{
    public static async Task Score(string path)
    {
        var clock=Stopwatch.StartNew();
        using var doc=await Blueprint.Open(stream=>{
            using var file=File.OpenRead(path);
            Rules.Require(Convert.ToHexStringLower(SHA256.HashData(file))=="339e0102a67e150aa7cd28f9987f6fc04d0f0df988d934bdfef56230d6348f05","Wrong file revision");
            file.Position=0; file.CopyTo(stream);
        });
        (string Tag,int W,int H)[] rows=[("A",60,48),("B",48,60),("C",48,36),("D",36,24),("1",36,80),("2",24,80),("3",34,80)];
        var sizes=doc.IndexPlans(default).Sizes;
        Rules.Require(sizes.Length==rows.Length && rows.All(row=>sizes.Any(s=>s.Page==3 && s.Tag==row.Tag &&
            s.WidthInches==row.W && s.HeightInches==row.H && s.Kind==(char.IsDigit(row.Tag[0])?"Door":"Window"))),"Combined schedule mismatch");
        Console.WriteLine("Combined schedule 7/7");
        var scale=new Calibration(new(0,0),new(1000,0),144);
        var raster=await doc.Render(3);
        var marks=doc.OpeningMarks(3,raster.Ratio,sizes,default);
        var rooms=OpeningPlacement.ProjectWindows(BuildingScan.Detect(raster,scale),scale,marks,sizes);
        var survey=OpeningSurvey.Inspect(rooms,scale,8,marks,sizes,raster);
        var pending=survey.Physical.ToList();
        (string Tag,int X,int Y)[] expected=[("A",494,65),("A",833,65),("A",984,230),("A",104,560),
            ("B",984,543),("C",655,743),("D",104,250),("D",104,389),("1",984,417),("2",405,743),
            ("3",372,419),("3",372,515)];
        int misses=0;
        foreach(var (tag,x,y) in expected)
        {
            Pt center=new((1250+x/1.45)/2.592,(420+y/1.45)/2.592);
            var hit=pending.Where(p=>p.Size!.Tag==tag && p.Center.Distance(center)*.144<.75).MinBy(p=>p.Center.Distance(center));
            Console.WriteLine($"{tag} {x},{y} {(hit==null?"miss":survey.Unhosted.Contains(hit)?"check partition or span":"face")}");
            if(hit==null) misses++; else pending.Remove(hit);
        }
        Console.WriteLine($"Misses {misses}, extras {pending.Count}, face proposals {survey.Faces.Length}, unresolved {survey.Unhosted.Length}");
        Console.WriteLine($"Elapsed {clock.ElapsedMilliseconds} ms, peak {Process.GetCurrentProcess().PeakWorkingSet64} bytes");
        Rules.Require(misses==0 && pending.Count==0,"Ventura marked placement regression");
    }
}
