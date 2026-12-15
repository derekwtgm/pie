using System.Diagnostics;
using System.Security.Cryptography;
using Drywall;

// Evaluation only. Page 3 crop (730,1300,1370,2220) pt, -90 degrees, 1.25 px/pt.
// Reference includes only tagged instances. Untagged door symbols are
// outside this test, so the score cannot describe all openings.
static class Reserved
{
    public static async Task Score(string path)
    {
        var clock=Stopwatch.StartNew();
        using var doc=await Blueprint.Open(stream=>{
            using var file=File.OpenRead(path);
            Rules.Require(Convert.ToHexStringLower(SHA256.HashData(file))=="b8bd580cc8995c6a05ba46806fa9912834d30570a3eca62dd74245dabe029c98","Wrong file revision");
            file.Position=0; file.CopyTo(stream);
        });
        (string Tag,int W,int H)[] rows=[("A",60,48),("B",28,48),("C",36,60),("D",48,36),("1",36,80),("2",24,80),("3",34,80)];
        var sizes=doc.IndexPlans(default).Sizes;
        int exact=rows.Count(row=>sizes.Any(s=>s.Page==3 && s.Tag==row.Tag &&
            s.WidthInches==row.W && s.HeightInches==row.H && s.Kind==(char.IsDigit(row.Tag[0])?"Door":"Window")));
        Console.WriteLine($"Rows {exact}/7, extra {sizes.Length-exact}");
        var scale=new Calibration(new(0,0),new(1000,0),96);
        var raster=await doc.Render(3);
        var marks=doc.OpeningMarks(3,raster.Ratio,sizes,default);
        var rooms=OpeningPlacement.ProjectWindows(BuildingScan.Detect(raster,scale),scale,marks,sizes);
        var survey=OpeningSurvey.Inspect(rooms,scale,8,marks,sizes,raster);
        var pending=survey.Physical.ToList();
        (string Tag,int X,int Y)[] expected=[("A",86,294),("A",1069,269),("A",1069,578),("B",366,121),
            ("C",599,720),("C",668,720),("C",738,720),("D",86,567),
            ("1",484,720),("2",662,121),("3",771,387),("3",859,387)];
        int misses=0;
        foreach(var (tag,x,y) in expected)
        {
            Pt center=new((1370-y/1.25)/1.728,(1300+x/1.25)/1.728);
            var hit=pending.Where(p=>p.Size!.Tag==tag && p.Center.Distance(center)*.096<.75).MinBy(p=>p.Center.Distance(center));
            Console.WriteLine($"{tag} {x},{y} {(hit==null?"miss":survey.Unhosted.Contains(hit)?"check partition or span":"face")}");
            if(hit==null) misses++; else pending.Remove(hit);
        }
        Console.WriteLine($"Misses {misses}, extras {pending.Count}, face proposals {survey.Faces.Length}, unresolved {survey.Unhosted.Length}");
        Console.WriteLine($"Elapsed {clock.ElapsedMilliseconds} ms, peak {Process.GetCurrentProcess().PeakWorkingSet64} bytes");
    }
}
