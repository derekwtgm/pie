using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Drywall;

// "Run Performance Test" (0.2.3.3 §20): times synthetic plan sets on this computer and saves a CSV.
public partial class Main
{
    Dialog PerformanceChooser(out CheckBox[] boxes)
    {
        var d = new Dialog(this, "Run Performance Test", "Run", 640);
        d.Note("Writes synthetic plan sets, scans each with one thread and with every core, scans again from the cache, then times the estimate and 3D model. Nothing is uploaded. Real drawings with dense linework take longer than these synthetic pages.");
        d.Note("Machine: " + Performance.Machine());
        boxes = Performance.Sizes.Select(n => new CheckBox { Content = $"{n} pages", IsChecked = n <= 100 }).ToArray();
        foreach (var b in boxes) d.Add(b);
        return d;
    }

    Dialog PerformanceResults(IReadOnlyList<Performance.Row> rows, string csv)
    {
        var show = new Dialog(this, "Performance results", "Close", 760, cancel: false);
        show.Note($"Saved to {csv}");
        show.Add(new ListBox { Height = 380, ItemsSource = rows.Select(r => $"{r.Test} • {(r.Pages > 0 ? $"{r.Pages} pages" : $"{r.Items} measurements")} • {r.Workers} thread(s) • {r.Seconds:0.00} s • {r.PerSecond:0.0}/s • peak {r.PeakBytes / 1048576.0:0} MiB").ToArray() });
        return show;
    }

    async void PerformanceTest(object sender, RoutedEventArgs e)
    {
        var d = PerformanceChooser(out var boxes);
        int[] sizes = [];
        if (!d.Run(() => { sizes = Performance.Sizes.Where((_, i) => boxes[i].IsChecked == true).ToArray(); Rules.Require(sizes.Length > 0, "Choose at least one size."); })) return;
        List<Performance.Row>? rows = null;
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Drywall Estimator Pro");
        await Run("Running the performance test…", async () => rows = await Performance.Run(sizes, new Progress<string>(m => Status.Text = m), default, Path.Combine(Path.GetTempPath(), "dep-performance")));
        if (rows == null) return;
        Directory.CreateDirectory(folder);
        string csv = Path.Combine(folder, $"Performance-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        File.WriteAllText(csv, Performance.Csv(rows, "Run Performance Test (desktop)"));
        PerformanceResults(rows, csv).Run(() => { });
        Status.Text = "Performance test saved to " + csv;
    }
}
