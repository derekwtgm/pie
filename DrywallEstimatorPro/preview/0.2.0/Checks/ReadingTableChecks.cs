using System.Globalization;

namespace Drywall;

// 0.2.3.4: printed note forms found missing on the 0.2.3.3 validation drawings. Each row's expected
// surface, value, room, level and tolerance flag was worked out by hand from the printed text.
public static class ReadingTableChecks
{
    public static void Run(Action<string, bool> test)
    {
        var inv = CultureInfo.InvariantCulture;
        (string Text, string? Surface, decimal Feet, string? Room, string? Level, bool Approx)[] rows =
        [
            ("CH: 12'-0\"+/-", "Ceiling", 12m, null, null, true),
            ("CH: 8'-4\" +/-", "Ceiling", 8m + 4m / 12, null, null, true),
            ("CH: 9'-3\" ±", "Ceiling", 9.25m, null, null, true),
            ("CH: 10'-4\"", "Ceiling", 10m + 4m / 12, null, null, false),
            ("P2 CH: 8'-4\"+/-", "Ceiling", 8m + 4m / 12, "P2", null, true),
            ("LIVING CH: 10'-6\"", "Ceiling", 10.5m, "LIVING", null, false),
            ("C.H : 7' - 6\" F.F", "Ceiling", 7.5m, null, null, false),
            ("C.H : 7' - 8 1/2\" F.F", "Ceiling", 7m + 8.5m / 12, null, null, false),
            ("HALF WALL @ 6' - 0\" F.F", "Pony wall", 6m, null, null, false),
            ("8'-4\" +/- DROPPED CEILING", "Bulkhead", 8m + 4m / 12, null, null, true),
            ("SUSPENDED ACOUSTIC CEILING AT 2743mm AFF", "Acoustic", 2743m / 304.8m, null, null, false),
            ("MAIN CEILING 983' - 5\"", "Ceiling datum", 983m + 5m / 12, null, "MAIN", false),
            ("BASEMENT CEILING 974' - 2 1/2\"", "Ceiling datum", 974m + 2.5m / 12, null, "BASEMENT", false),
            ("LEVEL 2 CEILING 9'-0\"", "Ceiling", 9m, null, "LEVEL 2", false),
            ("T.O. MAIN TOP PLATE 182.4'", "Plate", 182.4m, null, "MAIN", false),
            ("TOP PLATE 25.15 m", "Plate", 25.15m / .3048m, null, null, false),
            // Must still be refused: limits, references, bare values, a ceiling elevation with no storey.
            ("MIN CEILING HEIGHT 7'-0\"", null, 0, null, null, false),
            ("SEE CLG 9'", null, 0, null, null, false),
            ("NOT CH: 8'-0\"", null, 0, null, null, false),
            ("±2674", null, 0, null, null, false),
            ("CEILING 983' - 5\"", null, 0, null, null, false),
            ("CH: 5'-0\" +/-", null, 0, null, null, false),
        ];
        foreach (var (text, surface, feet, room, level, approx) in rows)
        {
            var got = Vertical.Read(1, text).ToList();
            if (surface == null) { test($"Reading \"{text}\" gives no height", got.Count == 0); continue; }
            var n = got.Count == 1 ? got[0] : null;
            test($"Reading \"{text}\" is {surface} {feet.ToString("0.####", inv)} ft{(room != null ? " in " + room : "")}{(level != null ? " at " + level : "")}{(approx ? ", approximate" : "")}",
                n != null && n.Surface == surface && Math.Abs(n.Feet - feet) < 0.0001m && n.Room == room && n.Level == level && n.Approximate == approx);
        }

        // An approximate note can set a height but never at High confidence, and says to measure on site.
        var room1 = new Trace(Guid.NewGuid(), 1, true, [new(200, 200), new(400, 200), new(400, 400), new(200, 400)], 0, 1, []) { ScannedRoom = "BEDROOM 2" };
        var job = new Project { Name = "Approx", Drawing = "a.pdf", Pages = 2 }.Calibrate(1, new(new(0, 0), new(100, 0), 10)).Add(room1);
        // A line that no longer reads gives no note, so the proposal is Missing and the checks below fail (no crash).
        HeightNote[] In(string text) => Vertical.Read(1, text).Take(1).Select(n => n with { At = new(300, 300) }).ToArray();
        HeightNote[] Schedule(string text) => Vertical.Read(2, text).Take(1).Select(n => n with { Level = "LEVEL 2" }).ToArray();
        string? Storey(int page) => "LEVEL 2";
        var exact = HeightResolver.Propose(room1, job.Traces, [.. In("CH: 9'-0\""), .. Schedule("BEDROOM 2 CH: 9'-0\"")], Storey);
        var approx2 = HeightResolver.Propose(room1, job.Traces, [.. In("CH: 9'-0\"+/-"), .. Schedule("BEDROOM 2 CH: 9'-0\" +/-")], Storey);
        test("Approximate control: two exact notes on two sheets give High", exact.Status == HeightStatus.High && exact.Feet == 9m);
        test("Approximate notes give 9 ft at Medium, never High", approx2.Status == HeightStatus.Medium && approx2.Feet == 9m);
        test("Approximate notes say to measure on site", approx2.Explanation.Contains("approximate (+/-)"));
    }
}
