using System.Text;
using Drywall;

// 0.2.3.9: ceiling heights printed on another sheet, brought to a room by its number and name or by laying the sheets over one another.
static class RoomLinkChecks
{
    static TextPiece P(string text, double x, double y, double h = 2.4) => new(text, new(x, y), h) { W = text.Length * h * .72, H = h };
    static TextPiece L(string text, double left, double y, double h = 2.4) => P(text, left, y, h) is var p ? p with { At = new(left + p.W / 2, y) } : p;
    // A room with its name over its number.
    static TextPiece[] Room(string name, string number, double x, double y) => [P(name, x, y), P(number, x, y + 4.4)];
    static Pt[] Box(double x0, double y0, double x1, double y1) => [new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1)];
    static Seg S(double x0, double y0, double x1, double y1, bool filled = false) => new(new(x0, y0), new(x1, y1), filled);
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10);
    static Trace Lid(Pt[] at, int page = 1) => new(Guid.NewGuid(), page, true, at, 0, 1, []);
    static Trace Wall(Pt[] at) => new(Guid.NewGuid(), 1, false, [.. at, at[0]], 8, 1, []);

    // The practice storey: four rooms between walls that stand at different distances, moved and scaled as the other sheet asks.
    static readonly Pt[] Office = Box(150, 150, 260, 270), Women = Box(260, 150, 345, 270), Lounge = Box(150, 270, 345, 420), Store = Box(345, 150, 470, 420);
    static readonly (string Name, string Number, double X, double Y)[] Names = [("OFFICE", "201", 205, 200), ("WOMEN", "203", 302, 200), ("LOUNGE", "204", 240, 330), ("STORAGE", "206", 410, 300)];
    static TextPiece[] Storey(double s = 1, double dx = 0, double dy = 0) => [.. Names.SelectMany(n => Room(n.Name, n.Number, n.X * s + dx, n.Y * s + dy))];
    static readonly double[] Across = [150, 153, 178, 209, 226, 260, 263, 291, 318, 345, 348, 377, 415, 442, 470, 473], Up = [150, 153, 171, 183, 194, 208, 226, 243, 255, 270, 273, 292, 301, 322, 337, 357, 368, 389, 417, 420];
    static List<Seg> Lines(double s = 1, double dx = 0, double dy = 0) => [.. Across.Select((x, i) => S(x * s + dx, (150 + i % 3 * 20) * s + dy, x * s + dx, (420 - i % 4 * 25) * s + dy)),
        .. Up.Select((y, i) => S((150 + i % 4 * 15) * s + dx, y * s + dy, (470 - i % 3 * 30) * s + dx, y * s + dy))];
    static HeightNote Tag(string line, decimal feet, double x, double y, int page = 2, string surface = "Ceiling") => new(page, surface, feet, line, "") { At = new(x, y) };
    static RoomLinks.Sheet Page(int page, IEnumerable<TextPiece> lines, List<Seg>? strokes = null, string? level = null) => new(page, lines.ToList(), level, () => strokes ?? []);

    // What the rows of Auto heights say, with links and without.
    static List<HeightProposal> Rows(Trace[] traces, HeightNote[] notes, params RoomLinks.Sheet[] sheets)
    {
        var job = new Project { Name = "Links", Drawing = "a.pdf", Pages = 9, Scales = new() { [1] = Scale }, Traces = traces };
        return HeightResolver.ProposeAll(job, notes, _ => null, RoomLinks.Link(traces, notes, p => sheets.FirstOrDefault(s => s.Page == p), feet: p => p == 1 ? .1 : null));
    }
    static HeightProposal Row(Pt[] room, HeightNote[] notes, params RoomLinks.Sheet[] sheets) => Rows([Lid(room)], notes, sheets)[0];

    // A room finish schedule with its headings on two lines, as offices print it.
    static TextPiece[] Schedule(string women = "9'-0\"", string surface = "PT GWB", string number = "203", string name = "WOMEN") =>
    [
        P("ROOM FINISH SCHEDULE", 200, 90, 4), P("CEILING", 260, 98.8), L("NO.", 100, 103), L("ROOM NAME", 120, 103), L("FLOOR", 170, 103), L("BASE", 200, 103), L("FINISH", 240, 103), L("HEIGHT", 270, 103), L("REMARKS", 300, 103),
        L("201", 100, 109), L("OFFICE", 120, 109), L("CPT", 170, 109), L("RB", 200, 109), L("ACT-1", 240, 109), L("8'-8\"", 270, 109),
        L(number, 100, 115), L(name, 120, 115), L("CT", 170, 115), L("CT", 200, 115), L(surface, 240, 115), L(women, 270, 115),
        L("204", 100, 121), L("LOUNGE", 120, 121), L("VCT", 170, 121), L("RB", 200, 121), L("PT GWB", 240, 121), L("10'-0\" 3", 270, 121),
        L("206", 100, 127), L("STORAGE", 120, 127), L("CONC", 170, 127), L("-", 200, 127), L("EXPOSED", 240, 127), L("-", 270, 127),
    ];
    static HeightNote[] Read(params TextPiece[] schedule) => CeilingNotes.Schedule(2, "", schedule).Select(n => n with { Page = 2 }).ToArray();

    public static async Task Run(Action<string, bool> test)
    {
        void Test(string name, bool good) => test("Room links: " + name, good);
        const string Missing = "No drawing note applies to this measurement. Enter the height from the drawings.";
        const string Unknown = " The app does not know what this ceiling is made of. It may be acoustic tile, not drywall: check the drawing before you use this height.";

        // Reading.
        var rows = Read(Schedule());
        string All(IEnumerable<HeightNote> notes) => string.Join("; ", notes.Select(n => $"{n.Mark} {n.Surface} {n.Feet:0.##}"));
        Test("a schedule with two lines of headings gives number, name, surface and height, also with a remark's number behind it",
            All(rows) == "201 OFFICE Acoustic 8.67; 203 WOMEN Ceiling 9; 204 LOUNGE Ceiling 10");
        Test("a schedule without a column for the material says that the ceiling is not known",
            Read(Schedule().Where(l => l.Text is not ("FINISH" or "ACT-1" or "PT GWB" or "EXPOSED" or "CEILING")).Select(l => l.Text == "HEIGHT" ? L("CEILING HEIGHT", 262, 103) : l).ToArray()) is { Length: 3 } bare && bare.All(n => n.Surface == "Ceiling" && n.Finish == CeilingNotes.NotKnown));
        Test("... and a cell with drywall and tile says neither", Read(Schedule(surface: "GWB / LAY-IN")) is [_, { Surface: "Ceiling", Finish: CeilingNotes.NotKnown }, _]);
        TextPiece[] under = [.. Names.SelectMany(n => Room(n.Name, n.Number, n.X, n.Y).Append(P("9'-0\"", n.X, n.Y + 10.5)))];
        Test("heights under the name and number of rooms, on a sheet that is no ceiling plan", All(CeilingTags.UnderRooms(2, "", under, [])) == "201 OFFICE Ceiling 9; 203 WOMEN Ceiling 9; 204 LOUNGE Ceiling 9; 206 STORAGE Ceiling 9");
        Test("... not under two rooms only", !CeilingTags.UnderRooms(2, "", under[..6], []).Any());
        Test("... not under numbers without a name (doors, windows)", !CeilingTags.UnderRooms(2, "", under.Where(l => !Names.Any(n => n.Name == l.Text)).ToList(), []).Any());
        Test("... not placed differently each time", !CeilingTags.UnderRooms(2, "", under.Select((l, i) => i % 3 == 2 ? l with { At = new(l.At.X, l.At.Y - i / 3 * 1.3) } : l).ToList(), []).Any());

        HeightNote[] far = Read([.. Schedule(), .. Enumerable.Range(0, 8).SelectMany(i => new[] { L($"{210 + i}", 100, 133 + 6 * i), L("EXISTING ROOM", 120, 133 + 6 * i) }), L("220", 100, 181), L("OFFICE", 120, 181), L("PT GWB", 240, 181), L("8'-0\"", 270, 181)]);
        Test("a schedule goes on after rooms without a ceiling height", All(far).EndsWith("; 220 OFFICE Ceiling 8", StringComparison.Ordinal));
        Test("... and two rooms with one name and different ceilings are told apart by their numbers only", far[0].Room == null && far[3].Room == null && far[1].Room == "WOMEN");
        Test("ALL CEILINGS 9'-0\" UON is a note for the whole sheet", Vertical.Read(2, [P("ALL CEILINGS 9'-0\" UON", 300, 300)], "").ToList() is [{ General: true, Surface: "Ceiling", Feet: 9 }]);
        // Bare heights on a ceiling plan.
        TextPiece rcp = P("REFLECTED CEILING PLAN", 300, 480, 5);
        List<HeightNote> Tags(List<Seg> strokes, params TextPiece[] words) => CeilingTags.Read(2, "", [.. words, rcp], [], () => strokes).ToList();
        List<Seg> level = [S(290, 300, 292, 300, true), S(290, 300, 288, 300, true), S(290, 300, 290, 302, true), S(290, 300, 290, 298, true)];
        Test("a height beside the round level mark", Tags(level, P("9'-0\"", 300, 300)) is [{ Surface: "Ceiling", Feet: 9, Finish: CeilingNotes.NotKnown }]);
        Test("... not without the mark, or with one side missing", Tags([], P("9'-0\"", 300, 300)).Count == 0 && Tags(level[..3], P("9'-0\"", 300, 300)).Count == 0);
        Test("... not the height of a light", Tags(level, P("9'-0\"", 300, 300), P("PENDANT LIGHT", 300, 304)).Count == 0);
        Test("... an empty mark is no height", Tags(level).Count == 0);
        TextPiece[] boxes = [P("M101", 200, 200), P("8'-6\"", 200, 208), P("M102", 300, 200), P("9'-0\"", 300, 208), P("M103", 400, 240), P("9'-0\"", 400, 248)];
        Test("heights under the numbers of three rooms, with room for a box between", All(Tags([], boxes)) == "M101 Ceiling 8.5; M102 Ceiling 9; M103 Ceiling 9");
        Test("... not under the types of lamps (P11, P12)", Tags([], [.. boxes.Select((l, i) => i % 2 == 0 ? l with { Text = $"P{11 + i}" } : l)]).Count == 0);
        Test("... not the sample of a legend", All(Tags([], [.. boxes, L("CEILING HEIGHT", 415, 248)])) == "M101 Ceiling 8.5; M102 Ceiling 9");
        Test("... not a column of heights", Tags([], [.. boxes, P("7'-0\"", 200, 212), P("7'-0\"", 300, 212), P("7'-0\"", 400, 252)]).Count == 0);
        List<Seg> grid = [S(260, 301.8, 340, 301.8), S(259, 302.8, 261, 300.8), S(339, 302.8, 341, 300.8)];
        Test("9'-0\" A.F.F. on a line of the ceiling grid is a height, @ 9'-0\" on a dimension line is not", Tags(grid, P("9'-0\" A.F.F.", 300, 300)).Count == 1 && Tags(grid, P("@9'-0\"", 300, 300)).Count == 0 && Tags([], P("@9'-0\"", 300, 300)).Count == 1);
        List<Seg> sides = [S(293, 297, 307, 297), S(293, 303, 307, 303), S(293, 297, 293, 303), S(307, 297, 307, 303)];
        Test("a height in a box of its own, also on a line of the ceiling grid", Tags(sides, P("9'-0\"", 300, 300)) is [{ Surface: "Ceiling", Feet: 9, Finish: CeilingNotes.NotKnown }] && Tags([.. sides, .. grid], P("2591mm", 300, 300)).Count == 1);
        Test("... not with one side missing, and not four digits that can be a room's number", Tags(sides[..3], P("9'-0\"", 300, 300)).Count == 0 && Tags(sides, P("2104", 300, 300)).Count == 0 && Tags([.. sides[..3], .. grid], P("2591mm", 300, 300)).Count == 0);
        Test("... not the white patch behind the number of a dimension line", Tags([.. sides.Select(s => s with { Filled = true }), .. grid], P("10'-0\"", 300, 300)).Count == 0);
        Test("... but a box whose lines are filled strips is one", Tags([.. sides.SelectMany(s => new[] { s with { Filled = true }, S(s.A.X + .1, s.A.Y + .1, s.B.X + .1, s.B.Y + .1, true) })], P("9'-0\"", 300, 300)).Count == 1);
        Test("a height in millimetres is no room number", RoomLinks.Marks([.. Room("GYM", "2642MM", 300, 300)]).All(m => m.Number == null) && RoomLinks.Marks([.. Room("GYM", "2642", 300, 300)]) is [{ Number: "2642" }]);
        // A round dot comes from the drawing as one slanted stroke (Linework).
        List<Seg> leader = [S(300, 303, 300, 330), S(299.3, 330.7, 300.7, 329.3, true)];
        bool Ends(string finish, bool doubted) => Tags(leader, P(finish, 300, 296), P("9'-0\"", 300, 300)) is [{ PointsAt: Pt end } tag] && end.Distance(new(300, 330)) <= .1 && tag.Pointed == doubted;
        Test("the line of a tag says where it ends, for drywall and for tile", Ends("GWB", true) && Ends("ACT-1", false));

        // By number and name.
        var plan = Page(1, Storey());
        var schedule = Page(2, Schedule());
        var women = Row(Women, rows, plan, schedule);
        Test("number and name in a schedule bring its height, and the row says from where", women is { Feet: 9, Status: HeightStatus.Low, Method: "Another sheet" }
            && women.Explanation == "Ceiling height 9'-0\" from the room finish schedule on page 2, room 203 WOMEN. Check that it is this room.");
        Test("... it never starts ticked, and can be ticked", !PickedNotes.StartsTicked(women, Lid(Women)) && PickedNotes.CanTick(women, Lid(Women)));
        Test("... its source is the line of the schedule", women.Sources is [{ Page: 2 } source] && rows[1].At == source.At);
        Test("without the links the row stays empty (control)", HeightResolver.ProposeAll(new Project { Name = "a", Drawing = "a.pdf", Pages = 2, Traces = [Lid(Women)] }, rows, _ => null)[0] is { Status: HeightStatus.Missing, Explanation: Missing });
        var walls = Rows([Wall(Women)], rows, plan, schedule)[0];
        Test("a wall takes it as the ceiling it stops at", walls is { Feet: 9, Status: HeightStatus.Low } && walls.Explanation.EndsWith("Check that it is this room. The wall is assumed to stop at this ceiling."));
        var tile = Row(Office, rows, plan, schedule);
        Test("tile is said and not offered", tile is { Status: HeightStatus.Missing, Feet: null }
            && tile.Explanation == Missing + " Not used: acoustic or suspended ceiling 8'-8\" from the room finish schedule on page 2, room 201 OFFICE. That is no drywall ceiling and no wall height.");
        Test("... for a wall neither", Rows([Wall(Office)], rows, plan, schedule)[0].Feet == null);
        TextPiece[] unnamed = [.. Schedule().Where(l => l.Text != "WOMEN")];
        Test("a line of the schedule with the number and no name gives the height, and the row says that only the number was read there",
            Row(Women, Read(unnamed), plan, Page(2, unnamed)) is { Feet: 9, Status: HeightStatus.Low } bareNumber && bareNumber.Explanation.StartsWith("Ceiling height 9'-0\" from the room finish schedule on page 2, room 203 WOMEN (the app read only the number there, no name). Check that it is this room.")
            && !women.Explanation.Contains("only the number"));
        var other = Read(Schedule(name: "ELECTRICAL"));
        var disagrees = Row(Women, other, plan, Page(2, Schedule(name: "ELECTRICAL")));
        Test("the same number with another name gives nothing, and the row says so", disagrees is { Status: HeightStatus.Missing, Feet: null }
            && disagrees.Explanation == Missing + " Room 203 ELECTRICAL on page 2 has the number of this room, 203 WOMEN, but another name. Its height is not used.");
        Test("a shorter spelling is the same name", RoomLinks.Same("WOMEN", "WOMEN'S RR") && RoomLinks.Same("STOR.", "STORAGE") && !RoomLinks.Same("OFFICE 1", "OFFICE 2") && !RoomLinks.Same("WOMEN", "MEN"));
        var twice = Row(Women, rows, Page(1, [.. Storey(), .. Room("MECHANICAL", "203", 600, 300)]), schedule);
        Test("a number given to two rooms of the plan gives nothing", twice.Feet == null && twice.Explanation.EndsWith(" Room number 203 is given to more than one room on these drawings. Its height is not used."));
        var both = Row(Box(150, 150, 345, 420), rows, plan, schedule);
        Test("two rooms with different ceilings in one outline give nothing", both.Feet == null && both.Explanation.Contains("Not used: ") && both.Explanation.EndsWith("The drawings give more than one height or more than one kind of ceiling here."));
        var half = Row(Box(260, 150, 470, 420), rows, plan, schedule);
        Test("a second room in the outline without a height stops the offer", half.Feet == null && half.Explanation.EndsWith("room 203 WOMEN. This outline also holds room 206 STORAGE, for which no height was found."));
        Test("... but the mark of a sensor or a light with one or two figures is no second room", Row(Women, rows, Page(1, [.. Storey(), .. Room("OS NCP", "10", 300, 250)]), schedule) is { Feet: 9 } sensor && !sensor.Explanation.Contains("OS NCP"));
        Test("... unless that room is measured by itself", Rows([Lid(Box(260, 150, 470, 420)), Lid(Store)], rows, plan, schedule)[0].Feet == 9);
        var shared = Rows([Lid(Women), Lid(Lounge), Wall(Women), new Trace(Guid.NewGuid(), 1, false, [new(265, 270), new(340, 270)], 8, 1, [])], rows, plan, schedule);
        Test("a wall between two rooms with different ceilings gets none", shared[0].Feet == 9 && shared[1].Feet == 10 && shared[3].Feet == null);

        var beside = Rows([Lid(Women), Lid(Store), new Trace(Guid.NewGuid(), 1, false, [new(345, 160), new(345, 260)], 8, 1, [])], rows, plan, schedule)[2];
        Test("... nor one beside a room without a height", beside.Feet == null && beside.Explanation.EndsWith("This wall also belongs to a room for which no height was found."));

        // A room scanned under its name meets the schedule of its storey without the links too.
        var called = Lid(Women) with { ScannedRoom = "3 WOMEN" };
        var byName = HeightResolver.Propose(called, [called], rows.Select(r => r with { Level = "FIRST FLOOR" }).ToList(), _ => "FIRST FLOOR");
        Test("a schedule line on another sheet found by the scanned name starts unticked as well", byName is { Feet: 9, Status: HeightStatus.Low } && !PickedNotes.StartsTicked(byName, called));

        // Storeys and phases.
        Test("another storey in the title: nothing", Row(Women, rows, Page(1, [.. Storey(), P("FIRST FLOOR PLAN", 300, 480, 5)]), Page(2, [.. Schedule(), P("SECOND FLOOR FINISHES", 300, 480, 5)])).Feet == null
            && Row(Women, rows, Page(1, [.. Storey(), P("FIRST FLOOR PLAN", 300, 480, 5)]), Page(2, [.. Schedule(), P("LEVEL 1 FINISHES", 300, 480, 5)])).Feet == 9);
        Test("another storey found by the scan: nothing", Row(Women, rows, Page(1, Storey(), level: "FIRST FLOOR"), Page(2, Schedule(), level: "SECOND FLOOR")).Feet == null);
        Test("a demolition plan gives nothing to the new work", Row(Women, rows, plan, Page(2, [.. Schedule(), P("DEMOLITION PLAN", 300, 480, 5)])).Feet == null
            && Row(Women, rows, plan, Page(2, [.. Schedule(), P("NEW WORK PLAN", 300, 480, 5)])).Feet == 9);

        // A number alone counts in a box of its own.
        HeightNote[] numbers = [Tag("M101 8'-6\"", 8.5m, 700, 100) with { Mark = new("M101", "", new(700, 96), 2.4), Finish = CeilingNotes.NotKnown }, Tag("M102 9'-0\"", 9, 760, 100) with { Mark = new("M102", "", new(760, 96), 2.4), Finish = CeilingNotes.NotKnown }];
        List<Seg> frame = [S(200, 197, 210, 197), S(200, 203, 210, 203), S(200, 197, 200, 203), S(210, 197, 210, 203)];
        TextPiece[] boxed = [P("M101", 205, 200, 2)], elsewhere = [P("8'-6\"", 700, 100)];
        Test("a boxed number without a name finds the height under that number", Row(Office, numbers, Page(1, boxed, frame), Page(2, elsewhere)) is { Feet: 8.5m, Status: HeightStatus.Low } single
            && single.Explanation == "Ceiling height 8'-6\" from the drawing on page 2, room M101 (the app read only the number there, no name). Check that it is this room." + Unknown);
        Test("... a number without the box can be a door: nothing", Row(Office, numbers, Page(1, boxed), Page(2, elsewhere)).Feet == null);
        Test("... two boxed numbers in one outline: nothing", Row(Office, numbers, Page(1, [.. boxed, P("M102", 235, 200, 2)], [.. frame, .. frame.Select(s => S(s.A.X + 30, s.A.Y, s.B.X + 30, s.B.Y))]), Page(2, elsewhere)).Feet == null);
        Test("... a number that has two names elsewhere: nothing", Row(Office, numbers, Page(1, boxed, frame), Page(2, [.. Room("NURSE", "M101", 300, 300), .. Room("JANITOR", "M101", 500, 300)])).Feet == null);

        // The mark of a door carries the number of the room behind it, often in a box.
        var hall = Box(150, 440, 470, 470);
        List<Seg> Frame(double x, double y) => [S(x - 6, y - 3, x + 6, y - 3), S(x - 6, y + 3, x + 6, y + 3), S(x - 6, y - 3, x - 6, y + 3), S(x + 6, y - 3, x + 6, y + 3)];
        Test("... a boxed number in the corridor is a door's when the plan shows a room of that number: nothing", Row(hall, rows, Page(1, [.. Storey(), P("203", 300, 455)], Frame(300, 455)), schedule).Feet == null
            && Row(hall, rows, Page(1, [P("203", 300, 455), P("203", 300, 200)], [.. Frame(300, 455), .. Frame(300, 200)]), schedule).Feet == null && Row(hall, rows, Page(1, [P("203", 300, 455)], Frame(300, 455)), schedule).Feet == 9);
        var corridor = Row(hall, rows, Page(1, [P("CORRIDOR", 200, 455), P("203", 300, 455)], Frame(300, 455)), schedule);
        Test("... and a name in the outline has to agree with it", corridor is { Feet: null } && corridor.Explanation.EndsWith(" Room 203 WOMEN on page 2 has the number of this room, 203 CORRIDOR, but another name. Its height is not used.")
            && Row(hall, rows, Page(1, [P("WOMEN", 200, 455), P("CLOSET", 400, 455), P("203", 300, 455)], Frame(300, 455)), schedule).Feet == null);
        Test("an area or a number of people under the room's number is no second room", new[] { "145", "145SF", "12" }.All(n => Row(Women, rows, Page(1, [.. Storey(), P(n, 302, 208.4)]), schedule).Feet == 9)
            && RoomLinks.Marks([P("OFFICE", 300, 300), P("145SF", 300, 304.4)]).All(m => m.Number == null));

        // By name, as house plans give it.
        HeightNote[] house = [Tag("KITCHEN: GYPSUM BOARD 9'-0\"", 9, 400, 200) with { Mark = new(null, "KITCHEN", new(300, 200), 2.4) }];
        RoomLinks.Sheet Floor(params TextPiece[] more) => Page(1, [P("KITCHEN", 205, 200), .. more], level: "MAIN FLOOR");
        Test("a name that stands once on the plan and once in the schedule of the storey", Row(Office, house, Floor(), Page(2, elsewhere, level: "MAIN FLOOR")) is { Feet: 9 });
        Test("... twice on the plan: nothing", Row(Office, house, Floor(P("KITCHEN", 600, 200)), Page(2, elsewhere, level: "MAIN FLOOR")).Feet == null);
        Test("... twice in the schedule: nothing", Row(Office, [.. house, house[0] with { At = new(400, 210), Feet = 8, Line = "KITCHEN: GYPSUM BOARD 8'-0\"" }], Floor(), Page(2, elsewhere, level: "MAIN FLOOR")).Feet == null);
        Test("... a storey that is not known: nothing", Row(Office, house, Floor(), Page(2, elsewhere)).Feet == null);

        // By place: the other sheet is moved by 60 and -20, and drawn at another scale.
        TextPiece title = P("REFLECTED CEILING PLAN", 300, 480, 5);
        RoomLinks.Sheet Ceilings(double s = 1, double dx = 60, double dy = -20, TextPiece[]? words = null, List<Seg>? strokes = null) => Page(2, [.. words ?? Storey(s, dx, dy), title], strokes ?? Lines(s, dx, dy));
        var drawnPlan = Page(1, Storey(), Lines());
        HeightNote In(double x, double y, string line = "GWB 9'-0\"", decimal feet = 9, double s = 1, double dx = 60, double dy = -20) => Tag(line, feet, x * s + dx, y * s + dy);
        var place = Row(Women, [In(300, 250)], drawnPlan, Ceilings());
        Test("a tag at the same place on the ceiling plan", place is { Feet: 9, Status: HeightStatus.Low }
            && place.Explanation == "Ceiling height 9'-0\" from the ceiling plan on page 2, at the same place as this room. Check that it is this room.");
        Test("... not on a sheet that is no ceiling plan (CLG beside a smoke detector)", Row(Women, [In(300, 250, "CLG 21'-1\"", 21 + 1 / 12m)], drawnPlan, Page(2, Storey(1, 60, -20), Lines(1, 60, -20))).Feet == null);
        Test("... not one in the next room", Row(Women, [In(200, 250)], drawnPlan, Ceilings()).Feet == null);
        Test("... at half the scale too", Row(Women, [In(300, 250, s: .5, dx: 100, dy: 40)], drawnPlan, Ceilings(.5, 100, 40)).Feet == 9);
        Test("... names lettered beside their rooms are put right by the walls", RoomLinks.Lay(drawnPlan, Ceilings(words: [.. Storey(1, 63, -17)])) is [{ Exact: true } laid] && Math.Abs(laid.X - 60) <= .3 && Math.Abs(laid.Y + 20) <= .3);
        // Rooms 211 to 215 lie beside the others on both sheets, under old names on one of them.
        TextPiece[] More(string name, double dx = 0, double dy = 0) => [.. Enumerable.Range(0, 5).SelectMany(i => Room(name + " " + (char)('A' + i), $"{211 + i}", 170 + 60 * i + dx, 390 + dy))];
        HeightProposal Before(string old) => Row(Women, [In(300, 250)], Page(1, [.. Storey(), .. More(old)], Lines()), Ceilings(words: [.. Storey(1, 60, -20), .. More("CLASSROOM", 60, -20)]));
        Test("... a sheet on which most rooms had other names before the work: nothing", Before("BEDROOM").Feet == null && Before("CLASSROOM").Feet == 9);
        Test("... two rooms in common are too few", Row(Women, [In(300, 250)], drawnPlan, Ceilings(words: [.. Storey(1, 60, -20)[..2], .. Storey(1, 60, -20)[6..]])).Feet == null);
        Test("... walls that do not fit: nothing", Row(Women, [In(300, 250)], drawnPlan, Ceilings(strokes: [.. Lines(1, 60, -20).Select((l, i) => S(l.A.X + (i * 7 % 11 - 5) * 1.7, l.A.Y + (i * 5 % 13 - 6) * 1.7, l.B.X + (i * 7 % 11 - 5) * 1.7, l.B.Y + (i * 5 % 13 - 6) * 1.7))])).Feet == null);
        Test("... another room's number at that place: nothing", Row(Women, [In(300, 250)], drawnPlan, Ceilings(words: [.. Storey(1, 60, -20).Select(l => l.Text == "203" ? l with { Text = "209" } : l)])).Feet == null);
        Test("... a tag whose line ends in the next room belongs there", Row(Women, [In(300, 250) with { Pointed = true, PointsAt = new(260, 230) }], drawnPlan, Ceilings()).Feet == null
            && Row(Office, [In(300, 250) with { Pointed = true, PointsAt = new(260, 230) }], drawnPlan, Ceilings()).Feet == 9);
        Test("... a tile tag beside the room with its line into it: said, not offered", Row(Women, [Tag("ACT-1 9'-4\"", 9 + 1 / 3m, 430, 220, surface: "Acoustic") with { PointsAt = new(360, 210) }], drawnPlan, Ceilings()) is { Feet: null } led && led.Explanation.Contains("9'-4\" from the ceiling plan"));
        var strip = Row(Women, [In(300, 250) with { At = new(430, 220), PointsAt = new(360, 210) }], drawnPlan, Ceilings());
        Test("... a height beside the room with its line into it may be for a strip of the ceiling only: said", strip.Feet == 9 && strip.Explanation == "Ceiling height 9'-0\" from the ceiling plan on page 2, printed outside this room with a line into it. Check that it is this room. It may be the height of only one part of this ceiling."
            && !Row(Women, [In(300, 250) with { At = new(430, 220), PointsAt = new(360, 210) }, In(300, 250)], drawnPlan, Ceilings()).Explanation.Contains("only one part"));
        const string OneStorey = " The app found the storey on only one of these two pages. Check that both show the same storey.";
        HeightProposal Floors(string? here, string? there) => Row(Women, [In(300, 250)], Page(1, Storey(), Lines(), here), Page(2, [.. Storey(1, 60, -20), title], Lines(1, 60, -20), there));
        Test("... the storey found on one of the two pages only: said", Floors(null, "SECOND FLOOR") is { Feet: 9 } lone && lone.Explanation == place.Explanation + OneStorey && Floors("FIRST FLOOR", null).Explanation == place.Explanation + OneStorey
            && Floors("SECOND FLOOR", "SECOND FLOOR").Explanation == place.Explanation && Floors(null, null).Explanation == place.Explanation);
        Test("... on another storey: nothing", Row(Women, [In(300, 250)], Page(1, Storey(), Lines(), "FIRST FLOOR"), Page(2, [.. Storey(1, 60, -20), title], Lines(1, 60, -20), "SECOND FLOOR")).Feet == null);
        Test("... another building in the title: nothing", Row(Women, [In(300, 250)], Page(1, [.. Storey(), P("BUILDING A FLOOR PLAN", 300, 480, 5)], Lines()), Ceilings(words: [.. Storey(1, 60, -20), P("BUILDING B", 300, 500, 5)])).Feet == null
            && Row(Women, [In(300, 250)], Page(1, [.. Storey(), P("BUILDING A FLOOR PLAN", 300, 480, 5)], Lines()), Ceilings(words: [.. Storey(1, 60, -20), P("BUILDING A", 300, 500, 5)])).Feet == 9);
        // The marks of the grid, for rooms whose names stand well beside them on the ceiling plan, each another way.
        TextPiece[] Marks(double dx, double dy, double left = 120, double top = 120) => [.. new[] { 150, 260, 345, 470 }.Select((x, i) => P("ABCD"[i..(i + 1)], x + dx, top + dy)), .. new[] { 150, 270, 420 }.Select((y, i) => P($"{i + 1}", left + dx, y + dy))];
        TextPiece[] Displaced(bool numbers) => [.. Names.SelectMany((n, i) => Room(n.Name, n.Number, n.X + 60 + (i % 2 * 50 - 25), n.Y - 20 + (i / 2 * 50 - 25))).Where(l => numbers || !char.IsDigit(l.Text[0]))];
        HeightProposal Gridded(bool numbers) => Row(Women, [In(300, 250)], Page(1, [.. Storey().Where(l => numbers || !char.IsDigit(l.Text[0])), .. Marks(0, 0), P("FLOOR PLAN", 300, 480, 5)], Lines()), Ceilings(words: [.. Displaced(numbers), .. Marks(60, -20)]));
        Test("... the marks of the grid do it where the names are lettered well beside the rooms", Gridded(true).Feet == 9);
        Test("... not when no room number bears it out: every storey has the same grid", Gridded(false).Feet == null);
        TextPiece[] border = [.. Enumerable.Range(0, 4).SelectMany(i => new[] { P("ABCD"[i..(i + 1)], 100 + 200 * i, 10), P($"{i + 1}", 10, 100 + 150 * i) }), P("A-101", 900, 690)];
        Test("... letters along the border of the sheet are no grid", Row(Women, [In(330, 200, dx: 30)], Page(1, [.. Storey(), .. border], Lines()), Ceilings(1, 30, -20, [.. Storey(1, 30, -20), .. border])).Feet == 9);
        Test("... not a line of a schedule that stands on the ceiling plan: it is for the room it names", Row(Office, [In(205, 250, "203 WOMEN: GWB 9'-0\"") with { Mark = new("203", "WOMEN", new(0, 0), 2.4) }], drawnPlan, Ceilings()).Feet == null);
        Test("... not a number whose unit the drawings leave open", Row(Women, [In(300, 250, "GWB 2743", 2743 / 304.8m) with { Unit = Vertical.MillimetresInferred }], drawnPlan, Ceilings()).Feet == null);
        HeightProposal Second(string storey) => Lid(Women) is var lid && new[] { In(300, 250, "LEVEL 2 CEILING 9'-0\"") with { Level = "LEVEL 2" } } is var notes
            ? HeightResolver.Propose(lid, [lid], notes, _ => storey, RoomLinks.Link([lid], notes, p => p == 1 ? drawnPlan : Ceilings()).GetValueOrDefault(lid.Id)) : throw new InvalidOperationException();
        Test("... not a height whose own words name another storey", Second("LEVEL 1").Feet == null && Second("LEVEL 2").Feet == 9);
        // Another plan can stand there.
        Test("... far outside what both sheets show: nothing", Row(Box(700, 150, 800, 270), [In(750, 200)], drawnPlan, Ceilings()).Feet == null);
        var two = Row(Women, [In(300, 250), In(290, 170, "GWB 8'-0\"", 8)], drawnPlan, Ceilings());
        Test("two heights in one outline: both are said, none is offered", two.Feet == null && two.Explanation == Missing
            + " Not used: ceiling height 8'-0\" from the ceiling plan on page 2, at the same place as this room; ceiling height 9'-0\" from the ceiling plan on page 2, at the same place as this room. The drawings give more than one height or more than one kind of ceiling here.");
        Test("tile beside drywall: none is offered", Row(Women, [In(300, 250), Tag("ACT 9'-0\"", 9, 350, 150, surface: "Acoustic")], drawnPlan, Ceilings()) is { Feet: null } mix && mix.Explanation.EndsWith("The drawings give more than one height or more than one kind of ceiling here."));
        HeightProposal Beside(string line, decimal feet, string surface) => Row(Women, [In(300, 250), Tag(line, feet, 350, 150, surface: surface)], drawnPlan, Ceilings());
        Test("a ceiling with a wood finish or an unknown code beside drywall: both are said, none is offered", new[] { Beside("WD1 10'-0\"", 10, "Other finish"), Beside("C1 10'-0\"", 10, "Finish tag") }.All(r => r.Feet == null
            && r.Explanation.Contains("9'-0\" from the ceiling plan") && r.Explanation.Contains("10'-0\" from the ceiling plan") && r.Explanation.EndsWith("more than one kind of ceiling here.")) && Beside("C1 9'-0\"", 9, "Finish tag").Feet == 9);
        Test("a slope beside a height: none is offered", Row(Women, [In(300, 250), Tag("SLOPE CLG", 0, 350, 150, surface: "Vault")], drawnPlan, Ceilings()) is { Feet: null, Rise: null });
        Test("an approximate or unsettled number keeps its warning", Row(Women, [In(300, 250) with { Approximate = true }], drawnPlan, Ceilings()).Explanation.Contains("approximate"));
        // A bulkhead on the ceiling plan is told, with a height for the room and without.
        HeightNote Drop(double x, double y) => Tag("BULKHEAD 8'-0\"", 8, x + 60, y - 20, surface: "Bulkhead");
        const string Dropped = " Bulkhead at 8 ft (BULKHEAD 8'-0\") on the ceiling plan on page 2, at the same place as this room. Trace it separately.";
        Test("a bulkhead on the ceiling plan in the room is told and is no second height", Row(Women, [In(300, 250), Drop(290, 170)], drawnPlan, Ceilings()) is { Feet: 9, Status: HeightStatus.Low } dropped && dropped.Explanation.EndsWith("Check that it is this room." + Dropped)
            && Row(Women, [Drop(290, 170)], drawnPlan, Ceilings()) is { Feet: null } only && only.Explanation == Missing + Dropped);
        Test("... not one in the next room, nor one the page itself shows", Row(Women, [In(300, 250), Drop(200, 170)], drawnPlan, Ceilings()).Explanation == place.Explanation
            && Row(Women, [Tag("BULKHEAD 8'-0\"", 8, 300, 240, 1, "Bulkhead"), Drop(290, 170)], drawnPlan, Ceilings()).Explanation.Split("Bulkhead at 8 ft").Length == 2);
        var both2 = Rows([Lid(Women), Lid(Lounge), new Trace(Guid.NewGuid(), 1, false, [new(265, 270), new(340, 270)], 8, 1, [])], [In(300, 250), Drop(240, 300)], drawnPlan, Ceilings())[2];
        Test("... and for a wall between two rooms it is not the height of the second room", both2.Feet == null && both2.Explanation.Contains("This wall also belongs to a room for which no height was found."));
        // Tiles: lines across the room 2 ft apart one way and 4 ft the other. One unit of the plan is a tenth of a foot.
        // The practice lines run through every room: here they stop at the walls of this one.
        Seg Clear(Seg l, double s, double dx, double dy) => l.Dx == 0 && (l.A.X - dx) / s is > 265 and < 343 ? S(l.A.X, 271 * s + dy, l.B.X, l.B.Y) : l.Dy == 0 && (l.A.Y - dy) / s is > 155 and < 268 ? S(l.A.X, l.A.Y, 259 * s + dx, l.B.Y) : l;
        List<Seg> Grid(double across, double down, double s = 1, double dx = 60, double dy = -20) => [.. Lines(s, dx, dy).Select(l => Clear(l, s, dx, dy)), .. Enumerable.Range(0, 40).Where(i => 270 + i * across < 344).Select(i => S((270 + i * across) * s + dx, 151 * s + dy, (270 + i * across) * s + dx, 269 * s + dy)),
            .. Enumerable.Range(0, 40).Where(i => 165 + i * down < 269).Select(i => S(261 * s + dx, (165 + i * down) * s + dy, 344 * s + dx, (165 + i * down) * s + dy))];
        string Tiled(double across, double down, double s = 1) => Row(Women, [In(300, 250, s: s, dx: 60, dy: -20)], drawnPlan, Ceilings(s, strokes: Grid(across, down, s))) is { Feet: 9 } t ? t.Explanation[place.Explanation.Length..] : "none";
        string Shown(string size) => $" The ceiling plan on page 2 shows a grid of about {size} there, as for ceiling tiles.";
        Test("a grid of tiles at the room's place on the ceiling plan is told", Tiled(20, 40) == Shown("2 ft by 4 ft") && Tiled(20, 20) == Shown("2 ft by 2 ft") && Tiled(39.37, 19.685) == Shown("2 ft by 4 ft"));
        Test("... also where the ceiling plan is drawn at half the scale", Row(Women, [In(300, 250, s: .5, dx: 100, dy: 40)], drawnPlan, Ceilings(.5, 100, 40, strokes: Grid(20, 40, .5, 100, 40))).Explanation.EndsWith(Shown("2 ft by 4 ft")));
        Test("... joists one way, planks and a finer pattern are no tiles", Tiled(20, 400) == "" && Tiled(5, 40) == "" && Tiled(10, 10) == "" && Tiled(28, 28) == "");
        // The floor plan at the left and the ceiling plan at the right of one sheet.
        HeightProposal OneSheet(Pt[] room, params string[] titles) => Row(room, [In(300, 250, dx: 420, dy: 10) with { Page = 1 }],
            Page(1, [.. Storey(), .. Storey(1, 420, 10), title, .. titles.Select((t, i) => P(t, 700, 480 + 20 * i, 5))], [.. Lines(), .. Lines(1, 420, 10)]));
        Test("the ceiling plan on the same sheet as the floor plan", OneSheet(Women, "FLOOR PLAN") is { Feet: 9, Status: HeightStatus.Low, Method: "Elsewhere on this sheet" } beneath
            && beneath.Explanation == "Ceiling height 9'-0\" from the ceiling plan on page 1, at the same place as this room. Check that it is this room." && OneSheet(Office, "FLOOR PLAN").Feet == null);
        Test("... not with a demolition plan or two storeys on that sheet", new[] { "DEMOLITION PLAN", "EXISTING RCP", "FIRST FLOOR - DEMOLITION" }.All(t => OneSheet(Women, "FLOOR PLAN", t).Feet == null) && OneSheet(Women, "FIRST FLOOR PLAN", "SECOND FLOOR PLAN").Feet == null);
        var general = Tag("ALL CEILINGS 9'-0\" U.N.O.", 9, 900, 300) with { General = true };
        Test("a note for the whole ceiling plan counts in a room without a tag", Row(Women, [general], drawnPlan, Ceilings()) is { Feet: 9 } whole
            && whole.Explanation == "Ceiling height 9'-0\" from the ceiling plan on page 2, in a note for the whole sheet. Check that it is this room.");
        Test("... and says so when it is about gypsum board ceilings", Row(Women, [Tag("ALL GYP BD CEILINGS ARE AT 9'-0\" A.F.F. UNO", 9, 900, 300) with { General = true }], drawnPlan, Ceilings()) is { Feet: 9, Status: HeightStatus.Low } boards
            && boards.Explanation == "Ceiling height 9'-0\" from the ceiling plan on page 2, in a note for the whole sheet. Check that it is this room. That note is about gypsum board ceilings: check on the ceiling plan that this room has one.");
        Test("... and gives way to a tag", Row(Women, [general, In(300, 250, "GWB 8'-0\"", 8)], drawnPlan, Ceilings()).Feet == 8);

        Test("... and to the schedule", Rows([Lid(Lounge)], [general with { Page = 3 }, rows[2]], drawnPlan, schedule, Page(3, [.. Storey(1, 60, -20), title], Lines(1, 60, -20)))[0] is { Feet: 10 });

        // The page of the measurement comes first.
        Test("a height on the page itself keeps its rules", Row(Women, [Tag("CLG 8'-0\"", 8, 300, 240, 1), In(300, 250)], drawnPlan, Ceilings()) is { Feet: 8, Status: HeightStatus.Medium });
        var against = Row(Women, [Tag("CLG 8'-0\"", 8, 300, 240, 1), .. rows], drawnPlan, schedule);
        Test("... and starts unticked where the schedule gives this room's number another ceiling", against is { Feet: 8, Status: HeightStatus.Low } && !PickedNotes.StartsTicked(against, Lid(Women))
            && against.Explanation.EndsWith(" The drawings also give this room another ceiling: ceiling height 9'-0\" from the room finish schedule on page 2, room 203 WOMEN. Check which one is right."));
        Test("... but not where the schedule says the same, and tile there is told too", Row(Women, [Tag("CLG 9'-0\"", 9, 300, 240, 1), .. rows], drawnPlan, schedule) is { Feet: 9, Status: HeightStatus.Medium } agrees && !agrees.Explanation.Contains("another ceiling")
            && Row(Office, [Tag("CLG 9'-0\"", 9, 205, 240, 1), .. rows], drawnPlan, schedule) is { Feet: 9, Status: HeightStatus.Low } tiled && tiled.Explanation.Contains("another ceiling: acoustic or suspended ceiling 8'-8\""));
        Test("a vault on the page itself stops the offer", Row(Women, [Tag("VAULTED CEILING", 0, 300, 240, 1, "Vault"), In(300, 250)], drawnPlan, Ceilings()) is { Feet: null } own && own.Explanation.Contains("This page says that the ceiling here is sloped, open or not of one height."));
        Test("tile on the page itself stops the offer", Row(Women, [Tag("ACT", 0, 300, 240, 1, "Acoustic"), In(300, 250)], drawnPlan, Ceilings()).Feet == null);

        // Corrections work on the readings, so an ignored one is gone and a corrected one is said in feet.
        Test("a corrected reading is said as corrected", Row(Women, [In(300, 250) with { Feet = 9.5m, Corrected = "9 to 9.5" }], drawnPlan, Ceilings()).Explanation.StartsWith("Ceiling height 9.5 ft from"));
        Test("heights are said as printed", RoomLinks.Printed(Tag("GWB 2743", 2743 / 304.8m, 0, 0)) == "2743 mm" && RoomLinks.Printed(Tag("tag 2743mm", 2743 / 304.8m, 0, 0)) == "2743 mm" && RoomLinks.Printed(Tag("CLG 2.70 M", 2.7m / .3048m, 0, 0)) == "2.70 m" && RoomLinks.Printed(Tag("8' - 6\" A.F.F.", 8.5m, 0, 0)) == "8'-6\"" && RoomLinks.Printed(Tag("C1", 8.5m, 0, 0)) == "8.5 ft");

        // The whole way from a drawing file, twice.
        var bytes = Drawing(Storey().Append(P("FLOOR PLAN", 300, 480, 5)), Schedule());
        async Task<string> Once()
        {
            using var doc = await Blueprint.Open(x => x.Write(bytes));
            var read = await doc.Heights(null, default);
            var job = new Project { Name = "Links", Drawing = "a.pdf", Pages = doc.Count, Scales = new() { [1] = Scale }, Traces = [Lid(Women), Lid(Office), Lid(Lounge), Lid(Store)] };
            return string.Join(" | ", HeightResolver.ProposeAll(job, read.Notes, p => read.Levels.GetValueOrDefault(p), doc.HeightsElsewhere(job, read.Notes, read.Levels)).Select(r => $"{r.Feet:0.##} {r.Explanation}"));
        }
        string first = await Once();
        Test("the same from a drawing file", first.StartsWith("9 " + women.Explanation + " |  " + tile.Explanation + " | 10 ", StringComparison.Ordinal) && first.EndsWith(" |  " + Missing, StringComparison.Ordinal));
        Test("... and the same every time", first == await Once());
    }

    // A drawing of two pages, 1,000 by 700, with lettering as wide as the fixture says.
    static byte[] Drawing(params IEnumerable<TextPiece>[] pages)
    {
        var objects = new List<string> { "<< /Type /Catalog /Pages 2 0 R >>", $"<< /Type /Pages /Kids [{string.Join(" ", pages.Select((_, i) => $"{4 + 2 * i} 0 R"))}] /Count {pages.Length} >>", "<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>" };
        foreach (var page in pages)
        {
            var text = new StringBuilder();
            foreach (var l in page) text.Append(FormattableString.Invariant($"BT /F {l.H * 1.2:0.##} Tf {l.At.X - l.W / 2:0.##} {700 - l.At.Y:0.##} Td ({l.Text}) Tj ET\n"));
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 1000 700] /Contents {objects.Count + 2} 0 R /Resources << /Font << /F 3 0 R >> >> >>");
            objects.Add($"<< /Length {text.Length} >>\nstream\n{text}endstream");
        }
        var pdf = new StringBuilder("%PDF-1.4\n"); var offsets = new List<int>();
        for (int i = 0; i < objects.Count; i++) { offsets.Add(pdf.Length); pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
        int xref = pdf.Length;
        pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (int o in offsets) pdf.Append($"{o:D10} 00000 n \n");
        return Encoding.ASCII.GetBytes(pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n").ToString());
    }
}
