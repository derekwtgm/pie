using Drywall;
using System.Diagnostics;
using System.Text.Json;
using System.Security.Cryptography;

static class HeightField
{
    // Prints every height note with its page, position and pairing for review.
    public static async Task Dump(IEnumerable<string> files)
    {
        HeightCollector.KeepAll=Environment.GetEnvironmentVariable("DEP_NOFILTER")=="1";
        foreach(var f in files)
        {
            using var doc=await Blueprint.Open(o=>{using var s=File.OpenRead(f);s.CopyTo(o);});
            var timer=Stopwatch.StartNew();
            // DEP_OCR_DIR: lines read by an outside OCR engine ("left top width height text" per page, first
            // line "#width N"). As in the Windows OCR measurement, every page with engine output is read from
            // the OCR text alone (forced), through the same reader, and nothing else is read.
            if(Environment.GetEnvironmentVariable("DEP_OCR_DIR") is string ocrDir)
            {
                var forced=new HeightCollector();
                foreach(var tsv in Directory.GetFiles(ocrDir,Path.GetFileName(f)+".p*.tsv").Order())
                {
                    int pg=int.Parse(Path.GetFileNameWithoutExtension(tsv).Split(".p")[^1]);
                    var all=File.ReadAllText(tsv);
                    var pieces=OcrText.Pieces(OcrText.Parse(all),int.Parse(all.Split('\n')[0].Split('\t')[1]));
                    if(pieces.Count>0) forced.Add(pg,pieces,string.Join("\n",pieces.Select(x=>x.Text)),OcrText.Method);
                }
                var (ocrNotes,_)=forced.Finish();
                Console.WriteLine($"== {Path.GetFileName(f)} pages={doc.Count} notes={ocrNotes.Count} skipped=0 ms=0 peak=0");
                foreach(var n in ocrNotes) Console.WriteLine($"{Path.GetFileName(f)}\t{n.Page}\t{n.Surface}\t{(n.Rise is decimal q?q+"/12":n.Feet.ToString("0.####"))}\t{n.Unit}\t{n.Level}\t{n.Room}\t{(n.General?"typ":"")}\t{n.At?.X:0}\t{n.At?.Y:0}\t{n.Line}");
                continue;
            }
            var r=await doc.Heights(null,default);
            Console.WriteLine($"== {Path.GetFileName(f)} pages={doc.Count} notes={r.Notes.Count} skipped={r.Skipped.Count} ms={timer.ElapsedMilliseconds} peak={System.Diagnostics.Process.GetCurrentProcess().PeakWorkingSet64}");
            foreach(var st in doc.StageSeconds) Console.Error.WriteLine($"STAGE\t{Path.GetFileName(f)}\t{st.Key}\t{st.Value:0.000}");
            foreach(var c in doc.Classified) Console.Error.WriteLine($"CLS\t{Path.GetFileName(f)}\t{c.Note.Page}\t{c.Class}\t{c.Note.Surface}\t{c.Note.Feet:0.###}\t{c.Why}\t{c.Note.Line}");
            foreach(var n in r.Notes) Console.WriteLine($"{Path.GetFileName(f)}\t{n.Page}\t{n.Surface}\t{(n.Rise is decimal q?q+"/12":n.Feet.ToString("0.####"))}\t{n.Unit}\t{n.Level}\t{n.Room}\t{(n.General?"typ":"")}\t{n.At?.X:0}\t{n.At?.Y:0}\t{n.Line}");
        }
    }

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
