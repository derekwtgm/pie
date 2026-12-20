namespace Drywall;

// 0.2.3.3 §20: the performance test's own pieces. The timings themselves are not checked here:
// they depend on the computer. What is checked is that the parallel scan, the cache and the
// synthetic plan set give the same results as the plain single-thread scan.
public static class PerformanceChecks
{
    public static async Task Run(Action<string, bool> test, string folder)
    {
        string file = Path.Combine(folder, "perf-10.pdf");
        Performance.WritePlanSet(file, 10);
        async Task<(List<HeightNote> Notes, List<int> Skipped, Blueprint Doc)> Scan(int workers, bool cache)
        {
            Blueprint.Workers = workers; Blueprint.UseCache = cache;
            var doc = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
            var r = await doc.Heights(null, default);
            return (r.Notes, r.Skipped, doc);
        }
        int saved = Blueprint.Workers;
        try
        {
            var one = await Scan(1, true); var many = await Scan(4, true);
            string Key(List<HeightNote> ns) => string.Join("\n", ns.Select(n => $"{n.Page}|{n.Surface}|{n.Feet}|{n.At}|{n.Line}|{n.Method}"));
            test("Performance: synthetic 10-page plan set opens with 10 pages", one.Doc.Count == 10);
            test("Performance: synthetic plan set yields height notes on its plans and sections", one.Notes.Count > 0 && one.Notes.Any(n => n.Line.Contains("CLG")));
            test("Performance: 4-thread scan gives exactly the 1-thread result", Key(one.Notes) == Key(many.Notes) && one.Skipped.SequenceEqual(many.Skipped));
            var again = await many.Doc.Heights(null, default);
            test("Performance: a second scan reads all 10 pages from the text cache", many.Doc.CachedPages == 10);
            test("Performance: the cached scan gives exactly the first result", Key(again.Notes) == Key(many.Notes));
            var plain = await Scan(4, false);
            test("Performance: with the cache off nothing is cached and the result is unchanged", plain.Doc.CachedPages == 0 && Key(plain.Notes) == Key(one.Notes));
            test("Performance: stage timings recorded for extraction, quality, notes and association",
                new[] { "1 text extraction", "2 page quality", "3 height notes", "6 association and filtering" }.All(k => one.Doc.StageSeconds.ContainsKey(k)));
            foreach (var d in new[] { one.Doc, many.Doc, plain.Doc }) d.Dispose();
        }
        finally { Blueprint.Workers = saved; Blueprint.UseCache = true; }
        var p = Performance.Measurements(200);
        var e = p.Calculate();
        var scene = SceneBuilder.Build(p, 1);
        test("Performance: 200 test measurements price and draw, and the 3D model reconciles", p.Traces.Length == 200 && e.Area.Installed > 0 && scene.WorstDifference < 1e-6 && scene.Faces.Length > 200);
        var csv = Performance.Csv([new("Scan heights (first pass)", 10, 0, 4, 1.25, 104857600, 7, "test machine")], "unit test");
        test("Performance CSV has a header and one row with the machine and source", csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries) is [var h, var r] && h.StartsWith("test,pages") && r.Contains("\"test machine\"") && r.Contains("8.0") && r.Contains("1.250"));
        test("Performance machine description names cores and memory", Performance.Machine().Contains("logical cores") && Performance.Machine().Contains("GiB"));
        test("Performance test sizes are 10, 25, 50, 100 and 250 pages", Performance.Sizes.SequenceEqual([10, 25, 50, 100, 250]));
    }
}
