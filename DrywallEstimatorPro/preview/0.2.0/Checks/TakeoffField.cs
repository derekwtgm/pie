using Drywall;
using System.Globalization;
using System.Text.Json;

// Real-drawing takeoff validation (0.2.3.3 §17). For each reference room (measured by hand from the
// drawing's printed dimensions), the page is calibrated at the reference scale and the room is taken off
// two ways: automatically ("Scan building", ScanRooms.Detect) and with one click inside the room
// ("Find room", RoomFinder.Find), the correction step a contractor uses when the scan misses a room.
static class TakeoffField
{
    public static async Task Run(string referenceJson, string output, bool framed = false)
    {
        var inv = CultureInfo.InvariantCulture;
        using var json = JsonDocument.Parse(File.ReadAllBytes(referenceJson));
        var rooms = json.RootElement.EnumerateArray().ToArray();
        var lines = new List<string> { "file,page,category,room,reference_area_sf,reference_perimeter_ft,scan_area_sf,scan_perimeter_ft,scan_area_error_pct,scan_perimeter_error_pct,find_area_sf,find_perimeter_ft,find_area_error_pct,find_perimeter_error_pct,ceiling_height_ft,scan_seconds,note" };
        var pages = new List<string> { "file,page,units_per_foot,frames,outlines,doubtful,added,seconds" };
        string root = Path.GetDirectoryName(Path.GetFullPath(referenceJson))!;
        foreach (var byFile in rooms.GroupBy(r => r.GetProperty("file").GetString()!))
        {
            string path = Path.IsPathRooted(byFile.Key) ? byFile.Key : Path.Combine(Environment.GetEnvironmentVariable("DEP_ROOT") ?? root, byFile.Key);
            using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(path); f.CopyTo(s); });
            foreach (var byPage in byFile.GroupBy(r => r.GetProperty("page").GetInt32()))
            {
                var raster = await doc.Render(byPage.Key);
                var words = RoomWords.Of(doc, byPage.Key);
                var ink = PlanInk.Of(doc, byPage.Key);
                foreach (var byScale in byPage.GroupBy(r => r.GetProperty("page_units_per_foot").GetDouble()))
                {
                    var scale = new Calibration(new(0, 0), new(byScale.Key, 0), 1);
                    var timer = System.Diagnostics.Stopwatch.StartNew();
                    PageScan scan; string scanNote = "";
                    // With frames: around each plan of the page as the measurers of the reference drew them, and used the way the app does.
                    static ScanFrame? Frame(JsonElement r, double ratio) => !r.TryGetProperty("plan_frame", out var f) || f.ValueKind != JsonValueKind.Object ? null
                        : ScanFrames.Between(new(f.GetProperty("x1").GetDouble(), f.GetProperty("y1").GetDouble()), new(f.GetProperty("x2").GetDouble(), f.GetProperty("y2").GetDouble()), ratio);
                    ScanFrame[] frames = framed ? [.. byPage.Select(r => Frame(r, raster.Ratio)).OfType<ScanFrame>().Distinct()] : [];
                    // The outlines and the reasons the scan review shows. Find room is given what the app gives it, the scan by itself.
                    try { scan = ScanFrames.Doubt(ScanRooms.Detect(ScanFrames.Only(raster, frames), scale, ScanFrames.Words(frames, words), ink), frames, scale, raster.Ratio); } catch (ArgumentException e) { scan = new([], [], [], [], []); scanNote = "scan refused: " + e.Message; }
                    var (shown, doubts, spaces) = (scan.Rooms, scan.Doubts, scan.Scanned);
                    double seconds = timer.Elapsed.TotalSeconds;
                    pages.Add(string.Join(",", "\"" + byFile.Key + "\"", byPage.Key.ToString(inv), byScale.Key.ToString(inv), frames.Length.ToString(inv), shown.Count.ToString(inv),
                        doubts.Count(d => d != null).ToString(inv), scan.Notes.Count(n => n?.StartsWith("Added", StringComparison.Ordinal) == true).ToString(inv), seconds.ToString("0.0", inv)));
                    foreach (var r in byScale)
                    {
                        var at = new Pt(r.GetProperty("inside_point").GetProperty("x").GetDouble(), r.GetProperty("inside_point").GetProperty("y").GetDouble());
                        double refArea = r.GetProperty("area_sqft").GetDouble(), refPerim = r.GetProperty("perimeter_ft").GetDouble();
                        var notes = new List<string>(); if (scanNote.Length > 0) notes.Add(scanNote);
                        var hit = shown.Where(s => s.Contains(at)).OrderBy(s => s.Area).FirstOrDefault();
                        double? sa = hit == null ? null : (double)hit.Area, sp = hit == null ? null : (double)Geometry.Measure([.. hit.Corners, hit.Corners[0]], false, scale);
                        if (hit == null) notes.Add("scan found no room at the point");
                        else
                        {
                            int n = shown.IndexOf(hit);
                            if (doubts[n] is string doubt) notes.Add("scan doubtful: " + doubt);
                            if (scan.Notes[n] is string note) notes.Add("scan says: " + note);
                        }
                        double? fa = null, fp = null;
                        // A click on a text or hatch pixel is refused; try nearby points as a user would.
                        foreach (var (dx, dy) in new[] { (0.0, 0.0), (4, 0), (-4, 0), (0, 4), (0, -4), (8, 8), (-8, -8), (8, -8), (-8, 8), (12, 0), (-12, 0) })
                        {
                            try
                            {
                                var c = RoomFinder.Find(raster, new(at.X + dx, at.Y + dy), scale, spaces, words, ink);
                                fa = (double)Geometry.Measure(c.Corners, true, scale); fp = (double)Geometry.Measure([.. c.Corners, c.Corners[0]], false, scale);
                                if (c.Warning != null) notes.Add("find room warned: " + c.Warning);
                                if (dx != 0 || dy != 0) notes.Add($"find room clicked {dx},{dy} units from the reference point");
                                break;
                            }
                            catch (ArgumentException e) { if (dx == -12) notes.Add("find room refused: " + e.Message); }
                        }
                        string E(double? v, double reference) => v is double x ? (100 * (x - reference) / reference).ToString("0.0", inv) : "";
                        string N(double? v) => v?.ToString("0.00", inv) ?? "";
                        string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
                        var h = r.TryGetProperty("ceiling_height_ft", out var hh) && hh.ValueKind == JsonValueKind.Number ? hh.GetDouble().ToString("0.###", inv) : "";
                        lines.Add(string.Join(",", Q(byFile.Key), byPage.Key.ToString(inv), Q(r.TryGetProperty("category", out var cat) ? cat.GetString()! : ""), Q(r.GetProperty("room").GetString()!),
                            refArea.ToString("0.00", inv), refPerim.ToString("0.00", inv), N(sa), N(sp), E(sa, refArea), E(sp, refPerim), N(fa), N(fp), E(fa, refArea), E(fp, refPerim), h, seconds.ToString("0.0", inv), Q(string.Join("; ", notes))));
                        Console.WriteLine(lines[^1]);
                    }
                }
            }
        }
        File.WriteAllLines(output, lines);
        File.WriteAllLines(output + ".pages.csv", pages);
    }
}
