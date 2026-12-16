using Drywall;
using System.Diagnostics;
using System.Text.Json;
using System.Security.Cryptography;

static class HeightField
{
    public static async Task Score(string folder,string manifest)
    {
        using var data=JsonDocument.Parse(File.ReadAllBytes(manifest));
        Console.WriteLine("file,split,pages,empty_or_failed_pages,wall_candidates,ceiling_candidates,other_candidates,elapsed_ms,peak_working_set_bytes");
        foreach(var item in data.RootElement.EnumerateArray())
        {
            if(!item.TryGetProperty("purpose",out var goal) || goal.GetString()!="Vertical evidence 0.2.3") continue;
            var name=item.GetProperty("file").GetString();
            var timer=Stopwatch.StartNew();
            using var doc=await Blueprint.Open(output=>{
                using var file=File.OpenRead(Path.Combine(folder,name!));
                Rules.Require(Convert.ToHexStringLower(SHA256.HashData(file))==item.GetProperty("sha256").GetString(),"Wrong revision");
                file.Position=0;
                file.CopyTo(output);
            });
            var result=await doc.Heights(null,default);
            var walls=result.Notes.Count(x=>x.Surface=="Wall");
            var lids=result.Notes.Count(x=>x.Surface=="Ceiling");
            Console.WriteLine($"{name},{item.GetProperty("split")},{doc.Count},{result.Skipped.Count},{walls},{lids},{result.Notes.Count-walls-lids},{timer.ElapsedMilliseconds},{Process.GetCurrentProcess().PeakWorkingSet64}");
            foreach(var note in result.Notes) Console.Error.WriteLine(name+" "+note);
        }
    }
}
