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
            // 0.2.3.7: ceiling notes. A dash between label and height, words around a named ceiling, inches and E = values.
            ("CEILING - 9'-0\"", "Ceiling", 9m, null, null, false),
            ("U/S CONC. CEILING - 112'-11\"", "Ceiling datum", 112m + 11m / 12, null, null, false),
            ("U/S GB BULKHEAD - 109'-0\"", "Bulkhead", 109m, null, null, false),
            ("LOWER FLOOR -10'-6\"", "Level", -10.5m, null, "LOWER FLOOR", false),
            ("MFE -86.40", "Floor", 86.4m / .3048m, null, null, false),
            ("MAIN FLOOR LEVEL - 230.85m", "Level", 230.85m / .3048m, null, "MAIN FLOOR LEVEL", false),
            ("CEILING HEIGHT OF ±9'-0\"", "Ceiling", 9m, null, null, true),
            ("EXISTING CEILING AT 2845 (SITE CONFIRM)", "Ceiling", 2845m / 304.8m, null, null, false),
            ("7'-6\" EXIST CLG HT)", "Ceiling", 7.5m, null, null, false),
            ("CH: 7'-10\"+/- EX", "Ceiling", 7m + 10m / 12, null, null, true),
            ("7'-0\" TO B.H.", "Bulkhead", 7m, null, null, false),
            ("9'-1 1/2\" GYPSUM BOARD CEILING", "Ceiling", 9.125m, null, null, false),
            ("1 HOUR F.R.R. GYPSUM BOARD CEILING @ 2440mm", "Ceiling", 2440m / 304.8m, null, null, false),
            ("GYPSUM BOARD SUSPENDED CEILING 9'-0\"", "Ceiling", 9m, null, null, false),
            ("SUSPENDED CEILING 9'-0\"", "Acoustic", 9m, null, null, false),
            ("ACT CEILING HEIGHT 9'-0\"", "Acoustic", 9m, null, null, false),
            ("SUSPENDED 9'-0\" CEILING HEIGHT", "Acoustic", 9m, null, null, false),
            ("GWB SUSPENDED CEILING HEIGHT 9'-0\"", "Ceiling", 9m, null, null, false),
            ("ACT @ 96 1/2\"", "Acoustic", 96.5m / 12, null, null, false),
            ("G.B. BULKHEAD @ 106\"", "Bulkhead", 106m / 12, null, null, false),
            ("GB BULKHEAD - E = 108\"", "Bulkhead", 9m, null, null, false),
            ("BULKHEAD @ E = 7' 2\"", "Bulkhead", 7m + 2m / 12, null, null, false),
            ("8'-6\" CLEAR", "Ceiling", 8.5m, null, null, false),
            // A sloped ceiling with one height stays a flag. An acoustic ceiling is one without a height too.
            ("VAULTED CEILING 12'-0\"", "Vault", 12m, null, null, false),
            ("VAULT CLG 12'-0\"", "Vault", 12m, null, null, false),
            ("CATHEDRAL CEILING 14'-0\"", "Vault", 14m, null, null, false),
            ("SLOPED CEILING 9'-0\"", "Vault", 9m, null, null, false),
            ("SCISSOR CEILING 9'-0\"", "Vault", 9m, null, null, false),
            ("GREAT ROOM VAULTED CEILING 14'-0\"", "Vault", 14m, "GREAT ROOM", null, false),
            ("ACT CLG", "Acoustic", 0, null, null, false),
            ("SUSP. CLG", "Acoustic", 0, null, null, false),
            ("T-BAR", "Acoustic", 0, null, null, false),
            ("ACOUSTICAL CLG", "Acoustic", 0, null, null, false),
            ("EXISTING ACOUSTIC TILE CEILING", "Acoustic", 0, null, null, false),
            // Must still be refused: limits and clearances wherever the word stands.
            ("PROVIDE MIN. 7'-0\" CLG", null, 0, null, null, false),
            ("BSMT MIN 7'-0\" CLG", null, 0, null, null, false),
            ("NOT LESS THAN 7'-0\" CLG", null, 0, null, null, false),
            ("AT LEAST 7'-0\" CLG", null, 0, null, null, false),
            ("ALLOW MAX 12'-0\" CLG", null, 0, null, null, false),
            ("MAINTAIN MIN. 6'-8\" CLEAR", null, 0, null, null, false),
            ("STAIR HEADROOM 6'-8\" CLEAR", null, 0, null, null, false),
            ("OPENING 7'-0\" CLEAR", null, 0, null, null, false),
            ("DRIVEWAY 20'-0\" CLEAR", null, 0, null, null, false),
            ("OVERHEAD DOOR CLEAR HEIGHT 12'-0\"", null, 0, null, null, false),
            ("CEILING HEIGHT OVER 14'-4\"", null, 0, null, null, false),
            ("10'+ CEILINGS", null, 0, null, null, false),
            ("LOW CEILING HEIGHT (<2.1m)", null, 0, null, null, false),
            ("CEILING HEIGHT VARIES 9'-0\" TO 12'-0\"", null, 0, null, null, false),
            // Must still be refused: the height of something else, sizes, spacings and specification numbers.
            ("CEILING FAN, 9' AFF", null, 0, null, null, false),
            ("94\" AFF OR ABOVE CEILING", null, 0, null, null, false),
            ("DOME LIGHT AT +90\" OR CEILING MOUNTED", null, 0, null, null, false),
            ("PIPE AT CEILING 7'-0\"", null, 0, null, null, false),
            ("DOOR HEAD TO U/S CEILING 7'-0\"", null, 0, null, null, false),
            ("CROWN MOULDING AT CEILING 9'-0\"", null, 0, null, null, false),
            ("SPRINKLER CEILING AT 2845 (SITE CONFIRM)", null, 0, null, null, false),
            ("COLOUR SCHEME FOR DINING CEILING AT 2845 (SITE CONFIRM)", null, 0, null, null, false),
            ("EXISTING CEILING EL 32'-0\" (SITE CONFIRM)", null, 0, null, null, false),
            ("NEW CEILING AT 45'-0\" (SITE CONFIRM)", null, 0, null, null, false),
            ("ACT @ 276\"", null, 0, null, null, false),
            ("EXISTING CEILING AT APPROX 2845 (SITE CONFIRM)", "Ceiling", 2845m / 304.8m, null, null, true),
            ("ROOM 2105 CEILING", null, 0, null, null, false),
            ("10'x1' PERFORATED ALUMINUM SOFFIT", null, 0, null, null, false),
            ("14.4' CEILING OUTLINE", null, 0, null, null, false),
            ("ACT 24\" X 48\"", null, 0, null, null, false),
            ("ACT @ 48\" O.C.", null, 0, null, null, false),
            ("BULKHEAD 1'-0\" BELOW CEILING", null, 0, null, null, false),
            ("16MM GWB CEILING @ 400", null, 0, null, null, false),
            ("GWB - 16MM", null, 0, null, null, false),
            ("NEW BULKHEAD AT 4'-0\" (SITE CONFIRM)", null, 0, null, null, false),
            ("GB - P @ 3000", null, 0, null, null, false),
            ("09 2900 GYPSUM BOARD CEILING", null, 0, null, null, false),
            ("LEVEL 2 - 2.40", null, 0, null, null, false),
            ("CEILING -2'-0\"", null, 0, null, null, false),
            // Must still be refused as acoustic: a removed ceiling, a wall panel, a statute, tile that is not a ceiling.
            ("REMOVE ACT CLG", null, 0, null, null, false),
            ("EXISTING ACT CEILING TO BE", null, 0, null, null, false),
            ("ACOUSTIC WALL PANEL", null, 0, null, null, false),
            ("BUILDING CODE ACT", null, 0, null, null, false),
            ("GWB SUSPENDED CEILING", null, 0, null, null, false),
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
        Ceilings(test);
        OtherNames(test);
        LowWalls(test);
        MainCeiling(test);
        PrintedWalls(test);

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
        Is("a bulkhead's ceiling is another one", Read(Two("U/S BULKHEAD CEILING", "103962", "MAIN FLOOR", "100000")), "Bulkhead 341.08 mm; Level 328.08 mm");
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

    // 0.2.3.7: ceiling notes that need their place on the sheet, the set's own lists, and what the contractor is told about them.
    static TextPiece L(string text, double left, double y) => new(text, new(left + text.Length * .8, y), 3) { W = text.Length * 1.6, H = 3 };
    static void Ceilings(Action<string, bool> test)
    {
        TextPiece title = new("REFLECTED CEILING PLAN", new(500, 650), 6) { W = 90, H = 6 };
        TextPiece[] filler = [P("CORRIDOR", 100, 600), P("OFFICE", 100, 560)];
        string One(HeightNote n) => $"{n.Surface} {n.Feet.ToString("0.##", CultureInfo.InvariantCulture)}{(n.Room == null ? "" : " in " + n.Room)}{(n.Datum ? " elevation" : "")}{(n.Finish == null ? "" : " [" + n.Finish + "]")}{(n.Tag == null ? "" : " tag " + n.Tag)}{(n.Unit?.EndsWith(Vertical.NoLegend) == true ? " no legend" : "")}";
        string All(IEnumerable<HeightNote> notes) => string.Join("; ", notes.OrderBy(n => n.At?.Y).ThenBy(n => n.At?.X).Select(One));
        void Is(string label, string got, string expected) => test($"Ceilings: {label}: {(expected.Length == 0 ? "nothing" : expected)}{(got == expected ? "" : " but read " + got)}", got == expected);
        // One page read the way a drawing set is: its notes, its ceiling plan tags and its own lists.
        List<HeightNote> Set(bool plan, params TextPiece[] pieces)
        {
            List<TextPiece> lines = [.. pieces, .. filler];
            if (plan) lines.Add(title);
            var set = new HeightCollector();
            var page = HeightCollector.Read(1, lines, "", null);
            set.Merge(page);
            if (plan) set.AddDimensions(1, CeilingTags.Read(1, "", lines, page.Notes, () => [], true));
            return set.Finish().Notes;
        }

        // An underside far above 60 ft is an elevation, a negative floor stays negative, and materials are named.
        foreach (var (text, expected) in new[]
        {
            ("U/S CONC. CEILING - 112'-11\"", "Ceiling datum 112.92 elevation"), ("U/S GB BULKHEAD - 109'-0\"", "Bulkhead 109 elevation"),
            ("CONCRETE CEILING @ 2900", "Ceiling 9.51 [concrete, not drywall]"), ("LOBBY WOOD CEILING 10'-0\"", "Ceiling 10 in LOBBY WOOD [wood, not drywall]"),
            ("METAL CEILING 9'-0\"", "Ceiling 9 [metal, not drywall]"), ("WOOD SHOP CEILING 10'-0\"", "Ceiling 10 in WOOD SHOP"), ("U/S GWB CEILING 9'-0\"", "Ceiling 9")
        }) Is(text, All(Vertical.Read(1, text)), expected);

        // One line with finish and height is a ceiling only on a ceiling plan: elsewhere GB is as often the board of a wall.
        foreach (var (text, expected) in new[]
        {
            ("GB - P @ 3000", "Ceiling 9.84"), ("GB @ 108\"", "Ceiling 9"), ("GB - BH @ 2970±", "Bulkhead 9.74"), ("ACS1 @ 3450", "Acoustic 11.32"), ("GB @ 16\" O.C.", ""), ("GB 3000", ""), ("GB LIGHT COVE @ 3000", ""), ("GB @ 1200", "")
        }) { Is(text + " on a ceiling plan", All(Set(true, P(text, 300, 300))), expected); if (text.StartsWith("GB") && !text.Contains("BH")) Is(text + " elsewhere", All(Set(false, P(text, 300, 300))), ""); }

        // Tags over a height: finishes that are no drywall ceiling, and marks with no finish at all.
        foreach (var (finish, height, expected) in new[]
        {
            ("CONC.", "2900", "Ceiling 9.51 [concrete, not drywall]"), ("PLYWOOD", "2900", "Ceiling 9.51 [wood, not drywall]"), (". GB", "2900", "Ceiling 9.51"), ("XST'G GWB", "2900", "Ceiling 9.51"), ("MTL DECK", "4355", "Structure AFF 14.29"),
            ("EXPOSED", "4355", "Structure AFF 14.29"), ("ATC", "2900", "Acoustic 9.51"), ("GB - BH", "2900", "Bulkhead 9.51"), ("OFFICE", "±9'-0\"", "Ceiling 9 [" + CeilingNotes.NotKnown + "]"), ("CC", "3000", "")
        }) Is($"{finish} over {height}", All(Set(true, P(finish, 300, 300), P(height, 300, 304.5))), expected);

        Is("AB1 over ±9'-0\", a code the set does not explain", All(Set(true, P("AB1", 300, 300), P("±9'-0\"", 300, 304.5))), "Ceiling 9 [" + CeilingNotes.NotKnown + "]");

        // A label over or beside its height.
        Is("U/S SOFFIT over 103 050", All(Set(false, P("U/S SOFFIT", 300, 300), P("103 050", 300, 304.5))), "Bulkhead 338.09 elevation");
        Is("ACOUSTIC TILE CEILING over AT 2743mm AFF", All(Set(false, P("ACOUSTIC TILE CEILING", 300, 300), P("AT 2743mm AFF", 300, 304.5))), "Acoustic 9");
        Is("EXISTING BULKHEAD: over E = 106\"", All(Set(false, P("EXISTING BULKHEAD:", 300, 300), P("E = 106\"", 300, 304.5))), "Bulkhead 8.83");
        Is("a height far under the label", All(Set(false, P("U/S SOFFIT", 300, 300), P("AT 2743mm AFF", 300, 312))), "");
        Is("one height between two labels", All(Set(false, P("U/S SOFFIT", 300, 300), P("AT 2743mm AFF", 300, 304.5), P("EX. CEILING LEVEL", 300, 300.5))), "");
        Is("PENDANT AT CEILING over @ 2400", All(Set(false, P("PENDANT AT CEILING", 300, 300), P("@ 2400", 300, 304.5))), "");
        Is("one height between a label and words for another height", All(Set(false, P("U/S SOFFIT", 300, 300), P("AT 2743mm AFF", 300, 304.5), P("SILL HEIGHT", 300, 309))), "");
        Is("a height in much larger lettering", All(Set(false, P("U/S SOFFIT", 300, 300), P("AT 2743mm AFF", 300, 306) with { Size = 6 })), "");
        Is("a height right after the label", All(Set(false, L("U/S SOFFIT", 300, 300), L("AT 2743mm AFF", 319, 300))), "Bulkhead 9");
        Is("a height far right of the label", All(Set(false, L("U/S SOFFIT", 300, 300), L("AT 2743mm AFF", 340, 300))), "");
        Is("turned sideways, 4370 beside CLEAR TO CEILING", All(Set(false, new TextPiece("CLEAR TO CEILING", new(300, 300), 3) { W = 3, H = 25 }, new TextPiece("4370", new(305, 300), 3) { W = 3, H = 6 })), "Ceiling 14.34");
        Is("turned sideways, 4370 beside CEILING", All(Set(false, new TextPiece("EXISTING CEILING", new(300, 300), 3) { W = 3, H = 25 }, new TextPiece("4370", new(305, 300), 3) { W = 3, H = 6 })), "");

        // CLEAR beside a dimension is a width; a height over HEADROOM LINE belongs to the stair.
        Is("7'-0\" over CLEAR", All(Set(false, P("7'-0\"", 300, 300), P("CLEAR", 300, 304.5))), "");
        Is("7'-0\" CLEAR over HEADROOM LINE", All(Set(false, P("7'-0\" CLEAR", 300, 300), P("HEADROOM LINE", 300, 304.5))), "");
        Is("7'-0\" CLEAR over OFFICE", All(Set(false, P("7'-0\" CLEAR", 300, 300), P("OFFICE", 300, 304.5))), "Ceiling 7");

        // A legend's sample tag and the lines of an abbreviation list explain signs; the same texts elsewhere are notes.
        TextPiece[] sample = [L("ACT", 104, 113), L("8'-0\"", 104, 116)], explained = [L("CEILING MATERIAL", 122, 111), L("HEIGHT A.F.F.", 122, 118), L("RECESSED LIGHT FIXTURE", 122, 126), L("SMOKE DETECTOR", 122, 134)];
        Is("ACT over 8'-0\" as the sample under LEGEND", All(Set(true, [L("LEGEND:", 100, 101), .. sample, .. explained])), "");
        Is("the same under another word", All(Set(true, [L("PANTRY", 100, 101), .. sample, .. explained])), "Acoustic 8");
        Is("the same without the explanations", All(Set(true, [L("LEGEND:", 100, 101), .. sample])), "Acoustic 8");
        Is("a tag far from the legend", All(Set(true, [L("LEGEND:", 100, 101), .. explained, P("ACT", 400, 300), P("8'-0\"", 400, 304.5)])), "Acoustic 8");
        TextPiece[] list = [L("O/H", 100, 100), L("OVERHEAD", 121, 100), L("OTA", 100, 105), L("OPEN TO ABOVE", 121, 105), L("OTB", 100, 110), L("OPEN TO BELOW", 121, 110), L("OWSJ", 100, 115), L("OPEN WEB STEEL JOIST", 121, 115)];
        Is("OPEN TO ABOVE and OPEN TO BELOW in a list of abbreviations", All(Set(false, list)), "");
        Is("OPEN TO ABOVE beside a room number", All(Set(false, L("M106", 100, 105), L("OPEN TO ABOVE", 121, 105))), "Open to above 0");

        // Heights right under the numbers of three rooms, all placed alike.
        TextPiece[] rooms = [P("M102", 200, 300), P("8'-6\"", 200, 304.5), P("M103", 300, 340), P("9'-0\"", 300, 344.5), P("M104", 400, 380), P("8'-0\"", 400, 384.5)];
        string unknown = " [" + CeilingNotes.NotKnown + "]";
        Is("heights under three room numbers", All(Set(true, rooms)), $"Ceiling 8.5{unknown}; Ceiling 9{unknown}; Ceiling 8{unknown}");
        Is("heights under two room numbers", All(Set(true, rooms[..4])), "");
        Is("heights under three room numbers, each placed differently", All(Set(true, [.. rooms.Select((r, i) => r with { At = new(r.At.X, r.At.Y + (i % 2) * (i - 3) * .6) })])), "");
        Is("the same on another sheet", All(Set(false, rooms)), "");
        Is("heights under each other, as in a schedule", All(Set(true, [.. rooms, .. rooms.Where(r => r.Text.Contains('"')).Select(r => r with { Text = "7'-0\"", At = new(r.At.X, r.At.Y + 5) })])), "");

        // The set's own list of ceiling types.
        TextPiece[] tag = [P("C1", 500, 300), P("9'-0\"", 500, 304.5)];
        TextPiece[] Types(string heading, string first, string second) => [L(heading, 100, 100), L("C1", 100, 108), L(first, 115, 108), L("C2", 100, 114), L(second, 115, 114)];
        string Under(bool plan, string heading, string first, string second = "PAINTED GYPSUM BOARD") => All(Set(plan, [.. tag, .. Types(heading, first, second)]));
        Is("C1 is tile in the list", Under(true, "CEILING TYPES", "2X4 LAY-IN ACOUSTIC CEILING TILE"), "Acoustic 9 tag C1");
        Is("C1 is gypsum board with acoustic insulation", Under(true, "CEILING TYPES", "GYPSUM BOARD C/W ACOUSTIC INSULATION"), "Ceiling 9 tag C1");
        Is("C1 is something else", Under(true, "CEILING TYPES", "STRETCHED FABRIC"), "Other finish 9 tag C1");
        Is("C1 is a wall in the list", Under(true, "ASSEMBLY TYPES", "GYPSUM BOARD PARTITION"), "Ceiling 9 tag C1 no legend");
        Is("C1 has its meaning under it", All(Set(true, [.. tag, L("CEILING TYPES", 100, 100), L("C1", 100, 108), L("ACOUSTIC TILE", 100, 112), L("C2", 100, 120), L("PAINTED GYPSUM BOARD", 100, 124)])), "Acoustic 9 tag C1");
        Is("C1 beside one text, not in a list", All(Set(true, [.. tag, .. Types("CEILING TYPES", "ACOUSTIC TILE", "")[..3]])), "Ceiling 9 tag C1 no legend");
        Is("C1 far from the heading", All(Set(true, [.. tag, L("CEILING TYPES", 700, 100), .. Types("", "ACOUSTIC TILE", "PAINTED GYPSUM BOARD")[1..]])), "Ceiling 9 tag C1 no legend");
        Is("C1 in a list with no heading", All(Set(true, [.. tag, L("CORRIDOR", 100, 100), .. Types("CEILING TYPES", "GYPSUM BOARD", "PLASTER ON LATH")[1..]])), "Ceiling 9 tag C1 no legend");
        Is("C1 defined twice", All(Set(true, [.. tag, .. Types("CEILING TYPES", "GYPSUM BOARD", "PLASTER ON LATH"), .. Types("CEILING TYPES", "ACOUSTIC TILE", "PLASTER ON LATH").Select(t => t with { At = new(t.At.X + 200, t.At.Y) })])), "Ceiling 9 tag C1 no legend");
        // The older kind of legend entry on another sheet contradicts the list: neither is used.
        var sheets = new HeightCollector();
        foreach (var (p, lines) in new List<TextPiece>[] { [.. Types("CEILING TYPES", "GYPSUM BOARD", "PLASTER ON LATH").Select(t => t.Text.Length == 2 ? L("GWB-" + t.Text[1], 100, t.At.Y) : t)], [L("GWB-1", 100, 100), L("ACOUSTIC PANEL CEILING", 130, 100)], [P("GWB-1 2800", 300, 300)] }.Select((l, i) => (i + 1, l)))
            sheets.Merge(HeightCollector.Read(p, lines, "", null));
        Is("GWB-1 defined differently on two sheets", All(sheets.Finish().Notes.Where(n => n.Page == 3)), "Board note 9.19 tag GWB-1 no legend");
        TextPiece[] cc = [P("CC", 500, 300), P("3000", 500, 304.5)];
        Is("CC over 3000 with CC in the list", All(Set(true, [.. cc, L("CEILING LEGEND", 100, 100), L("CC", 100, 108), L("ACOUSTIC CLOUD CEILING", 115, 108), L("FB", 100, 114), L("FABRIC PANEL", 115, 114)])), "Acoustic 9.84 tag CC");
        test("Ceilings: a list of wall types gives no ceiling type", CeilingNotes.Types(Types("WALL TYPES", "GYPSUM BOARD", "GYPSUM BOARD ON FURRING")).Count == 0 && CeilingNotes.Types(Types("CEILING TYPES", "GYPSUM BOARD", "GYPSUM BOARD ON FURRING")).Count == 2);

        // A room finish schedule with a ceiling height column.
        TextPiece[] Schedule(string column, string firstHeight) => [L("NO.", 100, 100), L("ROOM NAME", 115, 100), L("FLOOR", 145, 100), L("CEILING", 170, 100), L(column, 200, 100),
            L("104", 100, 108), L("LOBBY", 115, 108), L("CONC", 145, 108), L("PLASTER", 170, 108), L(firstHeight, 200, 108),
            L("106", 100, 114), L("CLASSROOM", 115, 114), L("VCT", 145, 114), L("ACT", 170, 114), L("2700", 200, 114),
            L("107", 100, 120), L("STORAGE", 115, 120), L("VCT", 145, 120), L("VARIES", 170, 120), L("2600", 200, 120)];
        Is("a room schedule", All(Set(false, Schedule("HEIGHT (mm)", "3200 EX."))), $"Ceiling 10.5 in LOBBY; Acoustic 8.86 in CLASSROOM; Ceiling 8.53 in STORAGE{unknown}");
        Is("a schedule cell with two heights", All(Set(false, Schedule("HEIGHT (mm)", "7000 & 2750"))), $"Acoustic 8.86 in CLASSROOM; Ceiling 8.53 in STORAGE{unknown}");
        Is("the same table with a WIDTH column", All(Set(false, [.. Schedule("HEIGHT (mm)", "3200"), L("WIDTH", 230, 100)])), "");
        Is("a schedule cell too low for a ceiling", All(Set(false, Schedule("HEIGHT (mm)", "1200"))), $"Acoustic 8.86 in CLASSROOM; Ceiling 8.53 in STORAGE{unknown}");
        Is("one line under a heading", All(Set(false, Schedule("HEIGHT (mm)", "3200")[..10])), "");
        TextPiece[] material = Schedule("HEIGHT (mm)", "3200").Select(t => t.Text == "CEILING" ? t with { Text = "MATERIAL" } : t).ToArray();
        Is("a table with MATERIAL and HEIGHT", All(Set(false, material)), "");
        Is("the same titled for ceilings", All(Set(false, [L("RCP - OFFICE", 140, 90), .. material])), $"Ceiling 10.5 in LOBBY; Acoustic 8.86 in CLASSROOM; Ceiling 8.53 in STORAGE{unknown}");
        Is("a schedule row that also reads as a note", All(Set(false, Schedule("HEIGHT (mm)", "3200").Select(t => t.Text == "PLASTER" ? L("DROPPED CEILING", 170, 108) : t).ToArray())), $"Bulkhead 10.5 in LOBBY; Acoustic 8.86 in CLASSROOM; Ceiling 8.53 in STORAGE{unknown}");
        Is("the height column of the next table", All(Set(false, L("ROOM NAME", 100, 100), L("CEILING", 120, 100), L("HEIGHT", 140, 100), L("HEIGHT", 175, 100), L("LOBBY", 100, 116), L("ACT", 120, 116), L("2700", 140, 116), L("3300", 175, 116),
            L("CLASSROOM", 100, 124), L("ACT", 120, 124), L("2600", 140, 124), L("3400", 175, 124))), "Acoustic 8.86 in LOBBY; Acoustic 8.53 in CLASSROOM");
        Is("a table with no height column", All(Set(false, Schedule("REMARKS", "3200"))), "");
        Is("a table with no ceiling column", All(Set(false, Schedule("HEIGHT", "3200").Where(t => t.Text != "CEILING").ToArray())), "");

        // What the contractor is told. The room is 20 x 15 ft; every note stands inside it.
        Trace ceiling = ReliabilityChecks.Room(), wall = ReliabilityChecks.Room(false);
        HeightNote[] In(params string[] texts) => texts.SelectMany((t, i) => Vertical.Read(1, t).Select(n => n with { At = new(300, 300 + 20 * i) })).ToArray();
        HeightProposal For(Trace t, params HeightNote[] notes) => HeightResolver.Propose(t, [ceiling, wall], notes, _ => null);
        void Told(string label, HeightProposal p, string status, decimal? feet, string sentence) => test($"Ceilings: {label}: {status}{(feet is decimal f ? $" {f.ToString("0.##", CultureInfo.InvariantCulture)} ft" : "")}, \"{sentence}\"{(p.Status == status && p.Feet == feet && p.Explanation.Contains(sentence, StringComparison.Ordinal) ? "" : $" but {p.Status} {p.Feet}: {p.Explanation}")}",
            p.Status == status && p.Feet == feet && p.Explanation.Contains(sentence, StringComparison.Ordinal));
        void Silent(string label, HeightProposal p, string words) => test($"Ceilings: {label}: \"{words}\" is not said", !p.Explanation.Contains(words, StringComparison.Ordinal));
        HeightNote mark = new(1, "Ceiling", 9, "ceiling plan tag ±9'-0\"", "") { At = new(300, 300), Finish = CeilingNotes.NotKnown };
        const string May = "The app does not know what this ceiling is made of. It may be acoustic tile, not drywall: check the drawing before you use this height.";
        Told("a height with no finish", For(ceiling, mark), HeightStatus.Low, 9, May);
        Told("a height with no finish, for a wall", For(wall, mark), HeightStatus.Low, 9, May);
        Silent("a height with no finish, for a wall", For(wall, mark), "drywall ceiling");
        Told("a drywall ceiling at the same height", For(ceiling, mark, In("CLG 9'-0\"")[0] with { At = new(320, 320) }), HeightStatus.Medium, 9, "inside the room.");
        test("Ceilings: a height with no finish says so in the list of notes", mark.ToString().Contains(" • finish not known • "));
        var bedroom = ceiling with { ScannedRoom = "BEDROOM 2" };
        HeightNote second = In("BEDROOM 2 CLG 9'-0\"")[0] with { Page = 2, Level = "LEVEL 2", At = null };
        string Two(HeightNote other) => HeightResolver.Propose(bedroom, [bedroom], [In("CLG 9'-0\"")[0], other], _ => "LEVEL 2").Status;
        test("Ceilings: a second sheet confirms a height, but not when the ceiling there is not known", Two(second) == HeightStatus.High && Two(second with { Finish = CeilingNotes.NotKnown }) == HeightStatus.Medium);
        test("Ceilings: a tag with an arrow to another place on the second sheet does not confirm a height", Two(second with { Pointed = true }) == HeightStatus.Medium);
        Told("a concrete ceiling", For(ceiling, In("CONCRETE CEILING 9'-0\"")), HeightStatus.Low, 9, "The drawing gives this ceiling as concrete, not drywall.");
        Told("a drywall ceiling", For(ceiling, In("GWB CEILING 9'-0\"")), HeightStatus.Medium, 9, "inside the room.");
        Told("a vaulted ceiling with a height", For(ceiling, In("VAULTED CEILING 12'-0\"")), HeightStatus.Missing, null, "Vaulted or sloped ceiling noted (VAULTED CEILING 12'-0\"). Enter slope and ridge.");
        Told("a bulkhead", For(ceiling, In("BULKHEAD @ 7'-0\"")), HeightStatus.Missing, null, "Bulkhead at 7 ft (BULKHEAD @ 7'-0\"). Trace it separately.");
        Told("a bulkhead's elevation", For(ceiling, In("U/S GB BULKHEAD - 109'-0\"")), HeightStatus.Missing, null, "Bulkhead noted (U/S GB BULKHEAD - 109'-0\"): an elevation from the project datum, not a height above this floor. Trace it separately.");
        Told("a bulkhead in an unsettled unit", For(ceiling, In("BULKHEAD @ 2400")), HeightStatus.Missing, null, "Bulkhead noted (BULKHEAD @ 2400): unit not printed and the drawing set does not settle it. Trace it separately.");
        Told("a ceiling's elevation", For(wall, In("U/S CONC. CEILING - 112'-11\"")), HeightStatus.Missing, null, "Not used: U/S CONC. CEILING - 112'-11\" (an elevation from the project datum, not a height above this floor).");
        Told("an acoustic ceiling with no height, traced", For(ceiling, In("ACT CLG")), HeightStatus.Missing, null, "Acoustic ceiling noted (ACT CLG). Not drywall and not a wall height. If this ceiling is traced for drywall, it stays in the estimate until you delete it.");
        Told("an acoustic ceiling beside a ceiling note, for a wall", For(wall, In("ACT CLG", "10'-0\" CLG")), HeightStatus.Missing, null, "Ceiling notes are not used for walls because an acoustic or suspended ceiling is noted here.");
        Silent("an acoustic ceiling, for a wall", For(wall, In("ACT CLG")), "stays in the estimate");
        test("Ceilings: a note with TYP among other words is typical", Vertical.Read(1, "TYP EXISTING CEILING AT 2845 (SITE CONFIRM)").Single().General);
        Told("a typical acoustic ceiling inside the room", For(wall, In("ACT CLG 9'-0\" TYP", "10'-0\" CLG")), HeightStatus.Missing, null, "Ceiling notes are not used for walls because an acoustic or suspended ceiling is noted here.");
        HeightNote[] outside = In("ACT CLG 9'-0\" TYP").Select(n => n with { At = new(900, 700) }).ToArray();
        Told("a typical acoustic ceiling elsewhere on the page", For(wall, [.. outside, .. In("10'-0\" CLG")]), HeightStatus.Low, 10, "wall assumed to stop at the drywall ceiling");
        const string Page = "Typical ceiling notes are not used for walls because this page has a typical acoustic or suspended ceiling note.";
        Told("typical notes for both", For(wall, [.. outside, .. In("10'-0\" CLG TYP")]), HeightStatus.Missing, null, Page);
        HeightNote[] both = [.. outside, .. In("10'-0\" CLG TYP", "9'-0\" CLG")];
        Told("typical notes for both and a ceiling note in the room", For(wall, both), HeightStatus.Low, 9, Page);
        Silent("a wall height taken from a ceiling note", For(wall, both), "Ceiling notes are not used for walls");
        HeightNote scan = In("CLG 9'-0\"")[0] with { At = new(320, 320), Method = OcrText.Method };
        Told("a height read by OCR and one with no finish", For(ceiling, mark, scan), HeightStatus.Low, 9, "Part of this was read by OCR from a scanned page, and the rest does not say that the ceiling is drywall: check the drawing before you use this height.");
        Told("the same with the OCR reading corrected by hand", For(ceiling, mark, scan with { Corrected = "corrected" }), HeightStatus.Medium, 9, "inside the room.");
        Told("another finish by the set's list", For(ceiling, mark with { Surface = "Other finish", Line = "C1 9'-0\"", Finish = null, Tag = "C1", Legend = "STRETCHED FABRIC" }), HeightStatus.Missing, null, "Another ceiling finish noted (C1 9'-0\"; C1 = STRETCHED FABRIC). Its height is not used for drywall.");
        Told("a code with no legend", For(ceiling, Vertical.Read(1, "ACP-1 2743").Select(n => Vertical.Meaning(n, null, new Dictionary<string, string>()) with { At = new(300, 300) }).ToArray()), HeightStatus.Missing, null, "Not used: ACP-1 2743 (tag not in legend).");
    }

    // 0.2.3.7: level lines with other names (T/O STEEL, U/S SOFFIT, PROPOSED ADDITION PLATE), the heights that follow
    // from two of them, and dimensions in other ways of lettering between two of them.
    static void OtherNames(Action<string, bool> test)
    {
        void Is(string label, string got, string expected) => test($"Other names: {label}: {(expected.Length == 0 ? "nothing" : expected)}{(got == expected ? "" : " but read " + got)}", got == expected);
        TextPiece[] Two(string upper, string high, string lower, string low, double up = 5, double rise = 40) =>
            [P(upper, 300, 300), P(high, 300, 300 + up), P(lower, 300, 300 + rise), P(low, 300, 300 + rise + up)];
        // Every name stands over two levels on one scale, which prove that its value is an elevation.
        foreach (var (name, expected) in new[]
        {
            ("T.O. STEEL", "Structure 112"), ("T/O STEEL", "Structure 112"), ("T/STEEL", "Structure 112"), ("TOP OF STEEL", "Structure 112"), ("U.S. OF DECK", "Structure 112"), ("U/S ROOF JOISTS", "Structure 112"),
            ("B.O. TRUSS", "Structure 112"), ("UNDERSIDE OF CONCRETE", "Structure 112"), ("T.O. BLOCK", "Structure 112"), ("JOIST BEARING", "Structure 112"), ("HERITAGE - U/S TRUSS", "Structure 112"), ("T/O STEEL (HIGH)", "Structure 112"),
            ("U/S SOFFIT", "Bulkhead 112"), ("U/S GWB BULKHEAD", "Bulkhead 112"), ("U/S GYPSUM BOARD", "Ceiling datum 112"), ("U/S T-BAR CEILING", "Ceiling datum 112"), ("NEW BEDROOM CEILING", "Ceiling datum 112"),
            ("PROPOSED ADDITION PLATE", "Plate 112"), ("TRUSS BEARING", "Plate 112"), ("T/O WALL", "Top 112"), ("T/O WALL (HIGH)", "Top 112"), ("INTERIOR WALL HT", "Top 112"), ("T/O SHOP SLAB", "Level 112"), ("PLAYROOM FLOOR", "Level 112"),
            // Lines the app has no use for, plates that are no wall's top, titles, limits and instructions.
            ("T.O. PARAPET", ""), ("T.O. WINDOW", ""), ("T.O. GUARD", ""), ("T.O. RIDGE", ""), ("T.O. FOUNDATION WALL", ""), ("U/S FOOTING", ""), ("TOP OF CAP", ""), ("BASE PLATE", ""), ("BEARING PLATE", ""),
            ("BEDROOM CEILING PLAN", ""), ("MAX. U/S CEILING", ""), ("SEE U/S SOFFIT", ""), ("LINE OF U/S SOFFIT", "Bulkhead 112"), ("AVERAGE GRADE LEVEL", ""), ("T.O. FINISHED GRADE", ""), ("TOP", ""), ("STEEL", "")
        }) Is($"{name} 112'-0\" over two levels", Read([.. Two(name, "112'-0\"", "MAIN FLOOR", "100'-0\"", 5, 48), P("BASEMENT", 300, 388), P("90'-0\"", 300, 393)]), (expected == "" ? "" : expected + "; ") + "Level 100; Level 90");
        Is("T.O.C. and T.O.P. are abbreviations, no T/O of something", Read(P("T.O.C. SHOWROOM EL. 112'-0\"", 300, 300)), "");
        Is("a name on three lines", Read(P("T/O MAIN LEVEL", 300, 296), P("READING ROOM", 300, 300), P("CONCRETE FLOOR", 300, 304), P("112'-0\"", 300, 308), P("U/S DECK", 300, 260), P("122'-0\"", 300, 264)), "Structure 122; Level 112");

        // The proof that a number is an elevation: the word, a number no room reaches, or a level in the column.
        Is("the word proves it", Read(P("U/S DECK", 300, 300), P("EL. 25'-0\"", 300, 305)), "Structure 25");
        Is("so does a number over 60 ft", Read(P("U/S DECK", 300, 300), P("112'-0\"", 300, 305)), "Structure 112");
        Is("a small number alone is no elevation", Read(P("U/S CONCRETE", 300, 300), P("12'-0\"", 300, 305)), "");
        Is("one level is enough beside T/O or U/S, not beside a name that rooms and notes share", Read(Two("U/S CONCRETE", "12'-0\"", "GROUND FLOOR", "0'-0\"", 5, 48)) + " | " + Read(Two("PLAYROOM FLOOR", "12'-0\"", "L1", "0'-0\"", 5, 48)), "Structure 12; Level 0 | ");
        Is("a room's name beside a large number is none either", Read(P("PLAYROOM FLOOR", 300, 300), P("112'-0\"", 300, 305)), "");
        Is("commas and spread figures", Read(P("U/S DECK", 300, 300), P("105,600", 300, 305), P("T/O STEEL", 300, 340), P("1 02 400", 300, 345)), "Structure 346.46 mm; Structure 335.96 mm");
        Is("a floor's area is no level", Read(Two("LEVEL 12", "10,612", "LEVEL 11", "9,812")), "");
        Is("a dash before a value lettered apart is none either", Read(P("U/S DECK", 300, 300), P("EL - 112'-0\"", 300, 305)), "Structure 112");
        Is("a dash is no minus sign", Read(P("U/S CEILING - 112'-11\"", 300, 300)), "Ceiling datum 112.92");
        Is("three on one scale prove each other", Read(P("U/S CONCRETE", 300, 300), P("30'-0\"", 300, 305), P("T/O STEEL", 300, 340), P("20'-0\"", 300, 345), P("U/S PRECAST", 300, 380), P("10'-0\"", 300, 385)), "Structure 30; Structure 20; Structure 10");
        Is("three that no scale fits do not", Read(P("U/S CONCRETE", 300, 300), P("30'-0\"", 300, 305), P("T/O STEEL", 300, 315), P("20'-0\"", 300, 320), P("U/S PRECAST", 300, 380), P("10'-0\"", 300, 385)), "");
        Is("a plate lettered with its height above its own floor is off the scale of the levels", Read(P("T/O ADDITION PLATE", 300, 300), P("8'-1\"", 300, 305), P("UPPER FLOOR", 300, 332), P("10'-0\"", 300, 337), P("MAIN FLOOR", 300, 372), P("0'-0\"", 300, 377)), "Level 10; Level 0");
        Is("three names that rooms and notes share do not, even on one scale", Read(P("PLAYROOM CEILING", 300, 300), P("30'-0\"", 300, 305), P("ADDITION PLATE", 300, 340), P("20'-0\"", 300, 345), P("TRUSS BEARING", 300, 380), P("10'-0\"", 300, 385)), "Ceiling 30 (not a marker)");
        Is("the word at the end of the name proves it too", Read(P("U/S CONCRETE ELEV.", 300, 300), P("25'-0\"", 300, 305)), "Structure 25");
        Is("a finished grade and a garden wall are no levels of the building", Read(P("TOP OF GARDEN WALL EL. 112'-0\"", 300, 300), P("GRADE AT SLAB EL. 111'-0\"", 300, 340)), "");
        Is("rows of a table", Read(new[] { ("U/S CONCRETE", "12'-0\""), ("GROUND FLOOR", "10'-0\"") }.SelectMany((r, i) => new[] { P(r.Item1, 300, 300 + 5 * i), P(r.Item2, 325, 300 + 5 * i) }).ToArray()), "Level 10 (not a marker)");
        Is("the top of a slab at zero is the floor", Read(Two("U/S DECK", "12'-0\"", "T/O CONCRETE", "0'-0\"", 5, 48)), "Structure 12; Level 0");
        Is("a retaining wall's top with no level in its column", Read(P("TOP WALL = 132.4'", 300, 300), P("MAIN FLOOR EL. 133.2'", 500, 340)), "Level 133.2");

        // The height above a floor that follows from two elevations.
        List<HeightNote> All(params TextPiece[] pieces) { var c = new HeightCollector(); c.Merge(HeightCollector.Read(1, [.. pieces], string.Join("\n", pieces.Select(p => p.Text)), null)); return c.Finish().Notes; }
        string Above(params TextPiece[] pieces) => string.Join("; ", All(pieces).Where(n => n.Method == Datums.Subtracted).Select(n => $"{n.Surface} {n.Feet.ToString("0.##", CultureInfo.InvariantCulture)} {n.Line}"));
        TextPiece[] Column(params (string Name, string Value, double Y)[] marks) => marks.SelectMany(m => new[] { P(m.Name, 300, m.Y), P(m.Value, 300, m.Y + 5) }).ToArray();
        Is("a deck above its floor", Above(Two("U/S DECK", "112'-0\"", "MAIN FLOOR", "100'-0\"", 5, 48)), "Structure AFF 12 U/S DECK 112'-0\" minus MAIN FLOOR 100'-0\"");
        Is("a plate above its floor", Above(Two("TOP PLATE", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36)), "Plate 9 TOP PLATE 109'-0\" minus MAIN FLOOR 100'-0\"");
        Is("the nearest floor below, not the lowest", Above(Column(("TOP PLATE", "119'-0\"", 264), ("UPPER FLOOR", "110'-0\"", 300), ("MAIN FLOOR", "100'-0\"", 340))), "Plate 9 TOP PLATE 119'-0\" minus UPPER FLOOR 110'-0\"");
        Is("of two floors of a split level the one the name says", Above(Column(("PLAYROOM PLATE", "109'-5\"", 220), ("EXISTING FLOOR 1", "102'-6\"", 275), ("PLAYROOM FLOOR", "101'-1\"", 287))), "Plate 8.33 PLAYROOM PLATE 109'-5\" minus PLAYROOM FLOOR 101'-1\"");
        Is("also where that one is the higher", Above(Column(("PLAYROOM PLATE", "111'-0\"", 220), ("PLAYROOM FLOOR", "102'-6\"", 288), ("EXISTING FLOOR 1", "101'-1\"", 300))), "Plate 8.5 PLAYROOM PLATE 111'-0\" minus PLAYROOM FLOOR 102'-6\"");
        Is("nothing when the name says neither", Above(Column(("NEW PLATE", "110'-3\"", 213), ("EXISTING FLOOR 1", "102'-6\"", 275), ("PLAYROOM FLOOR", "101'-1\"", 287))), "");
        Is("nothing across storeys: a second floor plate over the entry floor", Above(Column(("SECOND FLOOR WALLS TOP PLATE", "117'-6\"", 240), ("ENTRY FLOOR", "100'-0\"", 310))), "");
        Is("nothing over a marker out of order, where the next drawing starts", Above(Column(("TOP PLATE", "109'-0\"", 264), ("ROOF", "125'-0\"", 330), ("MAIN FLOOR", "100'-0\"", 430))), "");
        Is("nothing past a mezzanine, also when that is marked in another column", Above(P("T/O STEEL", 300, 200), P("EL. 129'-0\"", 300, 205), P("MAIN FLOOR", 300, 400), P("EL. 100'-0\"", 300, 405), P("MEZZANINE", 600, 310), P("EL. 113'-0\"", 600, 315)), "");
        Is("nothing past a storey whose value was not read", Above([.. Column(("TOP PLATE", "122'-0\"", 212), ("MAIN FLOOR", "100'-0\"", 300)), P("SECOND FLOOR", 300, 256)]), "");
        Is("the name of another column is no such storey", Above([.. Column(("TOP PLATE", "109'-0\"", 264), ("MAIN FLOOR", "100'-0\"", 300)), P("SECOND FLOOR", 600, 282)]), "Plate 9 TOP PLATE 109'-0\" minus MAIN FLOOR 100'-0\"");
        Is("nor is the first line of the floor's own name", Above(P("U/S DECK", 300, 240), P("112'-0\"", 300, 245), P("T/O MAIN LEVEL", 300, 288), P("READING ROOM", 300, 294), P("CONCRETE FLOOR", 300, 300), P("100'-0\"", 300, 305)), "Structure AFF 12 U/S DECK 112'-0\" minus T/O MAIN LEVEL READING ROOM CONCRETE FLOOR 100'-0\"");
        Is("nor is one under the floor", Above([.. Column(("TOP PLATE", "109'-0\"", 264), ("MAIN FLOOR", "100'-0\"", 300)), P("BASEMENT FLOOR", 300, 340)]), "Plate 9 TOP PLATE 109'-0\" minus MAIN FLOOR 100'-0\"");
        Is("a drawing under another one in the same column", Above(Column(("TOP PLATE", "109'-0\"", 200), ("BASEMENT", "90'-0\"", 276), ("MAIN FLOOR", "100'-0\"", 400))), "");
        Is("a lower garage slab beside the main floor leaves no doubt", Above(Column(("TOP PLATE", "109'-0\"", 264), ("MAIN FLOOR", "100'-0\"", 300), ("GARAGE SLAB", "98'-0\"", 320))), "Plate 9 TOP PLATE 109'-0\" minus MAIN FLOOR 100'-0\"");
        Is("the same two elevations on two views count once", Above([.. Two("TOP PLATE", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36), .. Two("TOP PLATE", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36).Select(p => p with { At = new(p.At.X + 300, p.At.Y) })]), "Plate 9 TOP PLATE 109'-0\" minus MAIN FLOOR 100'-0\"");
        Is("nothing while metres or feet is open", Above(Two("U/S DECK", "112.00", "MAIN FLOOR", "100.00", 5, 48)), "");
        Is("nothing over 40 ft", Above(Two("U/S DECK", "145'-0\"", "MAIN FLOOR", "100'-0\"", 5, 180)), "");
        Is("nothing for a beam", Above(Two("U/S BEAM", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36)), "");
        Is("nothing for the top of a block wall", Above(Two("T.O. BLOCK", "112'-0\"", "MAIN FLOOR", "100'-0\"", 5, 48)), "");
        // Since 0.2.3.8 it is offered, but as a worked out height it never starts ticked (PrintedWalls).
        Is("the top of a wall above its floor", Above(Two("T/O WALL", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36)), "Top AFF 9 T/O WALL 109'-0\" minus MAIN FLOOR 100'-0\"");
        Is("nothing under 6'-6\"", Above(Two("TOP PLATE", "105'-0\"", "MAIN FLOOR", "100'-0\"", 5, 20)), "");
        Is("nothing in another column", Above([.. Column(("T/O STEEL", "124'-0\"", 240), ("U/S DECK", "122'-0\"", 250)), P("UPPER FLOOR", 600, 298), P("110'-0\"", 600, 303), P("MAIN FLOOR", 600, 338), P("100'-0\"", 600, 343)]), "");
        test("Other names: a dimension that says the same is the only reading", All([.. Two("TOP PLATE", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36), P("9'-0\"", 330, 320)]).Where(n => n.Surface == "Plate" && n.Feet == 9m).ToList() is [{ Method: null }]);
        test("Other names: the lines the user sees", All(Two("U/S SOFFIT", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36)).Select(n => n.ToString()).ToList() is [var printed, var apart, _]
            && printed == "p1 Unclassified • Bulkhead elevation 109 ft • U/S SOFFIT 109'-0\"" && apart == "p1 Unclassified • Bulkhead 9 ft • worked out from two elevations • U/S SOFFIT 109'-0\" minus MAIN FLOOR 100'-0\"");

        // A limit of a quarter of a second ended the reading of whole drawings on a busy computer.
        var hasty = new[] { typeof(Vertical), typeof(MarkerNames), typeof(Datums), typeof(Dimensions), typeof(WallHeights) }
            .SelectMany(t => t.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
            .Where(f => f.GetValue(null) is System.Text.RegularExpressions.Regex r && r.MatchTimeout != System.Text.RegularExpressions.Regex.InfiniteMatchTimeout && r.MatchTimeout < TimeSpan.FromSeconds(5))
            .Select(f => f.Name).ToList();
        test($"No pattern of the height reader gives up because the computer is busy: {string.Join(", ", hasty)}", hasty.Count == 0);

        // A spot elevation is read by OCR only where its page was, not because the page has a dimension line.
        var spot = new HeightCollector();
        spot.Merge(HeightCollector.Read(1, [.. Two("LEVEL 2", "103.000", "LEVEL 1", "100.000")], "LEVEL 2\n103.000\nLEVEL 1\n100.000", null));
        spot.Merge(HeightCollector.Read(2, [P("102.450", 300, 300)], "102.450", null));
        spot.AddDimensions(2, [new HeightNote(2, "Ceiling", 9m, "9'-0\"", "") { At = new(500, 500), Method = Dimensions.Method }]);
        test("A spot elevation beside a dimension line is not said to be read by OCR", spot.Finish().Notes.Where(n => n.Page == 2 && n.Line.Contains("102.450")).ToList() is [{ Method: null }]);

        // 0.2.3.6, unguarded until now: only lines in one lettering are one name.
        string Plates(double size) => string.Join(";", Vertical.Read(1, [P("SECOND FLOOR TOP", 300, 295) with { Size = size, H = size }, P("PLATE", 300, 299), P("18' - 2 7/8\"", 300, 303), P("MAIN FLOOR", 300, 360), P("0' - 0\"", 300, 364)], "").Where(n => n.Surface == "Plate").Select(n => n.Line));
        test("A name on two lines is joined in one lettering, not under a larger title", Plates(3) == "SECOND FLOOR TOP PLATE 18' - 2 7/8\"" && Plates(4.5) != Plates(3));

        // Evidence only: inside a room an elevation proposes nothing, and a soffit's gives no bulkhead to trace.
        var room = new Trace(Guid.NewGuid(), 1, false, [new(200, 200), new(400, 200), new(400, 400), new(200, 400), new(200, 200)], 0, 1, []);
        var job = new Project { Name = "Names", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, new(new(0, 0), new(100, 0), 10)).Add(room);
        foreach (var name in new[] { "U/S SOFFIT", "T/O WALL", "U/S DECK", "NEW ADDITION PLATE" })
        {
            var p = HeightResolver.Propose(room, job.Traces, Vertical.Read(1, [P(name, 300, 300), P("EL. 12'-0\"", 300, 305), P("MAIN FLOOR", 300, 348), P("EL. 0'-0\"", 300, 353)], "").ToList(), _ => null);
            test($"Other names: {name} EL. 12'-0\" in a room sets no height and is said to be an elevation", p.Status == HeightStatus.Missing && p.Explanation.Contains(name == "U/S SOFFIT"
                ? $"Bulkhead noted ({name} EL. 12'-0\"): an elevation from the project datum, not a height above this floor. Trace it separately." : $"Not used: {name} EL. 12'-0\" (an elevation from the project datum"));
        }

        // A ceiling worked out from two elevations is no printed note: Low confidence, and named for what it is.
        var flat = new Trace(Guid.NewGuid(), 1, true, [new(200, 200), new(400, 200), new(400, 400), new(200, 400)], 0, 1, []);
        test("Other names: a ceiling from two elevations is Low confidence and no direct note", HeightResolver.Propose(flat, [flat], All(Two("U/S CEILING", "109'-0\"", "MAIN FLOOR", "100'-0\"", 5, 36)), _ => null) is { Status: HeightStatus.Low, Method: "Two elevations", Feet: 9 });

        // From a floor past the next one to a plate: the dimension is right, but it is no height of one room.
        TextPiece[] house = Column(("TOP PLATE", "119'-0\"", 224), ("UPPER FLOOR", "110'-0\"", 260), ("MAIN FLOOR", "100'-0\"", 300));
        string Measured(string dimension, double y) => string.Join("; ", Blueprint.PageHeights(1, [.. house, P(dimension, 330, y)], "").Where(n => !n.Datum).Select(n => $"{n.Surface} {n.Feet:0.##}"));
        Is("19'-0\" from the main floor past the upper floor to its plate", Measured("19'-0\"", 262), "");
        Is("9'-0\" from the upper floor to its plate", Measured("9'-0\"", 242), "Plate 9");

        // Dimensions between two markers in other ways of lettering.
        string Between(string high, string low, string dimension, params TextPiece[] more) => string.Join("; ", Blueprint.PageHeights(1, [P("TOP PLATE", 300, 268), P(high, 300, 272), P("LEVEL 2", 300, 300), P(low, 300, 304), P(dimension, 330, 285), .. more], "")
            .Where(n => !n.Datum).Select(n => $"{n.Surface} {n.Feet.ToString("0.###", CultureInfo.InvariantCulture)}{(n.Unit == Vertical.MetresOrFeet ? " open" : "")}"));
        Is("2.464 between 19.32 and 16.86", Between("19.32", "16.86", "2.464"), "Plate 8.084 open");
        Is("2.50 between them is another length", Between("19.32", "16.86", "2.50"), "");
        Is("2.464 without decimal markers", Between("108'-1\"", "100'-0\"", "2.464"), "");
        Is("2.4 m between them is another length than 2460", Between("102460", "100000", "2.4 m"), "");
        test("Other names: a dimension lettered with its unit is not called inferred", Blueprint.PageHeights(1, [P("TOP PLATE", 300, 268), P("102460", 300, 272), P("LEVEL 2", 300, 300), P("100000", 300, 304), P("2.46 m", 330, 285)], "").Where(n => !n.Datum).ToList() is [{ Unit: null }]);
        test("A page that names a floor and an underside is read for dimension lines, one with an underside alone is not", Blueprint.DimensionPage("MAIN FLOOR\nU/S DECK") && !Blueprint.DimensionPage("U/S DECK\nNOTES"));
        Is("2.46 m between millimetres", Between("102460", "100000", "2.46 m"), "Plate 8.071");
        Is("8'-0\" between 108.00 and 100.00, which are feet then", Between("108.00", "100.00", "8'-0\""), "Plate 8");
        Is("8'-0\" between 19.44 and 17.00, which are metres then", Between("19.44", "17.00", "8'-0\""), "Plate 8");
        Is("8'-0\" between 19.60 and 17.00, which it fits in neither unit", Between("19.60", "17.00", "8'-0\""), "");
        Is("a value that a label ending in @ announces", Between("102460", "100000", "2460", P("EX. B'HD @", 330, 281)), "Bulkhead 8.071");
    }

    // 0.2.3.7: notes that give a low wall its height. The list is what the drawings letter, then what looks like it.
    static void LowWalls(Action<string, bool> test)
    {
        string Page(params TextPiece[] pieces) => string.Join("; ", Blueprint.PageHeights(1, [.. pieces], string.Join("\n", pieces.Select(p => p.Text))).Select(n => $"{n.Surface} {n.Feet.ToString("0.##", CultureInfo.InvariantCulture)}"));
        void Is(string label, string got, string expected) => test($"Low walls: {label}: {(expected.Length == 0 ? "nothing" : expected)}{(got == expected ? "" : " but read " + got)}", got == expected);
        foreach (var (text, expected) in new[]
        {
            ("42\" HIGH PONY WALL", "Pony wall 3.5"), ("42\"H WALL", "Pony wall 3.5"), ("42\" high half wall", "Pony wall 3.5"), ("48\"H. LOW WALL", "Pony wall 4"), ("42\" HIGH STUB WALL", "Pony wall 3.5"),
            ("24. 36\" TALL GUARD RAIL WALL w/ WOOD CAP", "Pony wall 3"), ("3'-6\" (H) WALL", "Pony wall 3.5"), ("1500mm HIGH WALL", "Pony wall 4.92"), ("1200 HIGH WALL", "Pony wall 3.94"), ("NEW 42 1/2\" HIGH PARTITION", "Pony wall 3.54"),
            ("INTERIOR PARTIAL WALL - @ 1160MM AFF", "Pony wall 3.81"), ("NEW PARTIAL HEIGHT WALL @ 1160mm AFF", "Pony wall 3.81"), ("PARTIAL WALL - 1220 FROM FINISHED FLOOR", "Pony wall 4"), ("HALF WALL 1200mm A.F.F.", "Pony wall 3.94"),
            // Read before 0.2.3.7, and once only.
            ("HALF WALL @ 6' - 0\" F.F", "Pony wall 6"), ("5'-8\" PONY WALL", "Pony wall 5.67"),
            // Limits, walls outside, what is on or in a wall, and words that only stand beside a height.
            ("ALL WALLS OVER 3'-0\" HIGH ARE TO BE ENGINEERED", ""), ("OVER 4' HIGH RETAINING WALL", ""), ("4' HIGH RETAINING WALL", ""), ("2' TALL BOULDER WALL", ""), ("6' TALL PT PRIVACY WALL", ""), ("1.8M HIGH MASONRY WALLS", ""),
            ("4' HIGH CONC. WALL", ""), ("42\" HIGH GUARDRAIL", ""), ("4' HIGH WALL PROTECTION", ""), ("4'-0\" HIGH PROTECTIVE WALL PANEL", ""), ("48\" HIGH WALL TILE", ""), ("110MM HIGH STAINLESS STEEL WALL BASE", ""), ("1060MM HIGH FURNITURE PARTITIONS", ""),
            ("30\" WALL OVEN", ""), ("FASTENED TO WALL @ 1400 HIGH", ""), ("WALL @ 1400 HIGH", ""), ("LOCAL WALL DIMMER SWITCH (48\" AFF)", ""), ("WALL LUMINAIRE @ 4000 A.F.F.", ""), ("ABUTS EAST WALL X 1500 mm AFF", ""), ("WALL AT 48\" AFF. LABEL", ""),
            ("WALL AT 8'-0\" ABOVE FINISHED FLOOR", ""), ("CONCRETE BLOCK WALL W/ 100 HIGH STARTER", ""), ("50 X 1830 WALL MOUNTED LED", ""), ("4'X4' WALL BOARD", ""), ("B/O WALL 4200mm A.F.F. TO PARAPET", ""), ("MAX. WALL HEIGHT = 1.7M", ""),
            ("REMOVE 42\" HIGH PONY WALL", ""), ("42\" HIGH PONY WALL TO BE REMOVED", ""), ("42\" HIGH PONY WALL - REMOVE", ""), ("12\" HIGH PONY WALL", ""), ("9'-0\" HIGH WALL", ""), ("7' PARTITION WALL", ""), ("2 X 6 STUD WALL", ""), ("PARTIAL WALL 1160", "")
        }) Is(text, Page(P(text, 300, 300)), expected);
        Is("42\" HIGH over PONY WALL", Page(P("42\" HIGH", 300, 300), P("PONY WALL", 300, 304.5)), "Pony wall 3.5");
        Is("HALF, WALL, 1200mm and A.F.F. on four lines", Page(P("HALF", 300, 300), P("WALL", 300, 303.6), P("1200mm", 300, 307.2), P("A.F.F.", 300, 310.8)), "Pony wall 3.94");
        foreach (var (over, under) in new[] { ("HALF WALL", "5'-0\" AFF"), ("5'-0\" HIGH", "HALF WALL"), ("PONY WALL", "@ 5'-0\" AFF"), ("5'-0\"", "HIGH PONY WALL") })
            Is($"{over} over {under}, once although both readers know it", Page(P(over, 300, 300), P(under, 300, 304.5)), "Pony wall 5");
        Is("a small title over a large note", Page(P("42\" HIGH", 300, 300), new TextPiece("PONY WALL", new(300, 304.5), 5) { W = 25, H = 5 }), "");
        test("Low walls: a height without a unit is said to be taken as millimetres", Blueprint.PageHeights(1, [P("1200 HIGH WALL", 300, 300)], "1200 HIGH WALL").ToList() is [{ Unit: Vertical.MillimetresInferred }]);
        Is("the two too far apart", Page(P("42\" HIGH", 300, 300), P("PONY WALL", 300, 312)), "");
        Is("the two side by side in different notes", Page(P("42\" HIGH", 300, 300), P("PONY WALL", 340, 304.5)), "");
        Is("4' HIGH WALL over PROTECTION", Page(P("4' HIGH WALL", 300, 300), P("PROTECTION", 300, 304.5)), "");
        Is("WALLS OVER over 3'-0\" HIGH WALLS", Page(P("FOR WALLS OVER", 300, 300), P("3'-0\" HIGH WALLS", 300, 304.5)), "");
        Is("the same words on a landscape plan", Page(P("42\" HIGH WALL", 300, 300), new TextPiece("LANDSCAPE PLAN", new(500, 650), 6) { W = 60, H = 6 }), "");

        // Whatever its height, it is a warning in its room and never the height of that room's walls.
        var room = new Trace(Guid.NewGuid(), 1, false, [new(200, 200), new(400, 200), new(400, 400), new(200, 400), new(200, 200)], 0, 1, []);
        var job = new Project { Name = "Low", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, new(new(0, 0), new(100, 0), 10)).Add(room);
        HeightProposal Inside(string text)
        {
            var c = new HeightCollector(); c.Merge(HeightCollector.Read(1, [P(text, 300, 300)], text, null));
            return HeightResolver.Propose(room, job.Traces, c.Finish().Notes, _ => null);
        }
        foreach (var text in new[] { "42\" HIGH PONY WALL", "PONY WALL @ 2'-7\"", "KNEE WALL 2'-6\"", "HALF WALL 1200mm AFF" })
            test($"Low walls: {text} in a room is a warning and no wall height", Inside(text) is { Status: HeightStatus.Missing, Feet: null } p && p.Explanation.Contains($"Short wall noted ({text}). Trace it separately at that height."));
        test("Low walls: under a foot it is a curb, and a ceiling under 3 ft stays impossible", !Inside("PONY WALL @ 0'-6\"").Explanation.Contains("Short wall") && !Inside("CEILING HEIGHT 2'-7\"").Explanation.Contains("2'-7"));
    }

    // 0.2.3.8: what may be the height of a whole drywall ceiling, and what is only said to the contractor.
    static void MainCeiling(Action<string, bool> test)
    {
        TextPiece title = new("REFLECTED CEILING PLAN", new(500, 650), 6) { W = 90, H = 6 };
        TextPiece[] filler = [P("CORRIDOR", 100, 600), P("OFFICE", 100, 560)];
        TextPiece Up(string text, double x, double y) => new(text, new(x, y), 3) { W = 3, H = text.Length * 1.6 };
        List<HeightNote> Set(bool plan, TextPiece[] pieces, params TextPiece[][] others)
        {
            var set = new HeightCollector();
            int page = 0;
            foreach (var one in others.Prepend(pieces)) set.Merge(HeightCollector.Read(++page, [.. one, .. filler, .. plan ? new[] { title } : []], "1:100 " + string.Concat(Enumerable.Range(0, 30).Select(i => $"{2400 + i} MM ")), null));
            return set.Finish().Notes;
        }
        string All(IEnumerable<HeightNote> notes) => string.Join("; ", notes.Where(n => n.Page == 1).OrderBy(n => n.At?.Y).Select(n => $"{n.Surface}{(n.Feet == 0 ? "" : " " + n.Feet.ToString("0.##", CultureInfo.InvariantCulture))}{(n.Room == null ? "" : " in " + n.Room)}{(n.Point == null ? "" : ", " + n.Point)}{(n.Finish == null ? "" : ", " + n.Finish)}"));
        void Is(string label, string got, string expected) => test($"Main ceiling: {label}: {(expected.Length == 0 ? "nothing" : expected)}{(got == expected ? "" : " but read " + got)}", got == expected);
        Trace ceiling = ReliabilityChecks.Room(), wall = ReliabilityChecks.Room(false);
        // One row of Auto heights: ticked or not, the height, and a sentence that has to be there.
        void Row(string label, Trace t, List<HeightNote> notes, bool ticked, decimal? feet, string sentence)
        {
            var p = HeightResolver.Propose(t, [ceiling, wall], notes, _ => null);
            bool right = PickedNotes.StartsTicked(p, t with { HeightSource = "scan" , HeightStatus = HeightStatus.Low }) == ticked && (p.Feet is decimal f ? decimal.Round(f, 2) : null) == feet && p.Explanation.Contains(sentence, StringComparison.Ordinal);
            test($"Main ceiling: {label}: {(feet is decimal x ? x.ToString("0.##", CultureInfo.InvariantCulture) + " ft" : "no height")}{(ticked ? ", ticked" : ", not ticked")}, \"{sentence}\"{(right ? "" : $" but {p.Status} {p.Feet:0.##} {p.Explanation}")}", right);
        }

        // 1. GWB with a height is the ceiling on a ceiling plan. Elsewhere it can be the board on a wall: named, never offered.
        foreach (var (text, expected) in new[]
        {
            ("2750 mm GWB", "Ceiling 9.02"), ("GWB 9'-0\"", "Ceiling 9"), ("2450 GWB", "Ceiling 8.04"), ("GWB 2450", "Ceiling 8.04"), ("GYP. BD. 8'-6\"", "Ceiling 8.5"), ("GYP BD @ 8'-6\"", "Ceiling 8.5"), ("KITCHEN 2440 GWB", "Ceiling 8.01 in KITCHEN"),
            // A thickness, a height no ceiling has, and words about something else.
            ("GYP BD 13MM", "Board note 0.04"), ("GWB 4'-0\"", "Board note 4"), ("GWB 24'-0\"", "Board note 24"), ("WALL 9'-0\" GWB", "Board note 9 in WALL"), ("MIN 9'-0\" GWB", ""), ("DOOR 7'-0\" GWB", "Board note 7 in DOOR"), ("GWB 9'-0\" EXISTING", "Ceiling 9")
        }) Is($"{text} on a ceiling plan", All(Set(true, [P(text, 300, 300)])), expected);
        foreach (var text in new[] { "2750 mm GWB", "GWB 9'-0\"", "2450 GWB" })
            Is($"{text} on another sheet", All(Set(false, [P(text, 300, 300)])).Split(' ')[0], "Board");
        TextPiece[] board = [P("GWB 2750", 300, 300)];
        Row("GWB 2750 on a ceiling plan", ceiling, Set(true, board), true, 9.02m, "inside the room.");
        const string OnWall = "Not used: GWB 2750. The note does not say whether this is the height of a ceiling or about the board on a wall. If it is the height you need, enter it by hand.";
        Row("GWB 2750 on another sheet", ceiling, Set(false, board), false, null, OnWall);
        Row("GWB 2750 on another sheet, for a wall", wall, Set(false, board), false, null, OnWall);
        test("Main ceiling: the thickness of a board is not listed as a height that was not used", !HeightResolver.Propose(ceiling, [ceiling], Set(false, [P("GYP BD 13MM", 300, 300)]), _ => null).Explanation.Contains("13MM"));
        Seg Line(double ax, double ay, double bx, double by, bool filled = false) => new(new(ax, ay), new(bx, by)) { Filled = filled };
        Seg[] arrow = [Line(307, 300, 350, 300), Line(350, 300, 346, 299, true), Line(350, 300, 346, 301, true), Line(346, 299, 346, 301, true)];
        var plain = Vertical.Read(1, [P("GWB 2750", 300, 300)], "").Select(CeilingNotes.CeilingBoard).Single();
        test("Main ceiling: GWB 2750 with an arrow to another place is marked like GWB over 2750", CeilingTags.Board(plain) && CeilingTags.Arrow(plain, board, arrow).Pointed && !CeilingTags.Arrow(plain, board, arrow[..1]).Pointed);
        test("Main ceiling: a note with the word ceiling is no tag with an arrow", !CeilingTags.Board(plain with { Line = "GWB CEILING 2750" }));

        // 2. The high or low point of a slope: said as what it is, in one line or on the next one.
        foreach (var (text, expected) in new[]
        {
            ("CEILING HEIGHT = 9'-7\" UNDER RIDGE BEAM", "Ceiling 9.58, the height under the ridge beam"), ("12'-0\" CLG @ RIDGE", "Ceiling 12, the height at the ridge"), ("CLG HT @ PEAK 14'-0\"", "Ceiling 14, the height at the peak"),
            ("CEILING HEIGHT (LOW END) 13'-4\"", "Ceiling 13.33, the height at the low side"), ("CH: 12'-1\" (HIGH SIDE)", "Ceiling 12.08, the height at the high side"), ("HIGH POINT OF CEILING 12'-0\"", "Ceiling 12, the height at the highest point"),
            ("CLG 12'-0\" AT H.P.", "Ceiling 12, the height at the highest point"), ("CLG 8'-0\" AT L.P.", "Ceiling 8, the height at the lowest point"), ("9'-0\" CLG AT KNEE WALL", "Ceiling 9, the height at the knee wall"), ("CLG. 7'-6\" @ EAVE", "Ceiling 7.5, the height at the eave"),
            ("LOWEST CEILING HEIGHT 7'-6\"", "Ceiling 7.5, the lowest height"), ("VAULTED CEILING 12'-0\" AT PEAK", "Vault 12, the height at the peak"),
            ("9'-0\" CLG", "Ceiling 9"), ("LOWER FLOOR CEILING 9'-0\"", "Ceiling 9"), ("HIGH CEILING 9'-0\"", "Ceiling 9"), ("KNEE WALL 5'-2\"", "Pony wall 5.17"), ("T.O. RIDGE 25'-0\"", "")
        }) Is(text, All(Set(false, [P(text, 300, 300)])), expected);
        foreach (var under in new[] { "UNDER RIDGE BEAM", "@ PEAK", "(HIGH POINT)", "AT EAVE", "AT HIGH POINT OF CEILING" })
            test($"Main ceiling: {under} under CEILING HEIGHT = 9'-7\" belongs to it", Set(false, [P("CEILING HEIGHT = 9'-7\"", 300, 300), P(under, 300, 304.5)]) is [{ Surface: "Ceiling", Point: not null } n] && n.Line.EndsWith(under, StringComparison.Ordinal));
        Is("HIGH POINT over 12'-0\" CLG", All(Set(false, [P("HIGH POINT", 300, 300), P("12'-0\" CLG", 300, 304.5)])), "Ceiling 12, the height at the highest point");
        Is("CLG HT, 12'-0\" and AT PEAK on three lines", All(Set(false, [P("CLG HT", 300, 300), P("12'-0\"", 300, 304.5), P("AT PEAK", 300, 309)])), "Ceiling 12, the height at the peak");
        foreach (var beside in new[] { "RIDGE", "KNEE WALL", "BEDROOM", "SEE RIDGE DETAIL" })
            Is($"{beside} alone under 9'-0\" CLG is something else", All(Set(false, [P("9'-0\" CLG", 300, 300), P(beside, 300, 304.5)])), "Ceiling 9");
        Is("UNDER RIDGE BEAM farther away", All(Set(false, [P("9'-0\" CLG", 300, 300), P("UNDER RIDGE BEAM", 300, 312)])), "Ceiling 9");
        // The slope itself.
        foreach (var text in new[] { "CEILING VAULTED, ABOVE", "CEILING IS SLOPED", "CLG. SLOPES", "VAULTED", "(VAULTED)", "CATHEDRAL" }) Is(text, All(Set(false, [P(text, 300, 300)])), "Vault");
        foreach (var text in new[] { "SLOPED", "SLOPED ROOF", "CEILING SLOPED JOISTS", "UTILITY VAULT", "VAULT", "VAULTED AREA" }) Is(text, All(Set(false, [P(text, 300, 300)])), "");
        Is("SLOPED over CEILING", All(Set(false, [P("SLOPED", 300, 300), P("CEILING", 300, 303)])), "Vault");
        Is("SLOPED beside CEILING, both up the page", All(Set(false, [Up("SLOPED", 300, 300), Up("CEILING", 304, 300)])), "Vault");
        Is("SLOPED far from CEILING", All(Set(false, [P("SLOPED", 300, 300), P("CEILING", 300, 315)])), "");
        var ridge = Set(false, [P("CEILING HEIGHT = 9'-7\"", 300, 300), P("UNDER RIDGE BEAM", 300, 304.5)]);
        const string Ridge = "Not used: CEILING HEIGHT = 9'-7\" UNDER RIDGE BEAM. This is the height under the ridge beam, not the height of a flat ceiling or of a wall. The ceiling is sloped. ";
        Row("the height under a ridge beam", ceiling, ridge, false, null, Ridge + "Enter slope and ridge.");
        Row("the low part of a ceiling with a step", ceiling, Set(false, [P("CEILING HEIGHT (LOW PART) 8'-0\"", 300, 300)]), false, null, "This is the height at the low side, not the height of a flat ceiling or of a wall. The ceiling is sloped or has more than one height. Check the sections.");
        Row("the high side of a ceiling, for a wall", wall, Set(false, [P("CH: 12'-1\" (HIGH SIDE)", 300, 300)]), false, null, "The ceiling is sloped or has more than one height. Check the wall height on the sections.");
        Row("the height under a ridge beam, for a wall", wall, ridge, false, null, Ridge + "Check the wall height on the sections.");
        test("Main ceiling: the height under a ridge beam cannot be picked for a ceiling", PickedNotes.Read(true, ridge) is { Feet: null } picked && picked.Message == "Not used: CEILING HEIGHT = 9'-7\" UNDER RIDGE BEAM (the height under the ridge beam, not the height of a flat ceiling). Enter the height by hand.");
        test("Main ceiling: the list beside Floor heights says what the height is", FloorHeights.Found(ridge) is [var found] && found.EndsWith(" • the height under the ridge beam", StringComparison.Ordinal));
        TextPiece nine = P("9'-0\" CLG", 300, 300);
        Row("9'-0\" CLG alone", ceiling, Set(false, [nine]), true, 9, "inside the room.");
        Row("9'-0\" CLG beside a peak", ceiling, Set(false, [nine, P("12'-0\" CLG @ PEAK", 400, 400)]), false, 9, "This is the height at the peak");
        Row("9'-0\" CLG beside VAULTED", ceiling, Set(false, [nine, P("VAULTED", 400, 400)]), false, 9, "Vaulted or sloped ceiling noted (VAULTED). Enter slope and ridge.");
        const string Both = "The drawing gives this ceiling both a height and a slope, so this row starts unticked: check which part of the ceiling the height is for.";
        Row("9'-0\" CLG beside 6:12 VAULTED CLG", ceiling, Set(false, [nine, P("6:12 VAULTED CLG", 400, 400)]), false, 9, Both);
        Row("9'-0\" CLG beside 6:12 VAULTED CLG and VAULTED", ceiling, Set(false, [nine, P("6:12 VAULTED CLG", 400, 400), P("VAULTED", 400, 450)]), false, 9, Both);

        // 3. A height so low that it may be a lowered strip.
        const string Strip = "This is low for the ceiling of a whole room and may be only a bulkhead or a lowered strip: check the drawing.";
        Row("CLG 6'-11\"", ceiling, Set(false, [P("CLG 6'-11\"", 300, 300)]), false, 6.92m, Strip);
        Row("GWB 2100 on a ceiling plan", ceiling, Set(true, [P("GWB 2100", 300, 300)]), false, 6.89m, Strip);
        Row("GWB 2100 on two sheets", ceiling, [.. Set(true, [P("GWB 2100", 300, 300)]), .. Set(true, [P("GWB 2100", 320, 330)])], false, 6.89m, Strip);
        Row("CLG 7'-0\"", ceiling, Set(false, [P("CLG 7'-0\"", 300, 300)]), false, 7, Strip);
        foreach (var seven in new[] { "2134", "2140", "2150" }) Row($"CLG {seven}, which is 7'-0\" too", ceiling, Set(false, [P("CLG " + seven, 300, 300)]), false, seven switch { "2134" => 7, "2140" => 7.02m, _ => 7.05m }, Strip);
        Row("CLG 7'-1\"", ceiling, Set(false, [P("CLG 7'-1\"", 300, 300)]), true, 7.08m, "inside the room.");
        test("Main ceiling: a low height picked in the Heights window is Low and says why", PickedNotes.Read(true, Set(false, [P("CLG 6'-11\"", 300, 300)])).Message == "Low confidence • this is low for the ceiling of a whole room and may be only a bulkhead or a lowered strip: check the drawing");
        Row("GWB 2100 and GWB 2450 in one room", ceiling, Set(true, [P("GWB 2100", 300, 300), P("GWB 2450", 400, 400)]), false, null, "Check which height is the main ceiling and enter it. A lower height may be only a bulkhead or a lowered strip, for example over cabinets.");

        // The drywall is only a part of the traced area when acoustic tile is noted there at another height.
        const string Shared = "An acoustic or suspended ceiling is noted for the same area too, so the drywall may be only a part of it: check where it is.";
        Row("GWB 3000 and ACT 3050 in one room", ceiling, Set(true, [P("GWB 3000", 300, 300), P("ACT 3050", 400, 400)]), false, 9.84m, Shared);
        Row("GWB 3000 and ACT without a height in one room", ceiling, Set(true, [P("GWB 3000", 300, 300), P("ACT CLG", 400, 400)]), false, 9.84m, Shared);
        Row("GWB 3000 and ACT 3000 in one room", ceiling, Set(true, [P("GWB 3000", 300, 300), P("ACT 3000", 400, 400)]), true, 9.84m, "Acoustic ceiling noted (ACT 3000).");
        Row("GWB 3000 in the room and ACT 3050 outside it", ceiling, Set(true, [P("GWB 3000", 300, 300), P("ACT 3050", 800, 300)]), true, 9.84m, "inside the room.");
        // An acoustic ceiling of another storey says nothing about this room.
        HeightNote drywall = new(1, "Ceiling", 9, "GWB 9'-0\"", "") { At = new(300, 300) }, tile = new(1, "Acoustic", 8, "LEVEL 2 ACT CEILING 8'-0\"", "") { At = new(400, 400), Level = "LEVEL 2" };
        foreach (var (storey, low) in new[] { ("LEVEL 1", false), ("LEVEL 2", true) })
            test($"Ceiling: GWB 9'-0\" and an acoustic ceiling of LEVEL 2 on a sheet of {storey}", HeightResolver.Propose(ceiling, [ceiling], [drywall, tile], _ => storey) is var row
                && row.Status == (low ? HeightStatus.Low : HeightStatus.Medium) && row.Explanation.Contains(Shared, StringComparison.Ordinal) == low);

        // 4. A height that says nothing about drywall, in drawings that also have acoustic ceilings.
        const string Tile = "The drawings also have acoustic ceilings, and this note does not say that this one is drywall: check the drawing before you use this height.";
        TextPiece[] none = [P("OFFICE", 300, 300)], one = [P("ACT CLG", 300, 300)], three = [P("ACT-1", 300, 300), P("ACT-1", 400, 300), P("T-BAR CEILING", 500, 300)];
        Row("9'-0\" CLG with tile named on another sheet in three places", ceiling, Set(false, [nine], none, three), false, 9, Tile);
        Row("9'-0\" CLG with tile named on three other sheets", ceiling, Set(false, [nine], one, one, one), false, 9, Tile);
        Row("9'-0\" CLG with tile named once on another sheet", ceiling, Set(false, [nine], none, one), true, 9, "inside the room.");
        Row("9'-0\" CLG with tile named on the same sheet, outside the room", ceiling, Set(false, [nine, P("ACT", 800, 300)]), false, 9, Tile);
        Row("GWB CLG 9'-0\" with tile named everywhere", ceiling, Set(false, [P("GWB CLG 9'-0\"", 300, 300)], one, three), true, 9, "inside the room.");
        Row("9'-0\" CLG with suspended ceilings of no known kind", ceiling, Set(false, [nine], [P("SUSP. CLG", 300, 300), P("SUSP. CLG", 400, 300), P("SUSP. CLG", 500, 300)]), true, 9, "inside the room.");
        Row("9'-0\" CLG with metal panels on an elevation", ceiling, Set(false, [nine], [P("ACP-1", 300, 300), P("ACP-1", 400, 300), P("ACP-2", 500, 300)]), true, 9, "inside the room.");
        TextPiece Left(string text, double x, double y) => P(text, x, y) is var t ? t with { At = new(x + t.W / 2, y) } : t;
        TextPiece[] list = [Left("ACT", 300, 300), Left("ACOUSTIC CEILING TILE", 330, 300), Left("AFF", 300, 305), Left("ABOVE FINISHED FLOOR", 330, 305), Left("BLDG", 300, 310), Left("BUILDING", 330, 310)];
        Row("9'-0\" CLG with tile only in the abbreviations of three sheets", ceiling, Set(false, [nine], list, list, list), true, 9, "inside the room.");
        HeightNote said = new(1, "Ceiling", 9, "9'-0\" CLG", "");
        test("Main ceiling: tile elsewhere does not touch a tag whose legend says drywall, nor an elevation", CeilingNotes.Unsaid([said, said with { Tag = "C1", Legend = "GYPSUM BOARD" }, said with { Datum = true }], new Dictionary<int, int> { [1] = 5 }).Select(n => n.Finish != null).SequenceEqual([true, false, false]));
        test("Main ceiling: the height under a ridge beam is listed as said, not as used", Readings.Classify(ridge, _ => false) is [{ Class: Readings.Contextual, Why: "the height at the high or low point of a ceiling that is not flat" }]);
        test("Main ceiling: drywall confirms a height that says nothing, tile elsewhere or not", HeightResolver.Propose(ceiling, [ceiling], Set(false, [nine, P("GWB CLG 9'-0\"", 400, 400)], three), _ => null).Status == HeightStatus.Medium);
        test("Main ceiling: picked in the Heights window it is Low as well", PickedNotes.Read(true, Set(false, [nine], three).Where(n => n.HasValue && n.Page == 1).ToList()).Message == "Low confidence • the drawing does not say that this ceiling is drywall");
        test("Main ceiling: the list beside Floor heights says it too", FloorHeights.Found(Set(false, [nine], three)).Any(l => l.EndsWith(" • the note does not say drywall, and the drawings also have acoustic ceilings", StringComparison.Ordinal)));
    }

    // 0.2.3.8: wall heights and elevations as drafters letter them, and what looks like one.
    static void PrintedWalls(Action<string, bool> test)
    {
        const string Feet = "1/4\"=1'-0\" 8'-0\" ", Metres = "1:50 2400 MM ";
        // One sheet of pieces, or several, in a set that is dimensioned in feet, in metres, or says nothing about it.
        List<HeightNote> Set(string signs, params TextPiece[][] sheets)
        {
            var set = new HeightCollector(); int page = 0;
            foreach (var one in sheets) set.Merge(HeightCollector.Read(++page, [.. one], string.Concat(Enumerable.Repeat(signs, 30)), null));
            return set.Finish().Notes;
        }
        TextPiece[] Column(params (string Text, double Y)[] marks) => marks.Select(m => P(m.Text, 300, m.Y)).ToArray();
        string F(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        string All(IEnumerable<HeightNote> notes) => string.Join("; ", notes.OrderBy(n => n.Page).ThenBy(n => n.At?.Y).ThenBy(n => n.Datum ? 0 : 1).Select(n => $"{n.Surface} {F(n.Feet)}{(n.Datum ? " elevation" : "")}{(n.Unit == Vertical.MetresOrFeet ? " open" : "")}{(n.Line.Contains(" minus ", StringComparison.Ordinal) ? " worked out" : "")}"));
        void Is(string label, string got, string expected) => test($"Printed walls: {label}: {(expected.Length == 0 ? "nothing" : expected)}{(got == expected ? "" : " but read " + got)}", got == expected);
        Trace ceiling = ReliabilityChecks.Room(), wall = ReliabilityChecks.Room(false);
        void Row(string label, Trace t, List<HeightNote> notes, string? storey, bool ticked, decimal? feet, string sentence)
        {
            var p = HeightResolver.Propose(t, [ceiling, wall], notes, _ => storey);
            bool right = PickedNotes.StartsTicked(p, t with { HeightSource = "scan", HeightStatus = HeightStatus.Low }) == ticked && (p.Feet is decimal f ? decimal.Round(f, 2) : null) == feet && p.Explanation.Contains(sentence, StringComparison.Ordinal);
            test($"Printed walls: {label}: {(feet is decimal x ? F(x) + " ft" : "no height")}{(ticked ? ", ticked" : ", not ticked")}, \"{sentence}\"{(right ? "" : $" but {p.Status} {p.Feet:0.##} {p.Explanation}")}", right);
        }

        // 1. One length in feet and in metres is one value; two that do not agree are none.
        foreach (var (text, feet) in new (string, decimal?)[]
        {
            ("8'-1\" [2.46M]", 8.08m), ("11'-0\" [3.4M]", 11), ("3.07m [10'-0 3/4\"]", 10.06m), ("12.00 ft / 3.66 m", 12), ("12' - 1\" 3.68 m", 12.08m), ("3.30 m 10'-9 3/4\"", 10.81m), ("9'-0\" [2743]", 9), ("9'-0\" (2.74m)", 9),
            ("8'-1\" [2.64M]", null), ("12.00 ft / 3.86 m", null), ("12' - 1\" 3.86 m", null), ("8'-0\" 24.0 m", null), ("8'-0\" 2438", null), ("8'-1\" [2.46M] WINDOW", null)
        }) test($"Printed walls: {text} as a dimension: {(feet is decimal f ? F(f) + " ft" : "nothing")}", (Dimensions.Length(text) is decimal v ? decimal.Round(v, 2) : (decimal?)null) == feet);
        string Dimensioned(string high, string low, string dimension) => All(Set(Feet, [P(high, 300, 268), P(low, 300, 300), P(dimension, 330, 285)]).Where(n => !n.Datum));
        Is("8'-1\" [2.46M] between U.F.E. 16.69 and T/O WALL 19.15", Dimensioned("19.15 T/O WALL", "16.69 U.F.E.", "8'-1\" [2.46M]"), "Top AFF 8.08");
        Is("8'-1\" [2.46M] between metres to three decimals", Dimensioned("T/O WALL 102.464", "MAIN FLOOR 100.000", "8'-1\" [2.46M]"), "Top AFF 8.08");
        Is("8'-1\" [2.64M] there, which contradicts itself, leaves the difference of the two", Dimensioned("T/O WALL 102.464", "MAIN FLOOR 100.000", "8'-1\" [2.64M]"), "Top AFF 8.08 worked out");
        Is("9'-1\" [2.77M] there, which measures something else", Dimensioned("T/O WALL 102.464", "MAIN FLOOR 100.000", "9'-1\" [2.77M]"), "Top AFF 8.08 worked out");
        Is("2.46 between 27.00 and 29.45, which are rounded, is one height and not two", All(Set(Metres, [P("TOP OF PLATE 29.45", 300, 268), P("LEVEL 3 27.00", 300, 300), P("2.46", 330, 285)]).Where(n => !n.Datum)), "Plate 8.07");

        // 2. The top of a wall named with its storey, and other marks with their value in one text.
        TextPiece[] house = Column(("T/O WALL SECOND FLOOR 105325", 200), ("T/O SECOND FLOOR 102820", 255), ("T/O WALL MAIN FLOOR 102505", 267), ("MAIN FLOOR 100000", 326));
        Is("T/O WALL SECOND FLOOR and T/O WALL MAIN FLOOR", All(Set(Metres, house)), "Top 345.55 elevation; Top AFF 8.22 worked out; Level 337.34 elevation; Top 336.3 elevation; Top AFF 8.22 worked out; Level 328.08 elevation");
        Row("T/O WALL MAIN FLOOR 102505 for a wall", wall, Set(Metres, Column(("T/O WALL MAIN FLOOR 102505", 267), ("MAIN FLOOR 100000", 326))), null, false, 8.22m, "Worked out from two elevations on the drawing: check that both are measured from the same level.");
        Is("T/O WALL MAIN FLOOR over the basement floor, a foundation wall", All(Set(Metres, Column(("T/O WALL MAIN FLOOR 99700", 267), ("BASEMENT FLOOR 97200", 326))).Where(n => !n.Datum)), "");
        Is("T/O WALL above the roof marked in its column, a parapet", All(Set(Feet, Column(("T/O WALL 124'-0\"", 200), ("U/S ROOF DECK 118'-0\"", 224), ("MAIN FLOOR 100'-0\"", 296))).Where(n => !n.Datum)), "Structure AFF 18 worked out");
        Is("T/O PLATE MAIN FLOOR is that storey's plate", All(Set(Feet, Column(("T/O PLATE MAIN FLOOR 109'-1\"", 264), ("MAIN FLOOR 100'-0\"", 300)))), "Plate 109.08 elevation; Plate 9.08 worked out; Level 100 elevation");
        Is("T/O SECOND FLOOR is a floor", All(Set(Feet, Column(("T/O SECOND FLOOR 110'-0\"", 260), ("MAIN FLOOR 100'-0\"", 300)))), "Level 110 elevation; Level 100 elevation");
        foreach (var (name, value, expected) in new[]
        {
            ("CLG EL.", "109'-0\"", "Ceiling 9 worked out"), ("BULKHEAD", "108'-0\"", "Bulkhead 8 worked out"), ("T/O PLATE", "109'-0\"", "Plate 9 worked out"), ("T/O PLATE", "103.050", "Plate 10.01 worked out"), ("U/S JOIST", "103.050", "Structure AFF 10.01 worked out"), ("U/S CEILING", "109'-0\"", "Ceiling 9 worked out"),
            // No elevation: a height above the floor, a thickness, a size.
            ("CLG", "9'-0\"", ""), ("BULKHEAD", "8'-0\"", ""), ("T/O SLAB", "150", ""), ("TILE", "103.050", "")
        })
            Is($"{name} {value} as one text over MAIN FLOOR", All(Set(value.Contains('\'') ? Feet : Metres, Column(($"{name} {value}", 264), (value.Contains('\'') ? "MAIN FLOOR 100'-0\"" : "MAIN FLOOR 100.000", 300))).Where(n => n.Line.Contains(" minus ", StringComparison.Ordinal))), expected);

        Is("U/G PARKING P1 with its value in two units", All(Set(Metres, Column(("U/G PARKING P1 83.16 m [272'-10\"]", 264)))), "Level 272.83 elevation");
        Is("PARKING 12 is a stall", All(Set(Metres, Column(("PARKING 12 83.16 m [272'-10\"]", 264)))), "");

        // 3. Elevations with two decimals and no unit: the distances between the floors say what they are in.
        TextPiece[] site = Column(("19.15 T/O WALL", 268), ("16.69 U.F.E.", 296), ("13.60 M.F.E.", 331)), survey = Column(("T/O WALL 119.15", 200), ("UPPER FLOOR 110.10", 296), ("MAIN FLOOR 100.00", 400));
        Is("M.F.E. 13.60, U.F.E. 16.69 and T/O WALL 19.15 on a set in feet", All(Set(Feet, site)), "Top 62.83 elevation; Top AFF 8.07 worked out; Level 54.76 elevation; Level 44.62 elevation");
        Row("T/O WALL 19.15 for a wall", wall, Set(Feet, site), null, false, 8.07m, "The drawing prints no unit for them: they are taken as metres, because the distances between the marks do not fit feet.");
        Is("100.00, 110.10 and 119.15 on a metric set", All(Set(Metres, survey)), "Top 119.15 elevation; Top AFF 9.05 worked out; Level 110.1 elevation; Level 100 elevation");
        Row("T/O WALL 119.15 on a metric set, for a wall", wall, Set(Metres, survey), null, false, 9.05m, "they are taken as feet, because the distances between the marks do not fit metres.");
        Is("the same on a set in feet", All(Set(Feet, survey)), "Top 119.15 elevation; Top AFF 9.05 worked out; Level 110.1 elevation; Level 100 elevation");
        Is("one distance that contradicts the set settles nothing", All(Set(Feet, Column(("16.69 U.F.E.", 296), ("13.60 M.F.E.", 331)))), "Level 54.76 elevation open; Level 44.62 elevation open");
        Is("distances that say both settle nothing", All(Set(Feet, Column(("THIRD FLOOR 113.10", 200), ("SECOND FLOOR 103.10", 296), ("MAIN FLOOR 100.00", 331)))).Contains("open", StringComparison.Ordinal) ? "open" : "settled", "open");
        string Unit(params (string, double)[] marks) => All(Set(Feet, Column(marks))).Contains("open", StringComparison.Ordinal) ? "open" : "settled";
        Is("two distances in metres and one in feet settle nothing either", Unit(("FOURTH FLOOR 116.30", 104), ("THIRD FLOOR 106.30", 200), ("SECOND FLOOR 103.10", 230), ("MAIN FLOOR 100.00", 260)), "open");
        Is("the plate of the entry above the second floor says nothing about the unit", Unit(("ENTRY WALLS TOP PLATE EL. 112.11", 270), ("SECOND FLOOR EL. 109.00", 300), ("MAIN FLOOR EL. 100.00", 386)), "settled");
        Is("one odd plate against two distances that agree with the set", Unit(("TOP PLATE EL. 112.11", 270), ("SECOND FLOOR EL. 109.00", 300), ("TOP PLATE EL. 108.00", 310), ("MAIN FLOOR EL. 100.00", 386)), "settled");
        Is("a distance that fits neither settles nothing", All(Set(Feet, Column(("SECOND FLOOR 105.60", 296), ("MAIN FLOOR 100.00", 331)))), "Level 346.46 elevation open; Level 328.08 elevation open");
        Is("a garage slab beside the main floor is no storey", All(Set(Feet, Column(("MAIN FLOOR 103.00", 296), ("GARAGE SLAB 100.00", 316)))), "Level 103 elevation; Level 100 elevation");
        Is("a sheet without floors one over another follows the sheets that have them", All(Set(Feet, site, [P("MAIN FLOOR EL. 13.60", 300, 300)]).Where(n => n.Page == 2)), "Level 44.62 elevation");
        Is("but not for a value in another range", All(Set(Feet, site, [P("MAIN FLOOR EL. 113.60", 300, 300)]).Where(n => n.Page == 2)), "Level 113.6 elevation");
        Row("T/O WALL 19.15 where nothing settles the unit", wall, Set(Feet, Column(("T/O WALL 116.69", 296), ("SECOND FLOOR 113.10", 331), ("MAIN FLOOR 103.10", 400))), null, false, null, "Not used: T/O WALL 116.69 (an elevation from the project datum, not a height above this floor).");

        Is("two distances in metres settle nothing beside a floor distance that fits neither", Unit(("T/O WALL 111.30", 170), ("THIRD FLOOR 108.70", 200), ("SECOND FLOOR 105.60", 235), ("MAIN FLOOR 100.00", 300)), "open");
        Is("walls alone settle nothing on a set that says nothing", All(Set("", Column(("T/O WALL 109.50", 200), ("T/O WALL 108.20", 215), ("MAIN FLOOR 100.00", 300)))).Contains("worked out", StringComparison.Ordinal) ? "a height" : "", "");
        // A hall in metres is as high as a room in feet, and a low wall in feet is as many feet high as a room is metres.
        Is("walls 9.50 and a deck 8.20 over 100.00 on a metric set are a hall", All(Set(Metres, Column(("T/O WALL 109.50", 200), ("U/S DECK 108.20", 215), ("MAIN FLOOR 100.00", 300))).Where(n => n.Surface == "Level" || !n.Datum)), "Structure AFF 26.9 worked out; Level 328.08 elevation");
        Is("walls 4.00 and 3.50 over 100.00 on a set in feet are no rooms in metres", All(Set(Feet, Column(("T/O WALL 104.00", 250), ("T/O WALL 103.50", 260), ("MAIN FLOOR 100.00", 300))).Where(n => !n.Datum)), "");
        Is("a high storey of 5.50 on a metric set stays in metres", All(Set(Metres, Column(("LEVEL 2 105.50", 200), ("U/S DECK 104.80", 215), ("LEVEL 1 100.00", 300))).Where(n => !n.Datum)), "Structure AFF 15.75 worked out");
        var marks = Set(Metres, survey);
        test("Printed walls: a top of wall and a floor taken as feet can be picked together", PickedNotes.Read(false, [marks.Single(n => n.Surface == "Top"), marks.Last(n => n.Surface == "Level")]).Feet is decimal apartInFeet && decimal.Round(apartInFeet, 2) == 19.15m);
        foreach (string g in new[] { "GFE 12.62", "12.62 GFE" }) Is($"{g} alone on a set in feet, where the lot is surveyed in metres", All(Set(Feet, [P(g, 300, 300)])), "Floor 41.4 open");

        // 4. A plate measured from the floor below the one it stands on.
        TextPiece[] upper = Column(("TOP OF PLATE 19'-0\"", 200), ("SECOND FLOOR(149') 11'-0\"", 256), ("FIRST FLOOR(138') 0'-0\"", 333));
        Is("TOP OF PLATE 19'-0\" over SECOND FLOOR(149') 11'-0\"", All(Set(Feet, upper)), "Plate 19 elevation; Plate 8 worked out; Level 11 elevation; Level 0 elevation");
        Row("TOP OF PLATE 19'-0\" for an upper wall", wall, Set(Feet, upper), null, false, 8, "Worked out from two elevations");
        TextPiece[] apart = [P("TOP OF PLATE 19'-0\"", 300, 200), P("SECOND FLOOR 11'-0\"", 600, 256), P("FIRST FLOOR 0'-0\"", 600, 333)];
        Row("TOP OF PLATE 19'-0\" with the floors in another column", wall, Set(Feet, apart), null, false, null, "Not used: TOP OF PLATE 19'-0\" (an elevation from the project datum, not a height above this floor).");
        Row("TOP OF PLATE 9'-0\" with the same floors", wall, Set(Feet, [P("TOP OF PLATE 9'-0\"", 300, 270), .. apart[1..]]), null, false, 9, "verify it is measured from this floor");
        Row("TOP OF PLATE 19'-0\" with no floor between", wall, Set(Feet, [apart[0], apart[2]]), null, false, 19, "verify it is measured from this floor");

        Row("TOP OF PLATE 19'-0\" with the second floor at 15'-0\", too close under it", wall, Set(Feet, [apart[0], P("SECOND FLOOR 15'-0\"", 600, 228), apart[2]]), null, false, 19, "verify it is measured from this floor");

        Row("TOP OF PLATE 19'-0\" with the second floor marked above it, on another drawing", wall, Set(Feet, [P("TOP OF PLATE 19'-0\"", 300, 260), P("SECOND FLOOR 11'-0\"", 600, 200), P("FIRST FLOOR 0'-0\"", 600, 333)]), null, false, 19, "verify it is measured from this floor");
        Row("TOP OF PLATE 19'-0\" with the two floors in different columns", wall, Set(Feet, [P("TOP OF PLATE 19'-0\"", 300, 200), P("SECOND FLOOR EL. 11'-0\"", 600, 256), P("FIRST FLOOR EL. 0'-0\"", 900, 333)]), null, false, 19, "verify it is measured from this floor");

        // 5. A height that names its storey counts there only.
        var second = Set(Feet, [P("LEVEL 2 CEILING 9'-0\"", 300, 300)]);
        Row("LEVEL 2 CEILING 9'-0\" on LEVEL 2", ceiling, second, "LEVEL 2", true, 9, "inside the room.");
        Row("LEVEL 2 CEILING 9'-0\" on SECOND FLOOR", ceiling, second, "SECOND FLOOR", true, 9, "inside the room.");
        Row("LEVEL 2 CEILING 9'-0\" on MAIN FLOOR", ceiling, second, "MAIN FLOOR", false, null, "Not used: LEVEL 2 CEILING 9'-0\". This is a height on LEVEL 2, and this sheet shows MAIN FLOOR.");
        Row("LEVEL 2 CEILING 9'-0\" on a sheet of no known storey", ceiling, second, null, false, 9, "This height is for LEVEL 2, and the app does not know which storey this sheet shows: check that it is this room's storey.");
        Row("LEVEL 3 CEILING 9'-0\" on UPPER FLOOR", ceiling, Set(Feet, [P("LEVEL 3 CEILING 9'-0\"", 300, 300)]), "UPPER FLOOR", false, 9, "This height is for LEVEL 3, and the app does not know whether that is the UPPER FLOOR this sheet shows: check that it is this room's storey.");
        Row("CEILING 9'-0\" on MAIN FLOOR", ceiling, Set(Feet, [P("CEILING 9'-0\"", 300, 300)]), "MAIN FLOOR", true, 9, "inside the room.");
        foreach (var (a, b, same) in new (string, string, bool?)[] { ("MAIN", "LEVEL 1", true), ("GROUND FLOOR", "MAIN FLOOR", true), ("LOWER LEVEL", "BASEMENT", true), ("UPPER FLOOR", "SECOND FLOOR", true), ("SECOND FLOOR", "THIRD FLOOR", false), ("BASEMENT", "MAIN FLOOR", false), ("LEVEL 4", "FOURTH FLOOR", true), ("LEVEL 12", "LEVEL 2", false), ("UPPER FLOOR", "THIRD FLOOR", null), ("MEZZANINE", "MAIN FLOOR", null) })
            test($"Printed walls: {a} and {b} are {(same == true ? "one storey" : same == false ? "two storeys" : "not known to be one storey")}", Datums.SameStorey(a, b) == same && Datums.SameStorey(b, a) == same);

        // A dimension from a floor to the top of its walls is for that floor, where the sheet marks more than one.
        TextPiece[] high = [P("T/O WALL 118'-1\"", 300, 200), P("SECOND FLOOR 110'-0\"", 300, 260), P("8'-1\"", 330, 230)], floors = [.. high, P("MAIN FLOOR 100'-0\"", 300, 335)];
        Row("8'-1\" from SECOND FLOOR to T/O WALL beside MAIN FLOOR", wall, Set(Feet, floors), null, false, 8.08m, "This height is for SECOND FLOOR, and the app does not know which storey this sheet shows: check that it is this room's storey.");
        Row("the same on the sheet of SECOND FLOOR", wall, Set(Feet, floors), "SECOND FLOOR", true, 8.08m, "inside the room.");
        Row("the same on the sheet of MAIN FLOOR", wall, Set(Feet, floors), "MAIN FLOOR", false, null, "This is a height on SECOND FLOOR, and this sheet shows MAIN FLOOR.");
        Row("the same where no other floor is marked", wall, Set(Feet, high), null, true, 8.08m, "inside the room.");
        Row("the same where only another sheet marks another floor", wall, Set(Feet, high, [P("MAIN FLOOR 100'-0\"", 300, 335), P("BASEMENT 91'-0\"", 300, 400)]), null, true, 8.08m, "inside the room.");
        // Two elevations side by side at different heights on the sheet, and a dimension from the main floor to its ceiling.
        TextPiece[] View(double x, double y) => [P("T/O WALL 118'-1\"", x, y), P("SECOND FLOOR 110'-0\"", x, y + 60), P("MAIN FLOOR 100'-0\"", x, y + 135)];
        Is("8'-1\" above MAIN FLOOR, beside a second view", All(Set(Feet, [.. View(300, 200), .. View(100, 350), P("8'-1\"", 270, 300)]).Where(n => n.Surface == "Top AFF" && !n.Line.Contains(" minus ", StringComparison.Ordinal))), "");

        // 6. Written notes.
        foreach (var (text, expected) in new[]
        {
            ("KNEE WALL HEIGHT = 5'-2\"", "Pony wall 5.17"), ("PONY WALL HT. 42\"", "Pony wall 3.5"), ("HALF WALL HEIGHT: 1060 MM", "Pony wall 3.48"), ("WALL HEIGHT = 9'-1\"", "Wall 9.08"), ("GWB BULKHEAD @ 2100mm TO U.S.", "Bulkhead 6.89"),
            ("NEW GWB BULKHEAD @ 8'-0\" TO UNDERSIDE OF BULKHEAD", "Bulkhead 8"), ("KNEE WALL HEIGHT = 9'-0\"", ""), ("KNEE WALL HEIGHT = 5'-2\" STUDS", ""), ("RETAINING KNEE WALL HEIGHT = 5'-2\"", ""), ("BULKHEAD @ 400mm TO U.S.", ""), ("BULKHEAD @ 4'-0\" TO U.S.", ""), ("REMOVE BULKHEAD @ 2100mm TO U.S.", ""), ("BULKHEAD @ 2100mm TO U.S. (TO BE REMOVED)", ""), ("BULKHEAD @ 2100 WIDE", "")
        }) Is(text, All(Set("", [P(text, 300, 300)])), expected);
        Is("KNEE WALL over HEIGHT = 5'-2\"", All(Set("", [P("KNEE WALL", 300, 300), P("HEIGHT = 5'-2\"", 300, 304.5)])), "Pony wall 5.17");
        Is("GWB BULKHEAD @ over 2100mm TO U.S. and PROVIDE PAINT FINISH", All(Set("", [P("GWB BULKHEAD @", 300, 300), P("2100mm TO U.S.", 300, 304.5), P("PROVIDE PAINT FINISH", 300, 309)])), "Bulkhead 6.89");
        Row("KNEE WALL HEIGHT = 5'-2\" for the walls of a room", wall, Set("", [P("KNEE WALL HEIGHT = 5'-2\"", 300, 300)]), null, false, null, "Short wall noted (KNEE WALL HEIGHT = 5'-2\"). Trace it separately at that height.");
    }
}
