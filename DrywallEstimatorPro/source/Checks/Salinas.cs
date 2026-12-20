using Drywall;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Globalization;

// Previously held out. This is now a development regression. Reference marks
// recorded visually before evaluation, from a crop at (1220,50) PDF points.
static class Salinas
{
    public static async Task Score(string path)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        (string Tag,int Width,int Height)[] schedule=[
            ("A",36,54),("B",36,24),("C",60,40),("D",36,18),("E",36,36),
            ("1",36,80),("2",36,80),("3",36,80),("4",120,80),("5",36,80),("6",30,80)];
        // Alternative side entry 2 is excluded from the instance counts.
        (string Tag,int X,int Y)[] marks=[
            ("A",224,597),("A",265,597),("B",257,236),("B",312,236),("B",187,547),
            ("C",187,294),("D",384,411),("E",384,506),("1",335,597),("3",249,367),
            ("4",353,299),("5",276,389),("6",226,426)];
        var clock=Stopwatch.StartNew();
        using var doc=await Blueprint.Open(o=>{
            using var f=File.OpenRead(path);
            Rules.Require(Convert.ToHexStringLower(SHA256.HashData(f))=="3f0dfd2bc8f734f3f844335207a56c950841f3dca5226c3787f558c66af594d9","Wrong revision");
            f.Position=0;
            f.CopyTo(o);
        });
        var sizes=doc.IndexPlans(default).Sizes;
        int matches=schedule.Count(s=>sizes.Any(z=>z.Page==9 && z.Tag==s.Tag && z.WidthInches==s.Width && z.HeightInches==s.Height && z.Kind==(char.IsDigit(s.Tag[0])?"Door":"Window")));
        Console.WriteLine($"Schedule exact {matches}/{schedule.Length}, extras {sizes.Length-matches}");
        var scale=new Calibration(new(0,0),new(1000,0),144);
        var raster=await doc.Render(10);
        var rooms=BuildingScan.Detect(raster,scale);
        var tags=doc.OpeningMarks(10,raster.Ratio,sizes,default);
        rooms=OpeningPlacement.ProjectWindows(rooms,scale,tags,sizes);
        var survey=OpeningSurvey.Inspect(rooms,scale,8,tags,sizes,raster);
        var candidates=survey.Physical.ToList();
        int misses=0;
        Console.WriteLine($"Rooms {rooms.Count}, faces {survey.Faces.Length}, physical {candidates.Count}, need wall {survey.Unhosted.Length}");
        foreach(var (tag,x,y) in marks)
        {
            Pt centre=new((1220+x/.68)/2.592,(50+y/.68)/2.592);
            var hit=candidates.Where(p=>p.Size!.Tag==tag && p.Center.Distance(centre)*.144<.75).MinBy(p=>p.Center.Distance(centre));
            Console.WriteLine($"{tag} {x},{y} {(hit==null?"miss":hit.Strong?"strong":"review")}");
            if(hit!=null) candidates.Remove(hit); else misses++;
        }
        Console.WriteLine($"Unmatched physical proposals {candidates.Count}");
        Console.WriteLine($"Elapsed {clock.ElapsedMilliseconds} ms, peak {Process.GetCurrentProcess().PeakWorkingSet64} bytes");
        Rules.Require(matches==11 && sizes.Length==11 && misses==0 && candidates.Count==0 && survey.Unhosted.Length==2,"Opening regression");
    }
}
