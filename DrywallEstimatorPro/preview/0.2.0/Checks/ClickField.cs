using System.Globalization;
using System.Text.Json;
using Drywall;

// Pick height measured on real drawings: for each click of a json list (file, page, x, y) what the window would say, one row each.
static class ClickField
{
    public static async Task Run(string clicksJson, string output)
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes(clicksJson));
        string root = Environment.GetEnvironmentVariable("DEP_ROOT") ?? Path.GetDirectoryName(Path.GetFullPath(clicksJson))!;
        static string Cell(string s) => "\"" + s.Replace("\"", "\"\"").ReplaceLineEndings(" ") + "\"";
        static string Ft(decimal feet) => feet.ToString("0.######", CultureInfo.InvariantCulture);
        var rows = new SortedDictionary<int, string>();
        foreach (var file in json.RootElement.EnumerateArray().Select((r, i) => (Row: r, Index: i)).GroupBy(x => x.Row.GetProperty("file").GetString()!))
        {
            using var pdf = await Blueprint.Open(s => { using var f = File.OpenRead(Path.Combine(root, file.Key)); f.CopyTo(s); });
            foreach (var (row, index) in file)
            {
                var read = await ClickReader.At(pdf, row.GetProperty("page").GetInt32(), new(row.GetProperty("x").GetDouble(), row.GetProperty("y").GetDouble()));
                rows[index] = $"{index},{read.Kind.ToString().ToLowerInvariant()},{(read.Height is decimal h ? Ft(h) : "")},{string.Join("|", read.Choices.Select(c => Ft(c.Feet)))},{Cell(read.Said)}";
            }
        }
        File.WriteAllLines(output, rows.Values.Prepend("index,kind,feet,choices,said"));
    }
}
