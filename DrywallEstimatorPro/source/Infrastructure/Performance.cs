using System.Diagnostics;
using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Drywall;

// "Run Performance Test" (0.2.3.3 §20). Generates synthetic plan sets of a chosen size on this computer,
// scans them with one thread and with every core, scans again from the text cache, and times the
// estimate and 3D model for a matching number of measurements. Results describe the computer the test
// ran on and synthetic pages only: real drawings with dense linework are slower.
public static class Performance
{
    static Performance() => Documents.Fonts();
    public static readonly int[] Sizes = [10, 25, 50, 100, 250];

    public record Row(string Test, int Pages, int Items, int Workers, double Seconds, long PeakBytes, int Notes, string Machine)
    {
        public double PerSecond => Seconds > 0 ? (Pages > 0 ? Pages : Items) / Seconds : 0;
    }

    public static string Machine()
    {
        string cpu = "unknown processor";
        try
        {
            if (OperatingSystem.IsWindows())
                cpu = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null) as string ?? cpu;
            else if (File.Exists("/proc/cpuinfo"))
                cpu = File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name"))?.Split(':', 2)[1] ?? cpu;
        }
        catch (Exception) { }
        double gib = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824.0;
        return $"{cpu.Trim()} • {Environment.ProcessorCount} logical cores • {gib:0.#} GiB available • {System.Runtime.InteropServices.RuntimeInformation.OSDescription.Trim()}";
    }

    // A deterministic synthetic plan set: floor plans with walls, rooms and ceiling notes, building
    // sections with labelled vertical dimensions, and a schedule page, repeated to the page count.
    public static void WritePlanSet(string file, int pages)
    {
        Rules.Require(pages is >= 1 and <= 1000, "Choose between 1 and 1000 pages.");
        using var pdf = new PdfDocument();
        var font = new XFont("Sans", 9); var big = new XFont("Sans", 16, XFontStyleEx.Bold);
        for (int i = 1; i <= pages; i++)
        {
            var page = pdf.AddPage(); page.Width = XUnit.FromPoint(1224); page.Height = XUnit.FromPoint(792);
            using var g = XGraphics.FromPdfPage(page);
            var wall = new XPen(XColors.Black, 2); var thin = new XPen(XColors.Gray, .5);
            int kind = i % 3;
            g.DrawRectangle(thin, 20, 20, 1184, 752);
            g.DrawString($"A-{100 * (kind + 1) + i:000}", big, XBrushes.Black, 1100, 760);
            if (kind == 1)
            {
                g.DrawString($"LEVEL {1 + i / 3} FLOOR PLAN   SCALE 1/4\" = 1'-0\"", big, XBrushes.Black, 40, 760);
                for (int r = 0; r < 6; r++)
                    for (int c = 0; c < 8; c++)
                    {
                        double x = 60 + c * 130, y = 60 + r * 110;
                        g.DrawRectangle(wall, x, y, 120, 100);
                        for (int k = 1; k < 4; k++) g.DrawLine(thin, x + 30 * k, y + 100, x + 30 * k, y + 94);
                        g.DrawString($"ROOM {r * 8 + c + 101}", font, XBrushes.Black, x + 20, y + 40);
                        g.DrawString((r + c) % 2 == 0 ? "CLG 9'-0\" A.F.F." : "CLG HT 2700", font, XBrushes.Black, x + 20, y + 55);
                    }
            }
            else if (kind == 2)
            {
                g.DrawString("BUILDING SECTION A-A", big, XBrushes.Black, 40, 760);
                for (int s = 0; s < 4; s++)
                {
                    double x = 120 + s * 260, floor = 600, plate = 600 - 8 * 24;
                    g.DrawLine(wall, x, floor, x + 220, floor); g.DrawLine(wall, x, plate, x + 220, plate);
                    g.DrawLine(thin, x - 20, floor, x - 20, plate);
                    g.DrawLine(thin, x - 28, floor, x - 12, floor); g.DrawLine(thin, x - 28, plate, x - 12, plate);
                    g.DrawString("8'-0\"", font, XBrushes.Black, x - 60, (floor + plate) / 2);
                    g.DrawString("T/O PLATE", font, XBrushes.Black, x + 225, plate + 3);
                    g.DrawString("FLOOR", font, XBrushes.Black, x + 225, floor + 3);
                    g.DrawString($"LEVEL {s + 1}", font, XBrushes.Black, x + 225, floor + 15);
                }
            }
            else
            {
                g.DrawString("ROOM FINISH SCHEDULE", big, XBrushes.Black, 40, 760);
                for (int r = 0; r < 40; r++)
                {
                    double y = 60 + r * 16;
                    g.DrawLine(thin, 40, y + 4, 1180, y + 4);
                    g.DrawString($"{r + 101}", font, XBrushes.Black, 50, y);
                    g.DrawString($"ROOM {r + 101}", font, XBrushes.Black, 120, y);
                    g.DrawString("GWB 5/8\" TYPE X", font, XBrushes.Black, 300, y);
                    g.DrawString(r % 4 == 0 ? "CEILING 2400" : "9'-0\"", font, XBrushes.Black, 520, y);
                }
            }
        }
        pdf.Save(file);
    }

    // A project with a given number of wall and ceiling measurements, for estimate and 3D timing.
    public static Project Measurements(int count)
    {
        var scale = new Calibration(new(0, 0), new(10, 0), 10); // 1 ft per page unit
        var traces = new Trace[count];
        for (int i = 0; i < count; i++)
        {
            double x = 50 + i % 40 * 20, y = 50 + i / 40 * 20; // every measurement in its own place
            traces[i] = i % 5 == 4
                ? new(Guid.NewGuid(), 1, true, [new(x, y), new(x + 15, y), new(x + 15, y + 15), new(x, y + 15)], 0, 1, []) { CeilingLevel = 9 }
                : new(Guid.NewGuid(), 1, false, [new(x, y), new(x + 15, y), new(x + 15, y + 15)], 8, 2, [new Opening(3, 7, 1) { Segment = 0, Offset = .2m }]);
        }
        return new Project { Name = "Performance test", Drawing = "synthetic.pdf", Pages = 1, Traces = traces }.Calibrate(1, scale);
    }

    public static async Task<List<Row>> Run(IEnumerable<int> sizes, IProgress<string>? progress, CancellationToken token, string folder)
    {
        var rows = new List<Row>(); string machine = Machine();
        Directory.CreateDirectory(folder);
        int saved = Blueprint.Workers;
        try
        {
            foreach (int n in sizes)
            {
                token.ThrowIfCancellationRequested();
                string file = Path.Combine(folder, $"dep-performance-{n}.pdf");
                progress?.Report($"Writing a {n}-page synthetic plan set…");
                var write = Stopwatch.StartNew();
                await Task.Run(() => WritePlanSet(file, n), token);
                rows.Add(new("Write synthetic PDF", n, 0, 1, write.Elapsed.TotalSeconds, Peak(), 0, machine));
                foreach (int workers in new[] { 1, Environment.ProcessorCount }.Distinct())
                {
                    Blueprint.Workers = workers;
                    using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
                    progress?.Report($"{n} pages • scanning with {workers} thread(s)…");
                    var t = Stopwatch.StartNew();
                    var cold = await doc.Heights(null, token);
                    rows.Add(new("Scan heights (first pass)", n, 0, workers, t.Elapsed.TotalSeconds, Peak(), cold.Notes.Count, machine));
                    if (workers == Environment.ProcessorCount)
                    {
                        t.Restart();
                        var warm = await doc.Heights(null, token);
                        rows.Add(new("Scan heights (text cached)", n, 0, workers, t.Elapsed.TotalSeconds, Peak(), warm.Notes.Count, machine));
                    }
                }
                File.Delete(file);
                int items = n * 20;
                var p = Measurements(items);
                var c = Stopwatch.StartNew();
                p.Calculate();
                rows.Add(new("Calculate estimate", 0, items, 1, c.Elapsed.TotalSeconds, Peak(), 0, machine));
                c.Restart();
                var scene = await Task.Run(() => SceneBuilder.Build(p, 1), token);
                foreach (var f in scene.Faces) Mesh.Triangles(f);
                rows.Add(new("Build 3D model and mesh", 0, items, 1, c.Elapsed.TotalSeconds, Peak(), 0, machine));
            }
        }
        finally { Blueprint.Workers = saved; }
        return rows;
    }

    static long Peak() { using var p = Process.GetCurrentProcess(); return p.PeakWorkingSet64; }

    public static string Csv(IEnumerable<Row> rows, string source)
    {
        var inv = CultureInfo.InvariantCulture;
        static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        var lines = new List<string> { "test,pages,measurements,threads,seconds,per_second,process_peak_mib,notes_found,machine,source" };
        foreach (var r in rows)
            lines.Add(string.Join(",", Q(r.Test), r.Pages.ToString(inv), r.Items.ToString(inv), r.Workers.ToString(inv), r.Seconds.ToString("0.000", inv),
                r.PerSecond.ToString("0.0", inv), (r.PeakBytes / 1048576.0).ToString("0", inv), r.Notes.ToString(inv), Q(r.Machine), Q(source)));
        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }
}
