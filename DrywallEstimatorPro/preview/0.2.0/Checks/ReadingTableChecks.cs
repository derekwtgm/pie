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
            // 0.2.3.5: one value in two units, elevation words, names around the storey, roof pitch.
            ("TOP PLATE 25.15 m (82.5 ft)", "Plate", 82.5m, null, null, false),
            ("T.O. PLATE 25.10 m (82.33 ft)", "Plate", 82.33m, null, null, false),
            ("CLG HT 9'-0\" [2.7M]", "Ceiling", 9m, null, null, false),
            ("CLG HT 9'-0\" [2743]", "Ceiling", 9m, null, null, false),
            ("U/S ROOF TRUSS EL. 110'-0\"", "Structure", 110m, null, null, false),
            ("T/O SLAB ELEVATION: 100'-0\"", "Floor", 100m, null, null, false),
            // 0.2.3.6: brackets around the note, words between value and label, periods run into a word, storey codes.
            ("(CLG @ 7'-11\")", "Ceiling", 7m + 11m / 12, null, null, false),
            ("7'-6\" EXIST CLG HT", "Ceiling", 7.5m, null, null, false),
            ("9'-0\" HIGH CEILING", "Ceiling", 9m, null, null, false),
            ("9'-0\" MAIN FLOOR CEILING", "Ceiling", 9m, null, "MAIN FLOOR", false),
            ("8'-0\" 2ND FLOOR CEILING", "Ceiling", 8m, null, "2ND FLOOR", false),
            ("T.O.PLATE 109'-1\"", "Plate", 109m + 1m / 12, null, null, false),
            ("MFE=72.42m", "Floor", 72.42m / .3048m, null, null, false),
            ("MFE.16.40m", "Floor", 16.4m / .3048m, null, null, false),
            ("GFE: 53.60", "Floor", 53.6m / .3048m, null, null, false),
            ("9'-0\" MAIN FLOOR WALL HEIGHT", null, 0, null, null, false),
            ("9'-0\" MAIN FLOOR WINDOW", null, 0, null, null, false),
            ("(9'-0\")", null, 0, null, null, false),
            ("MFE 100", null, 0, null, null, false),
            ("SAFE: 53.60", null, 0, null, null, false),
            // Must still be refused: the two units contradict each other; ramps and bare ratios.
            ("CLG HT 9'-0\" (2743)", null, 0, null, null, false),
            ("CLG HT 9'-0\" [2.4M]", null, 0, null, null, false),
            ("TOP PLATE 25.15 m (84.0 ft)", null, 0, null, null, false),
            ("1:12 SLOPE", null, 0, null, null, false),
            ("6:12", null, 0, null, null, false),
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

        Markers(test);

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

    // 0.2.3.5: level markers read by their layout. Text pieces are placed as drawings letter them: size 3,
    // the storey spacing of a 1/8" scale sheet (about 3.5 page units to the foot).
    static TextPiece P(string text, double x, double y) => new(text, new(x, y), 3) { W = text.Length * 1.6, H = 3 };
    static string Read(params TextPiece[] pieces) => string.Join("; ", Vertical.Read(1, pieces, "BUILDING SECTION")
        .OrderBy(n => n.At!.Value.Y).ThenBy(n => n.At!.Value.X)
        .Select(n => $"{n.Surface} {n.Feet.ToString("0.##", CultureInfo.InvariantCulture)}{(n.Unit == Vertical.MillimetresInferred ? " mm" : "")}{(n.Datum ? "" : " (not a marker)")}"));

    static void Markers(Action<string, bool> test)
    {
        void Is(string label, string got, string expected) => test($"Markers: {label}: {(expected.Length == 0 ? "nothing" : expected)}{(got == expected ? "" : " but read " + got)}", got == expected);

        // One line that says itself that it is an elevation.
        foreach (var (text, expected) in new[]
        {
            ("104'-4\" (31.8 M) MAIN FLOOR", "Level 104.33"), ("LEVEL 2 16.26 m (53.33 ft)", "Level 53.33"), ("MAIN FLOOR 68'-6\" / 20.88M", "Level 68.5"),
            ("MAIN FLOOR ELEVATION 148.703'", "Level 148.7"), ("UPPER FLR ELEV: 133.2'", "Level 133.2"), ("BASEMENT EL. 38.50'", "Level 38.5"), ("EX.BASEMENT: 966.7'", "Level 966.7"), ("LOWER FIN. FLOOR 9.375'", "Level 9.38"), ("FIN. 1ST FLOOR ELEV. 106.51'", "Level 106.51"), ("BASEMENT EL. -13'-9\" [-4.19M]", "Level -13.75"), ("BASEMENT EL. -13'-9\" [4.19M]", ""),
            ("EXIST. BASEMENT: 966.7'", "Level 966.7"), ("GARAGE SLAB @ 58.70'", "Level 58.7"), ("88.00' Basement", "Level 88"), ("EL 58.70' GARAGE SLAB", "Level 58.7"),
            ("Second Floor Walls Top Plate EL 239.53'", "Plate 239.53"), ("MAIN FLOOR CEILING ELEV. 194.08'", "Ceiling datum 194.08"),
            // Refused: the units disagree; a code beside a grade; a run between points; a machine; an elevation of three
            // figures without a unit; names and rooms beside a plain dimension or area.
            ("104'-4\" (33.8 M) MAIN FLOOR", ""), ("P1 EL.971.5'", ""), ("P1-P2 59.30'", ""), ("CTU-P3 19.8 m [65'-0\"]", ""), ("LOWER FLR EL= 127", ""),
            ("GARAGE 24'-0\"", ""), ("L1 10'-2\"", ""), ("ROOF 3'-0\"", ""), ("BASEMENT 966", ""), ("GARAGE DOOR EL. 100.0'", "")
        }) Is($"\"{text}\"", Read(P(text, 300, 300)), expected);
        test("Markers: a ceiling height in two units stays a height above its floor",
            Vertical.Read(1, [P("MAIN FLOOR CEILING 9'-0\" [2.7M]", 300, 300)], "").SingleOrDefault() is { Surface: "Ceiling", Feet: 9m, Datum: false });

        // Name and value lettered apart: a second level in the same column proves the first.
        TextPiece[] Two(string upper, string high, string lower, string low, double up = 5, double rise = 40) =>
            [P(upper, 300, 300), P(high, 300, 300 + up), P(lower, 300, 300 + rise), P(low, 300, 300 + rise + up)];
        Is("L2 over L1 in millimetres", Read(Two("L2", "3800", "L1", "0")), "Level 12.47 mm; Level 0 mm");
        Is("basement below zero", Read(Two("L1", "0", "B1", "-4200", 5, 48)), "Level 0 mm; Level -13.78 mm");
        Is("LVL 2 (EXG) over LVL 1 (EXG)", Read(Two("LVL 2 (EXG)", "22' - 3\"", "LVL 1 (EXG)", "10' - 3\"")), "Level 22.25; Level 10.25");
        Is("ROOF over 2ND FLOOR", Read(Two("ROOF", "231'-9\"", "2ND FLOOR", "221'-8\"")), "Level 231.75; Level 221.67");
        Is("GARAGE under UPPER FLOOR", Read(Two("UPPER FLOOR", "159' - 10\"", "GARAGE", "140' - 0\"", 5, 70)), "Level 159.83; Level 140");
        Is("unit codes around the names", Read(Two("UPPER FLOOR- UNITC01", "60' - 11\"", "UNIT A05-MAIN FLOOR", "50' - 11\"")), "Level 60.92; Level 50.92");
        Is("a building code set apart by a dash", Read(Two("BK - L-2", "278' - 8\"", "BK - L-1", "266' - 4\"")), "Level 278.67; Level 266.33");
        Is("values over their names", Read(Two("L2", "3800", "L1", "0", -5)), "Level 12.47 mm; Level 0 mm");
        Is("values beside their names", Read(P("L2", 300, 300), P("3800", 312, 300), P("L1", 300, 340), P("0", 310, 340)), "Level 12.47 mm; Level 0 mm");
        Is("feet and inches lettered as two texts", Read(P("LVL 2", 300, 300), P("22'", 297, 305), P("- 3\"", 303.5, 305), P("LVL 1", 300, 340), P("10'", 297, 345), P("- 3\"", 303.5, 345)), "Level 22.25; Level 10.25");
        Is("a ceiling between floors, each with its own value", Read(P("UPPER FLOOR", 300, 300), P("984' - 9\"", 300, 304), P("MAIN CEILING", 300, 307), P("983' - 5\"", 300, 311), P("MAIN FLOOR", 300, 335), P("975' - 2\"", 300, 339)),
            "Level 984.75; Ceiling datum 983.42; Level 975.17");

        Is("values over their names in a tight stack", Read(P("984' - 9\"", 300, 300), P("UPPER FLOOR", 300, 304), P("983' - 5\"", 300, 308), P("MAIN CEILING", 300, 312), P("975' - 2\"", 300, 336), P("MAIN FLOOR", 300, 340)),
            "Level 984.75; Ceiling datum 983.42; Level 975.17");
        Is("a dropped ceiling's elevation is not a bulkhead height", Read(Two("DROPPED CEILING", "87'-6\" / 26.67M", "UPPER FLOOR", "79'-6\" / 24.23M")), "Ceiling datum 87.5; Level 79.5");
        test("Markers: one decimal without a unit leaves metres or feet open", Vertical.Read(1, Two("LEVEL 3", "15.9", "LEVEL 1", "9.8"), "").Count(n => n is { Datum: true, Unit: Vertical.MetresOrFeet }) == 2);

        // 0.2.3.6: the storey's number, zero with a tolerance sign, the finished floor, names on two lines.
        Is("numbered storeys and ±0", Read([.. Two("2 UPPER FLOOR", "+10'-1 3/4\"", "1 MAIN FLOOR", "±0\"", -5), P("-2 FOUNDATION", 300, 386), P("-13'-3 3/4\"", 300, 381)]), "Level 10.15; Level 0; Level -13.31");
        Is("FIN. before the storey", Read(Two("FIN. 2ND FLOOR", "ELEV. 116.51'", "FIN. BASEMENT FLOOR", "ELEV. 97.01'")), "Level 116.51; Level 97.01");
        Is("F.F. after it", Read(Two("UPPER FLOOR F.F.", "10'-1 3/4\"", "MAIN FLOOR F.F.", "0'-0\"")), "Level 10.15; Level 0");
        Is("the upper and lower half of a storey", Read(Two("LEVEL 1 UPPER", "344.270", "LEVEL 1 LOWER", "342.200", 5, 24)), "Level 1129.49; Level 1122.7");
        Is("a rooftop over a storey", Read(Two("ROOFTOP", "360.700", "LEVEL 6", "357.800")), "Level 1183.4; Level 1173.88");
        Is("a bracket on its own line under the name", Read(P("LVL 3 (NORTH)", 300, 295), P("(EXG)", 300, 300), P("28' - 3\"", 300, 306), P("LVL 2 (EXG)", 300, 335), P("22' - 3\"", 300, 341)), "Level 28.25; Level 22.25");
        Is("a plate named on two lines", Read(P("SECOND FLOOR TOP", 300, 295), P("PLATE", 300, 299), P("18' - 2 7/8\"", 300, 303), P("MAIN FLOOR", 300, 360), P("0' - 0\"", 300, 364)), "Plate 18.24; Level 0");
        Is("the kind of ceiling in its name", Read(Two("U/S SUSPENDED CEILING", "103962", "MAIN FLOOR", "100000")), "Ceiling datum 341.08 mm; Level 328.08 mm");
        Is("a bulkhead's ceiling is another one", Read(Two("U/S BULKHEAD CEILING", "103962", "MAIN FLOOR", "100000")), "Level 328.08 mm (not a marker)");
        Is("two names one under the other stay two", Read(P("UPPER FLOOR", 300, 300), P("984' - 9\"", 306, 304.4), P("CEILING", 300, 340), P("MAIN FLOOR", 300, 344), P("975' - 2\"", 306, 348.4)), "Level 984.75; Level 975.17");
        Is("a storey right over a word for a ceiling", Read(P("UPPER FLOOR", 300, 300), P("984' - 9\"", 330, 300), P("CEILING", 300, 304), P("MAIN FLOOR", 300, 344), P("975' - 2\"", 330, 344)), "Level 984.75; Level 975.17");
        Is("a keynote about a roof", Read(P("6 SKIRT ROOF", 300, 300), P("10'-0\"", 300, 305), P("2 CAR GARAGE", 300, 340), P("0'-0\"", 300, 345)), "");
        var foundation = Vertical.Read(1, Two("MAIN FLOOR", "100'-0\"", "FOUNDATION", "90'-0\""), "").ToList();
        test("A foundation is a level but no floor to stand on", foundation.Count == 2 && foundation.Count(Datums.StoodOn) == 1);

        // Look-alikes: no level partner, wrong order, schedule rows, no possible scale, turned text, another column.
        Is("a room named GARAGE over its dimension", Read(P("GARAGE", 300, 300), P("24'-0\"", 300, 305)), "");
        Is("a door tag beside a dimension", Read(P("L1", 300, 300), P("3800", 312, 300)), "");
        Is("the higher value drawn lower", Read(Two("L1", "0", "L2", "3800")), "");
        Is("rows of a schedule", Read(Two("P2", "10'-0\"", "P1", "8'-0\"", 0, 6).Select((p, i) => i % 2 == 0 ? p : p with { At = new(312, p.At.Y) }).ToArray()), "");
        Is("two values no scale could place", Read(Two("L2", "95'-0\"", "L1", "10'-0\"", 5, 20)), "");
        Is("a table of areas", Read([.. new[] { ("L1", "551.69"), ("L2", "521.87") }.SelectMany((r, i) => new[] { P(r.Item1, 300, 300 + 5 * i), P(r.Item2, 312, 300 + 5 * i) }),
            .. new[] { ("P1", ""), ("L1", "401.15") }.SelectMany((r, i) => new[] { P(r.Item1, 300, 340 + 5 * i), P(r.Item2, 312, 340 + 5 * i) })]), "");
        Is("runs between survey points", Read(Two("P1-P2", "59.30'", "P5-P6", "49.30'")), "");
        Is("a room's size in two units", Read(P("GARAGE", 300, 300), P("24'-0\" [7.32M]", 300, 305)), "");
        Is("rooms with three-figure room numbers", Read(Two("MEZZANINE", "350", "GARAGE", "120")), "");
        Is("a level less than a metre above zero", Read(Two("L2", "950", "L1", "0", 5, 10)), "Level 3.12 mm; Level 0 mm");
        Is("metres beside feet", Read(Two("L2", "3800", "L1", "10'-0\"")), "");
        Is("one name twice", Read(Two("L1", "3800", "L1", "0")), "");
        Is("names whose values sit on different sides", Read(P("L2", 300, 300), P("3800", 300, 305), P("L1", 300, 340), P("0", 310, 340)), "");
        Is("a value lettered far larger than its name", Read([.. Two("L2", "3800", "L1", "0").Select((p, i) => i % 2 == 0 ? p : p with { Size = 8 })]), "");
        Is("a value lettered far smaller than its name", Read([.. Two("L2", "3800", "L1", "0").Select((p, i) => i % 2 == 0 ? p : p with { Size = 1, H = 1 })]), "");
        Is("names turned on their side", Read([.. new[] { P("LVL 2", 300, 300), P("3800", 306, 300), P("LVL 1", 300, 340), P("0", 304, 340) }.Select((p, i) => i % 2 == 0 ? p with { W = 3, H = 8 } : p)]), "");
        Is("a foot of height across a whole sheet", Read(Two("L2", "300", "L1", "0", 5, 100)), "");
        Is("another column", Read(P("L2", 300, 300), P("3800", 300, 305), P("L1", 600, 340), P("0", 600, 345)), "");
        Is("a dimension turned on its side", Read(P("L2", 300, 300), P("3800", 312, 300) with { W = 3, H = 7 }, P("L1", 300, 340), P("0", 310, 340)), "");
        Is("two ceilings without a level", Read(Two("UPPER CEILING", "18'-0\"", "MAIN CEILING", "9'-0\"")), "");
        Is("inches too far from the feet", Read(P("LVL 2", 300, 300), P("22'", 297, 305), P("- 3\"", 320, 305), P("LVL 1", 300, 340), P("10'", 297, 345), P("- 3\"", 320, 345)), "Level 22; Level 10");

        // Ratios to 12 alone: a pitch only on a sheet that shows roofs, and never a ramp or a sheet count.
        TextPiece[] roofs = [P("WEST ELEVATION", 500, 600), P("METAL ROOF", 200, 100)];
        string Pitch(params TextPiece[] pieces) => string.Join(";", Vertical.Read(1, pieces, "").Where(n => n.Surface == "Roof slope").Select(n => n.Rise?.ToString("0.##", CultureInfo.InvariantCulture)));
        test("Bare 4:12, 5\" / 12\" and 4.0/12 on a roof elevation are pitches", Pitch([.. roofs, P("4:12", 300, 300), P("5\" / 12\"", 330, 300), P("4.0/12", 360, 300)]) == "4;5;4");
        test("On a sheet without roofs they are not", Pitch([P("FLOOR PLAN", 500, 600), P("4:12", 300, 300), P("5\" / 12\"", 330, 300)]) == "");
        test("Nor on an elevation that names no roof, nor on a floor plan that does", Pitch(P("WEST ELEVATION", 500, 600), P("4:12", 300, 300)) == "" && Pitch(P("FLOOR PLAN", 500, 600), P("METAL ROOF", 200, 100), P("4:12", 300, 300)) == "");
        test("One 6/12 alone can be a sheet count", Pitch([.. roofs, P("6/12", 300, 300)]) == "");
        test("36:12 is no roof", Pitch([.. roofs, P("36:12", 300, 300), P("6:12", 330, 300)]) == "6");
        test("1:12 and 1/4\" / 12\" are ramps and drainage", Pitch([.. roofs, P("1:12", 300, 300), P("1/4\" / 12\"", 330, 300)]) == "");
        test("SLOPE 4/12 is a roof slope and gives no height", Vertical.Read(1, "SLOPE 4/12").SingleOrDefault() is { Surface: "Roof slope", Rise: 4m, Feet: 0m });

        // Pitch: a roof, never a ramp, and no height.
        test("\"6:12 SLOPE\" is a roof slope of 6 in 12 and gives no height", Vertical.Read(1, "6:12 SLOPE").SingleOrDefault() is { Surface: "Roof slope", Rise: 6m, Feet: 0m });

        CeilingPlan(test);

        // A value between a ceiling label and other words for a height belongs to the words below it, as the row above shows.
        TextPiece[] column = [P("EL.4064", 300, 300), P("U/S CLG", 300, 304.1), P("EL.3200", 300, 310.3), P("U/S CLG", 300, 314.3), P("EL.2550", 300, 318)];
        string Ceilings(params TextPiece[] pieces) => string.Join(";", Vertical.Read(1, pieces, "").Where(n => n.Surface == "Ceiling datum").OrderBy(n => n.At!.Value.Y).Select(n => n.Line));
        test("EL.2550 over INTERIOR WALL HT is no underside of ceiling", Ceilings([.. column, P("INTERIOR WALL HT", 300, 322.1)]) == "U/S CLG EL.4064;U/S CLG EL.3200");
        test("Nor over WINDOW HEAD", !Ceilings([.. column[3..], P("WINDOW HEAD", 300, 322.1)]).Contains("2550"));
        Is("a small note under its value", Read(P("ROOF", 300, 300), P("177' - 4\"", 300, 306), new TextPiece("MAX HEIGHT", new(300, 312), 1.5) { W = 9, H = 1.5 }, P("UPPER FLOOR", 300, 365), P("159' - 11\"", 300, 371)), "Level 177.33; Level 159.92");
        Is("a remark in brackets under its value", Read(P("MAIN FLOOR", 300, 300), P("EL.365.97", 300, 304.1), P("(DOOR SILL)", 300, 308)), "Level 1200.69");
        // Labels over their values, one under another: every label keeps its own.
        string Heights(params string[] texts) => string.Join(";", Vertical.Read(1, texts.Select((t, i) => P(t, 300, 300 + 4 * i)), "").OrderBy(n => n.At!.Value.Y).Select(n => n.Line));
        test("CLG HT over 9'-0\", WALL HT over 8'-0\", DOOR HEAD over 7'-0\": both heights are kept", Heights("CLG HT", "9'-0\"", "WALL HT", "8'-0\"", "DOOR HEAD", "7'-0\"") == "CLG HT 9'-0\";WALL HT 8'-0\"");
        test("The same with every value over its label", Heights("9'-0\"", "CLG HT", "8'-0\"", "WALL HT") == "CLG HT 9'-0\";WALL HT 8'-0\"");
        Is("a ceiling's elevation over a window head with its own", Read(P("MAIN FLOOR CEILING", 300, 300), P("109'-0\"", 300, 304), P("WINDOW HEAD", 300, 308), P("107'-0\"", 300, 312), P("MAIN FLOOR", 300, 350), P("100'-0\"", 300, 354)), "Ceiling datum 109; Level 100");
        test("Control: without such words the label takes the value under it", Ceilings(column[3..]) == "U/S CLG EL.2550");
        HeightNote survey = Vertical.Read(1, "MFE: 58.40").Single();
        test("MFE: 58.40 on a set drawn in feet keeps its unit open", Vertical.Settle(survey, "imperial") == survey && Vertical.Settle(survey, "metric").Unit == Vertical.MetresMetric
            && Vertical.Settle(Vertical.Read(1, "FFE 58.40").Single(), "imperial").Unit == Vertical.FeetImperial);

        // Dimensions between markers.
        TextPiece[] storey = [P("UPPER CEILING", 300, 268), P("992' - 9 1/2\"", 300, 272), P("UPPER FLOOR", 300, 300), P("984' - 9\"", 300, 304), P("8' - 0 1/4\"", 330, 285)];
        List<HeightNote> Page(params TextPiece[] pieces) => Blueprint.PageHeights(1, [.. pieces], string.Join("\n", pieces.Select(p => p.Text))).ToList();
        test("A dimension within a quarter inch of the two levels it lies between is that ceiling height, as printed",
            Page(storey).Count(n => n.Surface == "Ceiling" && Math.Abs(n.Feet - (8m + .25m / 12)) < .0001m) == 1);
        test("Half an inch away is not", !Page([.. storey.Take(4), P("8' - 1\"", 330, 285)]).Any(n => n.Surface == "Ceiling"));
        TextPiece[] tail = [P("UPPER CEILING", 300, 268), P("118'-0\"", 300, 272), P("UPPER FLOOR", 300, 300), P("110'-0\"", 300, 304)];
        test("A dimension that is only the tail of a marker's value (8'-0\" beside 118'-0\") is still read", Page([.. tail, P("8'-0\"", 330, 276)]).Any(n => n.Surface == "Ceiling" && n.Feet == 8m));
        test("A dimension lettered as two texts (8' then - 3\") is measured whole", Page([P("UPPER CEILING", 300, 268), P("118'-3\"", 300, 272), .. tail.Skip(2), P("8'", 330, 285), P("- 3\"", 336, 285)]).Any(n => n.Surface == "Ceiling" && n.Feet == 8.25m));
        // 9'-0" has more marks than digits, so its middle character is a foot mark: still a value lettered like its name.
        TextPiece[] small = [P("TO 3RD FLOOR", 300, 300), P("19'-0\"", 300, 296) with { Size = 1 }, P("TO 2ND FLOOR", 300, 335), P("9'-0\"", 300, 331) with { Size = 1 }, P("TO GROUND FLOOR", 300, 366), P("0'-0\"", 300, 362) with { Size = 1 }];
        test("Values whose middle character is a foot mark are read, and are not dimensions", Page(small) is { Count: 3 } three && three.All(n => n is { Surface: "Level", Datum: true }));
        // The same storeys marked again on the far side of the sheet, a little higher.
        test("A marker's own value is no dimension to the far column either", Page([.. small, .. small.Select(p => p with { At = new(600, p.At.Y - 7) })]).All(n => n.Surface == "Level"));
        // Two drawings, one above the other: the storey dimension of the upper one lies between its ground floor and the lower one's ceiling.
        TextPiece[] Drawing(double y) => [P("UPPER CEILING", 300, y), P("28'-0\"", 300, y + 4), P("UPPER FLOOR", 300, y + 31), P("19'-0\"", 300, y + 35), P("LOWER FLOOR", 300, y + 66), P("10'-0\"", 300, y + 70)];
        test("A storey dimension is not a ceiling height taken from the level lines of two drawings", Page([.. Drawing(100), .. Drawing(320), P("9'-0\"", 330, 150)]).SingleOrDefault(n => n.Feet == 9m)?.Surface == "Floor to floor");
        test("The same dimension beside its own ceiling is", Page([.. Drawing(100), .. Drawing(320), P("9'-0\"", 330, 117)]).Any(n => n.Surface == "Ceiling" && n.Feet == 9m));
        test("An exact pair of levels is not put in doubt by one that only comes close", Page([.. tail, P("MAIN FLOOR", 300, 340), P("101'-11 3/4\"", 300, 344), P("8'-0\"", 330, 302)]).Any(n => n.Surface == "Ceiling" && n.Feet == 8m));
        TextPiece[] spots = [P("EL. 44.50'", 300, 300), P("EL. 37.4'", 300, 330)];
        test("Bare spot elevations get no allowance", !Page([.. spots, P("7'-1\"", 320, 315)]).Any(n => n.Surface == "Floor to floor") && Page([P("EL. 44.50'", 300, 300), P("EL. 37.50'", 300, 330), P("7'-0\"", 320, 315)]).Any(n => n.Surface == "Floor to floor"));
        TextPiece[] twoUnits = [P("T.O. PLATE", 300, 268), P("25.10 m (82.33 ft)", 300, 272), P("T.O. LEVEL 4", 300, 300), P("22.35 m (73.33 ft)", 300, 304), P("9' - 0\"", 330, 285)];
        test("A value in two units is joined to its label and measured in feet", Page(twoUnits).Count(n => n.Surface == "Plate" && n.Feet is 9m or 82.33m) == 2);
        test("A marker named like the plan's title is kept", Page([P("UPPER FLOOR PLAN", 500, 600), .. Two("UPPER FLOOR", "159'-10\"", "MAIN FLOOR", "148'-8\"")]).Any(n => n.Surface == "Level" && Math.Round(n.Feet, 2) == 159.83m));
        TextPiece Turn(string text, double x, double y) => new(text, new(x, y), 3) { W = 3, H = text.Length * 1.6 };
        TextPiece[] pair = [P("UPPER CEILING", 300, 268), P("118'-0\"", 300, 272), P("UPPER FLOOR", 300, 300), P("110'-0\"", 300, 304), Turn("8'-0\"", 330, 285)];
        test("A turned dimension between two levels is that ceiling height; lettered DOOR HEIGHT it is not",
            Page(pair).Any(n => n.Surface == "Ceiling" && n.Feet == 8m) && !Page([.. pair, Turn("DOOR HEIGHT", 336, 285)]).Any(n => n.Surface == "Ceiling" && n.Feet == 8m));
        // Two views, one over the other, with storeys of one height: the dimension belongs to the levels around it.
        TextPiece[] View(double y) => [P("LEVEL 3", 300, y), P("349.100", 300, y + 4), P("LEVEL 2", 300, y + 32), P("346.200", 300, y + 36), P("LEVEL 1", 300, y + 64), P("343.300", 300, y + 68)];
        var views = Page([.. View(100), .. View(400), P("2900", 270, 420)]);
        test("The same storey height in two views is dimensioned between the nearest levels", views.Single(n => n.Surface == "Floor to floor").Line == "2900 (LEVEL 2 346.200 to LEVEL 3 349.100)");
        var levels = Page(Two("L2", "3800", "L1", "0"));
        test("A marker's own value is not a dimension to it", levels.Count == 2 && levels.All(n => n.Surface == "Level"));
        test("A roof is not a floor to measure from", !Page([.. Two("UPPER ROOF", "240'-10\"", "ROOF", "231'-9\""), P("9'-1\"", 330, 322)]).Any(n => n.Surface == "Floor to floor")
            && Page([.. Two("ROOF", "231'-9\"", "2ND FLOOR", "221'-8\""), P("10'-1\"", 330, 322)]).Any(n => n.Surface == "Floor to floor"));

        // A dimension read by both readers is one reading, although they round its sixteenths differently.
        var both = new HeightCollector();
        both.Merge(HeightCollector.Read(1, [.. storey], string.Join("\n", storey.Select(p => p.Text)), null));
        both.AddDimensions(1, [new HeightNote(1, "Ceiling", 8.0208m, "8' - 0 1/4\" (Floor: UPPER FLOOR to Ceiling: UPPER CEILING)", "") { At = new(330, 285), Method = Dimensions.Method }]);
        test("The same dimension read twice is kept once", both.Finish().Notes.Count(n => n.Surface == "Ceiling") == 1);

        // A marker is evidence only: placed inside a room it proposes nothing, even at a likely room height.
        var trace = new Trace(Guid.NewGuid(), 1, true, [new(200, 200), new(400, 200), new(400, 400), new(200, 400)], 0, 1, []);
        var job = new Project { Name = "Datum", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, new(new(0, 0), new(100, 0), 10)).Add(trace);
        var datum = Vertical.Read(1, Two("MAIN CEILING", "9'-0\"", "MAIN FLOOR", "0\"", 5, 32), "").ToList();
        var proposal = HeightResolver.Propose(trace, job.Traces, datum, _ => null);
        test("A ceiling marker is read as an elevation", datum.Any(n => n is { Surface: "Ceiling datum", Feet: 9m, Datum: true }));
        test("A ceiling marker inside a room never sets its height", proposal.Status == HeightStatus.Missing && proposal.Feet == null && proposal.Explanation.Contains("elevation from the project datum"));
        test("The same value without the marker would have been used", HeightResolver.Propose(trace, job.Traces, datum.Select(n => n with { Datum = false }).ToList(), _ => null).Feet == 9m);
        var plates = Vertical.Read(1, [P("MAIN TOP PLATE EL. 8.50'", 300, 300), P("LOWER TOP PLATE EL. 1.50'", 300, 340)], "").ToList();
        test("Markers are classed as contextual, also a plate at a room height or near zero", plates.Count == 2 && Readings.Classify([.. datum, .. plates], _ => false).All(c => c.Class == Readings.Contextual));
    }

    // 0.2.3.6: heights tagged on reflected ceiling plans, with what looks like them on the same sheets.
    static void CeilingPlan(Action<string, bool> test)
    {
        TextPiece title = new("REFLECTED CEILING PLAN", new(500, 650), 6) { W = 90, H = 6 };
        string Tags(IReadOnlyList<Seg> strokes, params TextPiece[] pieces) => string.Join("; ", CeilingTags.Read(1, "", [title, P("CORRIDOR", 100, 100), P("OFFICE", 100, 200), .. pieces], [], () => strokes)
            .Select(n => $"{n.Surface} {n.Feet.ToString("0.##", CultureInfo.InvariantCulture)}{(n.Approximate ? " approximate" : "")}"));
        void Is(string label, string got, string expected) => test($"Ceiling plan: {label}: {(expected.Length == 0 ? "nothing" : expected)}{(got == expected ? "" : " but read " + got)}", got == expected);
        foreach (var (finish, height, expected) in new[]
        {
            ("GB", "3000", "Ceiling 9.84"), ("EX GWB", "± 2440", "Ceiling 8.01 approximate"), ("GWB-1", "2750", "Ceiling 9.02"), ("CONC.", "2900", "Ceiling 9.51"), ("SLAB", "2440", "Ceiling 8.01"),
            ("ACP1", "3050", "Acoustic 10.01"), ("ACT", "@ 2700", "Acoustic 8.86"), ("EX. B'HD", "@3200", "Bulkhead 10.5"), ("GYP. BD.", "9'-0\"", "Ceiling 9"),
            ("C02", "2900 AFF", "Ceiling 9.51"), ("C1", "7' - 10 1/2\"", "Ceiling 7.88"), ("CR1", "7' - 10 1/2\"", ""), ("OFFICE", "±9'-0\"", "Ceiling 9 approximate"), ("OFFICE", "+8'-6\"", "Ceiling 8.5"), ("OFFICE", "8'-0\" A.F.F.", "Ceiling 8"), ("OFFICE", "2591mm", "Ceiling 8.5"),
            // Refused: a plain number under a room name or number, a door size, a level, a height no ceiling has.
            ("OFFICE", "3018", ""), ("204", "2800", ""), ("NEW", "2868", ""), ("OFFICE", "9'-0\"", ""), ("OFFICE", "+4879", ""), ("GB", "1200", ""), ("GB", "9223", ""), ("GB", "±5'-0\"", ""), ("GBR", "3000", "")
        }) Is($"{finish} over {height}", Tags([], P(finish, 300, 300), P(height, 300, 304.5)), expected);
        // What is mounted or set out at a height is no ceiling, whether named over, under or beside the height.
        foreach (var hung in new[] { "PENDANT LIGHT", "EXIT SIGN", "TOP OF MIRROR", "DOOR HEAD", "JOISTS", "SPACING" })
            Is($"{hung} over 7'-0\" AFF or @ 2400", Tags([], P(hung, 300, 300), P("7'-0\" AFF", 300, 304.5), P(hung, 400, 300), P("@ 2400", 400, 304.5)), "");
        Is("7'-0\" AFF over TO U/S OF LIGHT", Tags([], P("7'-0\" AFF", 300, 300), P("TO U/S OF LIGHT", 300, 304.5)), "");
        Is("SCONCE beside 7'-0\" AFF", Tags([], P("SCONCE", 285, 300), P("7'-0\" AFF", 300, 300)), "");
        Is("a light farther away changes nothing", Tags([], P("PENDANT LIGHT", 300, 280), P("±9'-0\"", 300, 300)), "Ceiling 9 approximate");
        Is("GWB SOFFIT is a bulkhead", Tags([], P("GWB SOFFIT", 300, 300), P("7'-6\" AFF", 300, 304.5)), "Bulkhead 7.5");
        Is("SUSPENDED T-BAR is acoustic", Tags([], P("SUSPENDED T-BAR CEILING", 300, 300), P("±9'-0\"", 300, 304.5)), "Acoustic 9 approximate");
        Is("a finish two lines up belongs to something else", Tags([], P("GB", 300, 290), P("3000", 300, 300)), "");
        Is("a height turned on its side", Tags([], new TextPiece("±2440", new(300, 300), 3) { W = 3, H = 8 }), "");
        Seg[] line = [new(new(250, 303), new(350, 303)), new(new(249, 304), new(251, 302)), new(new(349, 304), new(351, 302))];
        Is("±3700 on a dimension line is a width", Tags(line, P("±3700", 300, 300)), "");
        Is("the same over a line without ticks is a tag", Tags(line[..1], P("±3700", 300, 300)), "Ceiling 12.14 approximate");
        test("Ceiling tags need a sheet titled as a ceiling plan", CeilingTags.Sheet([title, P("A", 1, 1), P("B", 2, 2)]) && !CeilingTags.Sheet([P("REFLECTED CEILING PLAN", 1, 1), P("A", 1, 1), P("B", 2, 2)])
            && !CeilingTags.Sheet([title with { Text = "SEE CEILING PLAN" }, P("A", 1, 1), P("B", 2, 2)]));
        test("GB over 3000 keeps its unit open until the set proves metric; 2591mm is settled", CeilingTags.Read(1, "", [title, P("GB", 300, 300), P("3000", 300, 304.5), P("GB", 400, 300), P("2591mm", 400, 304.5)], [], () => []).Select(n => n.Unit).SequenceEqual([Vertical.MillimetresInferred, null]));
        // A type code is not proof of drywall: C1 may be tile in the sheet's own list.
        HeightNote Coded(string code) => CeilingTags.Read(1, "", [title, P(code, 300, 300), P("9'-0\"", 300, 304.5)], [], () => []).Single();
        decimal? Applied(HeightNote n, Dictionary<string, string>? legend) => HeightResolver.Propose(ReliabilityChecks.Room(), [ReliabilityChecks.Room()], [Vertical.Meaning(n, legend, new Dictionary<string, string>())], _ => null).Feet;
        test("Ceiling plan: C1 over 9'-0\" is never applied without a legend entry", Coded("C1").Tag == "C1" && Applied(Coded("C1"), null) == null);
        test("Ceiling plan: GWB over 9'-0\" needs no legend", Coded("GWB").Tag == null && Applied(Coded("GWB"), null) == 9);
        test("Ceiling plan: GWB-1 follows the legend", Applied(Coded("GWB-1"), new() { ["GWB-1"] = "GYPSUM BOARD CEILING" }) == 9
            && Vertical.Meaning(Coded("GWB-1"), new Dictionary<string, string> { ["GWB-1"] = "SUSPENDED ACOUSTIC TILE" }, new Dictionary<string, string>()).Surface == "Acoustic");
        test("A tag already read by its label is not read twice", !CeilingTags.Read(1, "", [title, P("ACT", 300, 300), P("2440", 300, 304.5)], [new(1, "Acoustic", 2440m / 304.8m, "ACT 2440", "") { At = new(300, 300) }], () => []).Any());
    }
}
