using Drywall;
using System.Globalization;
using System.Text.Json;

// What Auto heights offers on real drawings for the reference rooms (0.2.3.9). Each room of the reference list is put in the project
// as a closed wall run and a flat ceiling, once with the name Scan building gives it and once without a name, as after Find room or a
// trace by hand. Its outline comes from Find room or Scan building where that is within a tenth of the measured area, otherwise it is a
// square of the measured area around the reference point, so a wrong outline does not count against the heights.
static class RoomHeightField
{
    const double Close = .02;   // feet: the heights in the list are rounded to a hundredth

    public static async Task Run(string referenceJson, string output)
    {
        var inv = CultureInfo.InvariantCulture;
        using var json = JsonDocument.Parse(File.ReadAllBytes(referenceJson));
        string root = Environment.GetEnvironmentVariable("DEP_ROOT") ?? Path.GetDirectoryName(Path.GetFullPath(referenceJson))!;
        static string Q(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
        var lines = new List<string> { "file,page,room,named,outline,printed_ft,ceiling_result,ceiling_ft,ceiling_ticked,ceiling_status,wall_result,wall_ft,wall_ticked,wall_status,ceiling_sentence,wall_sentence" };
        foreach (var byFile in json.RootElement.EnumerateArray().GroupBy(r => r.GetProperty("file").GetString()!))
        {
            using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(Path.Combine(root, byFile.Key)); f.CopyTo(s); });
            var read = await doc.Heights(null, default);
            // A page can be calibrated once: rooms of a second drawing on the sheet in another scale make a project of their own.
            foreach (var group in byFile.GroupBy(r => (Page: r.GetProperty("page").GetInt32(), Foot: r.GetProperty("page_units_per_foot").GetDouble())))
            {
                var scale = new Calibration(new(0, 0), new(group.Key.Foot * 10, 0), 10);
                var raster = await doc.Render(group.Key.Page);
                var words = RoomWords.Of(doc, group.Key.Page); var ink = PlanInk.Of(doc, group.Key.Page);
                PageScan scan;
                try { scan = ScanRooms.Detect(raster, scale, words, ink); } catch (ArgumentException) { scan = new([], [], [], [], []); }
                var rooms = new List<(string Name, double? Printed, Pt[] Corners, string From)>();
                foreach (var r in group)
                {
                    var at = new Pt(r.GetProperty("inside_point").GetProperty("x").GetDouble(), r.GetProperty("inside_point").GetProperty("y").GetDouble());
                    decimal area = r.GetProperty("area_sqft").GetDecimal();
                    bool Fits(Pt[] c) { try { return Math.Abs(Geometry.Measure(c, true, scale) - area) <= area / 10; } catch (ArgumentException) { return false; } }
                    Pt[]? found = null; string from = "find";
                    foreach (var (dx, dy) in new[] { (0.0, 0.0), (4, 0), (-4, 0), (0, 4), (0, -4), (8, 8), (-8, -8), (8, -8), (-8, 8) })
                        try { found = RoomFinder.Find(raster, new(at.X + dx, at.Y + dy), scale, scan.Scanned, words, ink).Corners; break; } catch (ArgumentException) { }
                    if (found == null || !Fits(found)) { found = scan.Rooms.Where(s => s.Contains(at) && Fits(s.Corners)).MinBy(s => s.Area)?.Corners; from = "scan"; }
                    if (found == null && r.TryGetProperty("rect", out var q))
                    {
                        double Side(string name) => q.GetProperty(name).GetDouble();
                        from = "measured"; found = [new(Side("x1"), Side("y1")), new(Side("x2"), Side("y1")), new(Side("x2"), Side("y2")), new(Side("x1"), Side("y2"))];
                    }
                    if (found == null)
                    {
                        double half = Math.Sqrt((double)area) * group.Key.Foot / 2; from = "square";
                        found = [new(at.X - half, at.Y - half), new(at.X + half, at.Y - half), new(at.X + half, at.Y + half), new(at.X - half, at.Y + half)];
                    }
                    double? printed = r.TryGetProperty("ceiling_height_ft", out var h) && h.ValueKind == JsonValueKind.Number ? h.GetDouble() : null;
                    rooms.Add((r.GetProperty("room").GetString()!, printed, found, from));
                }
                var labels = doc.RoomLabels(group.Key.Page, [.. rooms.Select(r => new Space(r.Corners, 0, []))], raster.Ratio);
                foreach (bool named in new[] { true, false })
                {
                    var job = new Project { Name = "P", Drawing = Path.GetFileName(byFile.Key), Pages = doc.Count }.Calibrate(group.Key.Page, scale);
                    string? Name(int i) => named ? $"{i + 1} {(string.IsNullOrWhiteSpace(labels[i]) ? $"Area {i + 1}" : labels[i])}" : null;
                    job = job with { Traces = [.. rooms.SelectMany((r, i) => new[] {
                        new Trace(Guid.NewGuid(), group.Key.Page, false, [.. r.Corners, r.Corners[0]], 8, 1, []) { ScannedRoom = Name(i) },
                        new Trace(Guid.NewGuid(), group.Key.Page, true, r.Corners, 0, 1, []) { ScannedRoom = Name(i) } })] };
                    var proposals = Propose(doc, job, read.Notes, read.Levels).ToDictionary(p => p.Trace);
                    for (int i = 0; i < rooms.Count; i++)
                    {
                        var (wall, ceiling) = (job.Traces[2 * i], job.Traces[2 * i + 1]);
                        (string Result, string Feet, string Ticked, string Status, string Sentence) Row(Trace t)
                        {
                            if (!proposals.TryGetValue(t.Id, out var p)) return ("no row", "", "", "", "");
                            bool Is(decimal feet) => rooms[i].Printed is double q && Math.Abs((double)feet - q) <= Close;
                            string result = p.Feet is decimal f ? rooms[i].Printed == null ? "offered, none on the list" : Is(f) ? "right" : "WRONG"
                                : rooms[i].Printed is double z && Says(p, z) ? "named, not offered" : "nothing";
                            return (result, p.Feet?.ToString("0.###", inv) ?? "", PickedNotes.StartsTicked(p, t) ? "ticked" : "", p.Status, p.Explanation);
                        }
                        var c = Row(ceiling); var w = Row(wall);
                        lines.Add(string.Join(",", Q(byFile.Key), group.Key.Page.ToString(inv), Q(rooms[i].Name), named ? "yes" : "no", rooms[i].From, rooms[i].Printed?.ToString("0.###", inv) ?? "",
                            Q(c.Result), c.Feet, c.Ticked, Q(c.Status), Q(w.Result), w.Feet, w.Ticked, Q(w.Status), Q(c.Sentence), Q(w.Sentence)));
                    }
                }
            }
        }
        File.WriteAllLines(output, lines);
        Console.WriteLine($"{lines.Count - 1} rows written to {output}");
    }

    // The one place that calls Auto heights the way Desktop/AutoHeights.cs does. Change it together with the window.
    static List<HeightProposal> Propose(Blueprint doc, Project job, IReadOnlyList<HeightNote> notes, IReadOnlyDictionary<int, string> levels) =>
        HeightResolver.ProposeAll(job, notes, p => levels.GetValueOrDefault(p), doc.HeightsElsewhere(job, notes, levels));

    // Whether the row tells the printed height in its text although it does not offer it.
    static bool Says(HeightProposal p, double feet) => p.Sources.Any(n => Math.Abs((double)n.Feet - feet) <= Close)
        || System.Text.RegularExpressions.Regex.Matches(p.Explanation, @"(\d{1,2})'\s*-?\s*(\d{1,2})(?:\s+(\d{1,2})/(\d{1,2}))?""|\b(\d{4})\b|\b(\d{1,2}(?:\.\d+)?) ft").Any(m =>
            Math.Abs((m.Groups[1].Success ? int.Parse(m.Groups[1].Value) + (int.Parse(m.Groups[2].Value) + (m.Groups[3].Success ? double.Parse(m.Groups[3].Value) / double.Parse(m.Groups[4].Value) : 0)) / 12
                : m.Groups[5].Success ? int.Parse(m.Groups[5].Value) / 304.8 : double.Parse(m.Groups[6].Value, CultureInfo.InvariantCulture)) - feet) <= Close);
}
