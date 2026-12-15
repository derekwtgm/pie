using Drywall;
using System.Diagnostics;
using System.Text.Json;
using System.Security.Cryptography;

static class CorpusChecks
{
    public static async Task Run(string folder,string manifest)
    {
        using var json=JsonDocument.Parse(File.ReadAllBytes(manifest));
        Console.WriteLine("file,pages,schedule_rows,skipped_pages,elapsed_ms,process_peak_bytes");
        foreach(var row in json.RootElement.EnumerateArray())
        {
            if(row.GetProperty("split").GetString()!="development") continue;
            var name=row.GetProperty("file").GetString()!;
            var timer=Stopwatch.StartNew();
            using var doc=await Blueprint.Open(output=>{
                using var file=File.OpenRead(Path.Combine(folder,name));
                Rules.Require(Convert.ToHexStringLower(SHA256.HashData(file))==row.GetProperty("sha256").GetString(),"Wrong revision "+name);
                file.Position=0;
                file.CopyTo(output);
            });
            Rules.Require(doc.Count==row.GetProperty("pages").GetInt32(),"Page count mismatch "+name);
            var index=doc.IndexPlans(default);
            Console.WriteLine($"{name},{doc.Count},{index.Sizes.Length},{index.Skipped.Length},{timer.ElapsedMilliseconds},{Process.GetCurrentProcess().PeakWorkingSet64}");
        }
    }
}
