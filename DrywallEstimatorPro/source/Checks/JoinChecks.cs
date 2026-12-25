using System.Globalization;

namespace Drywall;

// 0.2.3.7: rules that hold only when level lines, ceiling notes, the Heights window, Floor heights and the documents work together.
static class JoinChecks
{
    static TextPiece P(string text, double x, double y) => new(text, new(x, y), 3) { W = text.Length * 1.6, H = 3 };
    static List<HeightNote> All(params TextPiece[] pieces) => Within("", pieces);
    // The same page in a drawing set with this other text.
    static List<HeightNote> Within(string set, params TextPiece[] pieces)
    {
        var c = new HeightCollector(); c.Merge(HeightCollector.Read(1, [.. pieces], string.Join("\n", pieces.Select(p => p.Text)) + set, null));
        return c.Finish().Notes;
    }
    static string Name(HeightNote n) => $"{n.Surface} {n.Feet.ToString("0.##", CultureInfo.InvariantCulture)}{(n.Finish == null ? "" : ", " + n.Finish)}";

    // A text search that runs out of time on one page of a drawing set.
    public static async Task Pages(Action<string, bool> test, string folder)
    {
        string file = Path.Combine(folder, "together-10.pdf");
        Performance.WritePlanSet(file, 10);
        using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
        var whole = await doc.Heights(null, default);
        int[] pages = [.. whole.Notes.Select(n => n.Page).Distinct().Order()];
        int bad = pages[pages.Length / 2];
        doc.PageStarted = p => { if (p == bad) throw new System.Text.RegularExpressions.RegexMatchTimeoutException(); };
        var rest = await doc.Heights(null, default);
        test($"Together: page {bad}, whose text search ran out of time, is skipped and the other pages are still read", pages.Length > 2 && !whole.Skipped.Contains(bad)
            && rest.Skipped.Contains(bad) && rest.Skipped.Count == whole.Skipped.Count + 1 && rest.Notes.Select(n => n.Page).Distinct().Order().SequenceEqual(pages.Where(p => p != bad)));
        async Task<bool> Ends(Exception fault)
        {
            doc.PageStarted = p => { if (p == bad) throw fault; };
            try { await doc.Heights(null, default); return false; }
            catch (Exception e) { return e == fault || e is AggregateException a && a.Flatten().InnerExceptions.Contains(fault); }
        }
        test("Together: any other fault on a page still ends the reading and is reported", await Ends(new InvalidOperationException("fault")) && await Ends(new OperationCanceledException()));
    }

    public static void Run(Action<string, bool> test)
    {
        void Is(string label, string got, string expected) => test($"Together: {label}: {expected}{(got == expected ? "" : " but got " + got)}", got == expected);
        Trace wall = ReliabilityChecks.Room(false), ceiling = ReliabilityChecks.Room();
        HeightProposal For(Trace t, IReadOnlyList<HeightNote> notes) => HeightResolver.Propose(t, [ceiling, wall], notes, _ => null);
        TextPiece[] Over(string name, string high = "109'-0\"") => [P(name, 300, 260), P(high, 300, 265), P("MAIN FLOOR", 300, 340), P("100'-0\"", 300, 345)];
        string Told(Trace t, IReadOnlyList<HeightNote> notes) => For(t, notes) is var p ? $"{p.Status} {p.Feet?.ToString("0.##", CultureInfo.InvariantCulture)}".Trim() : "";

        // A height worked out between two lines is of the ceiling its upper line names.
        foreach (var (name, high, over, under) in new[]
        {
            ("U/S CEILING", "Ceiling 9", "Low confidence 9", "Low confidence 9"),
            ("U/S GWB CEILING", "Ceiling 9", "Low confidence 9", "Low confidence 9"),
            ("U/S ACT CEILING", "Acoustic 9", "Missing", "Missing"),
            ("U/S T-BAR CEILING", "Acoustic 9", "Missing", "Missing"),
            ("U/S SUSPENDED CEILING", "Acoustic 9", "Missing", "Missing"),
            ("U/S CONC. CEILING", "Ceiling 9, concrete, not drywall", "Low confidence 9", "Low confidence 9")
        })
        {
            var notes = All(Over(name));
            Is($"{name} 109'-0\" over MAIN FLOOR 100'-0\"", string.Join("; ", notes.Where(n => !n.Datum).Select(Name)), high);
            Is($"{name} 109'-0\", offered for the ceiling and the wall", Told(ceiling, notes) + " | " + Told(wall, notes), over + " | " + under);
            var measured = Blueprint.PageHeights(1, [.. Over(name), P("9'-0\"", 330, 302)], "").Where(n => !n.Datum && n.Feet == 9).Select(Name);
            Is($"a dimension from MAIN FLOOR to {name}", string.Join("; ", measured), high);
            VerticalDimension line = new(1, 330, 260, 340, 9, "9'-0\"", new(330, 300), "ticks", 0, 8.9) { TopLabel = "Ceiling: " + name, BottomLabel = "Floor: MAIN FLOOR", Kind = DimensionKind.FloorToCeiling, Scale = "Consistent" };
            Is($"a dimension line from MAIN FLOOR to {name}", string.Join("; ", Dimensions.Notes(1, "", [line]).Select(Name)), high);
        }

        foreach (var name in new[] { "U/S CONC. SLAB", "U/S STEEL DECK" })
            Is($"{name} over MAIN FLOOR is no ceiling of concrete or metal", string.Join("; ", All(Over(name)).Where(n => !n.Datum).Select(Name)), "Structure AFF 9");

        // Said once, and why it is not certain.
        var level = All(Over("U/S CEILING"));
        test("Together: an elevation whose height is offered is not also listed as not used", For(ceiling, level) is var c && !c.Explanation.Contains("Not used", StringComparison.Ordinal)
            && c.Explanation.Contains("Worked out from two elevations on the drawing: check that both are measured from the same level.", StringComparison.Ordinal));
        test("Together: an elevation with no floor under it is still listed as not used", For(ceiling, All(P("U/S CEILING", 300, 260), P("109'-0\"", 300, 265))).Explanation.Contains("Not used: U/S CEILING 109'-0\" (an elevation from the project datum", StringComparison.Ordinal));
        string soffit = For(ceiling, All(Over("U/S SOFFIT"))).Explanation;
        test("Together: a soffit's elevation gives one sentence, with its height above the floor", soffit.Contains("Bulkhead at 9 ft (U/S SOFFIT 109'-0\" minus MAIN FLOOR 100'-0\"). Trace it separately.", StringComparison.Ordinal) && !soffit.Contains("Bulkhead noted", StringComparison.Ordinal));
        var printed = Vertical.Read(1, "CLG 9'-0\"").Select(n => n with { At = new(320, 320) }).ToArray();
        test("Together: a printed height beside the worked out one starts ticked", For(ceiling, [.. level, .. printed]) is { Status: HeightStatus.Medium or HeightStatus.High, Feet: 9 } both && !both.Explanation.Contains("Worked out", StringComparison.Ordinal));

        // On a busy computer a text search can stand still for a while. That must not end the reading of the whole drawing set.
        const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        var searches = new[] { typeof(Vertical).Assembly, typeof(Blueprint).Assembly }.SelectMany(a => a.GetTypes()).Where(t => !t.ContainsGenericParameters)
            .SelectMany(t => t.GetFields(any)).Where(f => f.FieldType == typeof(System.Text.RegularExpressions.Regex))
            .Select(f => (Name: $"{f.DeclaringType!.Name}.{f.Name}", Limit: ((System.Text.RegularExpressions.Regex?)f.GetValue(null))?.MatchTimeout ?? TimeSpan.Zero)).ToList();
        string hasty = string.Join(", ", searches.Where(x => x.Limit != System.Text.RegularExpressions.Regex.InfiniteMatchTimeout && x.Limit < TimeSpan.FromSeconds(10)).Select(x => x.Name));
        test($"Together: none of the {searches.Count} text searches gives up within ten seconds{(hasty == "" ? "" : ": " + hasty)}", searches.Count > 100 && hasty == "");

        // Metres with three decimals: elevations, and a height only as the difference of two in a clearly metric set.
        TextPiece[] decimals = [P("U/S CEILING", 300, 260), P("24.866", 300, 265), P("LEVEL 2", 300, 300), P("22.000", 300, 305)];
        string metric = string.Concat(Enumerable.Repeat("\n2400 MM", 30)), imperial = string.Concat(Enumerable.Repeat("\n10'-6\"", 30));
        string Metres(string set, params TextPiece[] pieces) => For(ceiling, Within(set, pieces)) is var p ? $"{p.Status} {p.Feet?.ToString("0.###", CultureInfo.InvariantCulture)} | {p.Explanation.Split(". ", 3)[^1]}" : "";
        Is("24.866 over 22.000 in a metric set", Metres(metric, decimals), "Low confidence 9.403 | Worked out from two elevations on the drawing: check that both are measured from the same level.");
        foreach (var set in new[] { imperial, "" })
            Is($"24.866 over 22.000 in {(set == "" ? "a set of no clear system" : "an imperial set")}", Metres(set, decimals), "Missing  | Not used: U/S CEILING 24.866 minus LEVEL 2 22.000 (unit not printed and the drawing set does not settle it).");
        Is("T/O PLATE 2.743 in a metric set", Metres(metric, P("T/O PLATE 2.743", 300, 260)), "Missing  | Not used: T/O PLATE 2.743 (a bare number with three decimals, taken as an elevation in metres).");

        // The Heights window rates and explains the same notes the same way.
        HeightNote worked = level.Single(n => !n.Datum), unfinished = new(1, "Ceiling", 9, "ceiling plan tag 9'-0\"", "") { At = new(310, 310), Finish = CeilingNotes.NotKnown };
        HeightNote byOcr = printed[0] with { At = new(330, 330), Method = OcrText.Method };
        string Both(params HeightNote[] notes) => For(ceiling, notes) is var auto && PickedNotes.Read(true, notes) is var pick && auto.Status == pick.Status && auto.Feet == pick.Feet ? $"{pick.Status}{pick.Message[pick.Status.Length..]} | {auto.Explanation.Split(". ", 2)[^1]}" : $"{auto.Status} but {pick.Status}";
        Is("a worked out height", Both(worked), "Low confidence • worked out from two elevations: check that both are measured from the same level | Worked out from two elevations on the drawing: check that both are measured from the same level.");
        Is("a ceiling of unknown finish", Both(unfinished), "Low confidence • the drawing does not say that this ceiling is drywall | The app does not know what this ceiling is made of. It may be acoustic tile, not drywall: check the drawing before you use this height.");
        Is("both of them", Both(worked, unfinished), "Low confidence • none of these notes is certain by itself: check the drawing | Part of this was worked out from two elevations, and the rest is not certain either: check the drawing before you use this height.");
        Is("an OCR reading and a ceiling of unknown finish", Both(byOcr, unfinished), "Low confidence • none of these notes is certain by itself: check the drawing | Part of this was read by OCR from a scanned page, and the rest does not say that the ceiling is drywall: check the drawing before you use this height.");
        test("Together: the row of a worked out height says Two elevations, not Direct note", For(ceiling, level).Method == "Two elevations" && For(ceiling, printed).Method == "Direct note" && For(ceiling, [worked, printed[0]]).Method == "Direct note");
        Is("a printed height and an uncertain one", Both(printed[0], unfinished), "Medium confidence | inside the room.");
        test("Together: a worked out height says so in the list of notes", worked.ToString().Contains(" • worked out from two elevations • U/S CEILING 109'-0\" minus MAIN FLOOR 100'-0\"", StringComparison.Ordinal));

        // A height worked out from two readings is no better than either of them.
        List<HeightNote> Scanned(string high, string low)
        {
            TextPiece[] lines = [P(high, 300, 250), P(low, 300, 340)];
            var c = new HeightCollector(); c.Merge(HeightCollector.Read(1, [.. lines], string.Join("\n", lines.Select(l => l.Text)), OcrText.Method));
            return c.Finish().Notes;
        }
        string How(string high, string low) => string.Join("; ", Scanned(high, low).Where(n => !n.Datum && n.Surface == "Ceiling").Select(n => $"{n.Feet:0.##} by {n.Method}"));
        Is("two elevations read by OCR", How("U/S CEILING 109'-0\"", "MAIN FLOOR 100'-0\""), "9 by " + OcrText.Method);
        Is("a floor that is only an OCR suggestion", How("U/S CEILING 109'-0\"", "MAIN FLOOR 100-0\""), "9 by " + OcrText.Suggested);
        Is("a ceiling that is only an OCR suggestion", How("U/S CEILING EL. 109-0\"", "MAIN FLOOR EL. 100'-0\""), "9 by " + OcrText.Suggested);
        // A level's name over its value are two scanned lines: a suggestion names what was read in each line that was corrected.
        string Offered(params TextPiece[] lines)
        {
            var c = new HeightCollector(); c.Merge(HeightCollector.Read(1, [.. lines], string.Join("\n", lines.Select(l => l.Text)), OcrText.Method));
            return string.Join("; ", c.Finish().Notes.Where(n => n.Method == OcrText.Suggested).OrderBy(n => n.At!.Value.X).Select(n => n.Line));
        }
        Is("a level whose name and value were both corrected", Offered(P("EL 100-0\"", 300, 345), P("TIO MAIN FLOOR", 300, 340)), "T/O MAIN FLOOR EL 100'-0\" [OCR read \"TIO MAIN FLOOR\" and \"EL 100-0\"\"; datum label, missing foot mark]");
        Is("a level whose value was corrected", Offered(P("MAIN FLOOR", 300, 340), P("EL 100-0\"", 300, 345)), "MAIN FLOOR EL 100'-0\" [OCR read \"EL 100-0\"\"; missing foot mark]");
        Is("a level whose name was corrected, with its value misread elsewhere on the sheet", Offered(P("IJ/S OF TRUSS", 300, 340), P("EL 115'-2\"", 300, 345), P("EL 115-2\"", 600, 100)),
            "U/S OF TRUSS EL 115'-2\" [OCR read \"IJ/S OF TRUSS\"; datum label]; EL 115'-2\" [OCR read \"EL 115-2\"\"; missing foot mark]");
        Is("a level read as one line beside another line with its name", Offered(P("TIO MAIN FLOOR EL 100-0\"", 300, 340), P("TIO MAIN FLOOR", 300, 330)), "T/O MAIN FLOOR EL 100'-0\" [OCR read \"TIO MAIN FLOOR EL 100-0\"\"; datum label, missing foot mark]");
        Is("two levels side by side", Offered(P("EL 100-0'", 322, 345), P("EL 100-0\"", 300, 345)), "EL 100'-0\" [OCR read \"EL 100-0\"\"; missing foot mark]; EL 100'-0\" [OCR read \"EL 100-0'\"; missing foot mark]");
        Correction Rule(string kind, HeightNote n, decimal? feet = null) => new(kind, n.Line, n.Page, n.At, feet, null, "misread", DateTimeOffset.UnixEpoch);
        string After(params Correction[] rules) => string.Join("; ", Corrections.Apply(level, rules).Notes.Where(n => !n.Datum).Select(n => $"{n.Surface} {n.Feet:0.##}"));
        HeightNote high109 = level.Single(n => n.Datum && n.Feet == 109), low100 = level.Single(n => n.Datum && n.Feet == 100), nine = level.Single(n => !n.Datum);
        Is("a worked out height with no correction", After(), "Ceiling 9");
        Is("the same with a rule for another reading", After(Rule(Corrections.Ignore, high109 with { Line = "U/S CEILING 119'-0\"" })), "Ceiling 9");
        Is("the same after its ceiling elevation is ignored", After(Rule(Corrections.Ignore, high109)), "");
        Is("the same after its floor elevation is ignored", After(Rule(Corrections.Ignore, low100)), "");
        Is("the same after its ceiling elevation is given the right height", After(Rule(Corrections.Value, high109, 8.5m)), "Ceiling datum 8.5");
        test("Together: a worked out height that the contractor corrected is the contractor's", HeightResolver.Propose(ceiling, [ceiling], Corrections.Apply(level, [Rule(Corrections.Value, nine, 8.75m)]).Notes, _ => null) is { Status: HeightStatus.Medium, Feet: 8.75m } own && !own.Explanation.Contains("Worked out", StringComparison.Ordinal));

        // SUSPENDED alone does not say tile.
        HeightNote[] In(string text) => Vertical.Read(1, text).Select(n => n with { At = new(300, 300) }).ToArray();
        const string Unsaid = "The note does not say whether it is acoustic tile or drywall, so its height is not used: check the drawing.";
        foreach (var (text, unsaid) in new[] { ("SUSPENDED CEILING 9'-0\"", true), ("SUSP. CLG", true), ("SUSPENDED ACOUSTIC CEILING 9'-0\"", false), ("SUSPENDED T-BAR CEILING 9'-0\"", false), ("ACT CEILING 9'-0\"", false) })
            test($"Together: {text}: {(unsaid ? "drywall or tile is not known" : "not drywall")}", For(ceiling, In(text)) is { Status: HeightStatus.Missing } p
                && p.Explanation.Contains(Unsaid, StringComparison.Ordinal) == unsaid && p.Explanation.Contains("Not drywall", StringComparison.Ordinal) != unsaid);
        test("Together: a tag whose legend says suspended tile is not drywall", !CeilingNotes.OnlySuspended(new(1, "Acoustic", 9, "C2 9'-0\"", "") { Tag = "C2", Legend = "SUSPENDED ACOUSTIC TILE" })
            && CeilingNotes.OnlySuspended(new(1, "Acoustic", 9, "C2 9'-0\"", "") { Tag = "C2", Legend = "SUSPENDED CEILING" }));
        // What the contractor said about a tag settles it, also when the note itself says SUSPENDED.
        foreach (var line in new[] { "C7 9'-0\"", "C7 SUSP. CLG 9'-0\"" })
            test($"Together: a tag that the contractor set to acoustic tile is not drywall: {line}", For(ceiling, Corrections.Apply([new HeightNote(1, "Ceiling", 9, line, "") { At = new(300, 300), Tag = "C7" }],
                [new(Corrections.Tag, "C7", null, null, null, "Acoustic", "asked the architect", DateTimeOffset.UnixEpoch)]).Notes) is { Status: HeightStatus.Missing } told
                && told.Explanation.Contains("Not drywall", StringComparison.Ordinal) && !told.Explanation.Contains(Unsaid, StringComparison.Ordinal));
        test("Together: an acoustic tag without the word SUSPENDED leaves nothing open", !CeilingNotes.OnlySuspended(new(1, "Acoustic", 9, "AP-1 9'-0\"", "")));
        Is("EDGE OF names no room", string.Join("; ", Vertical.Read(1, "EDGE OF BULKHEAD 8'-0\" AFF").Select(n => $"{n.Surface} {n.Feet:0.##} in {n.Room ?? "no room"}")), "Bulkhead 8 in no room");

        // The Heights window takes the same notes as Auto heights.
        string Pick(bool forCeiling, params string[] texts) => PickedNotes.Read(forCeiling, texts.SelectMany(t => Vertical.Read(1, t)).ToArray()) is var p ? $"{p.Status} {p.Feet?.ToString("0.##", CultureInfo.InvariantCulture)}".Trim() + (p.Feet == null ? ": " + p.Message : "") : "";
        Is("picking U/S CEILING 9'-0\" AFF for a ceiling", Pick(true, "U/S CEILING 9'-0\" AFF"), "Medium confidence 9");
        Is("picking T/O WALL 9'-0\" AFF for a wall", Pick(false, "T/O WALL 9'-0\" AFF"), "Medium confidence 9");
        Is("picking a ceiling for a wall", Pick(false, "CLG 9'-0\""), "Medium confidence: Only wall heights, or one top of wall and one floor or level note, can be picked for a wall. Enter any other height by hand.");
        HeightNote Mark(string name, string value, int page = 1) => Vertical.Read(page, [P(name, 300, 300), P(value, 300, 305)], "").First();
        string Between(HeightNote top, HeightNote floor) => PickedNotes.Read(false, [top, floor]) is var p ? p.Feet is decimal f ? $"{p.Status} {f:0.##}" : p.Message : "";
        const string Differ = "Not used: the two notes must be on the same sheet and in the same unit system, with the top of wall above the floor. Enter the height by hand.";
        foreach (var floor in new[] { "T/O SLAB", "MAIN FLOOR", "LEVEL 1" }) Is($"picking T/O WALL 112'-0\" and {floor} 100'-0\" for a wall", Between(Mark("T/O WALL", "112'-0\""), Mark(floor, "100'-0\"")), "Low confidence 12");
        Is("the same lettered in one line with EL.", Between(Vertical.Read(1, "T/O WALL EL. 112'-0\"").First(), Vertical.Read(1, "T/O SLAB EL. 100'-0\"").First()), "Low confidence 12");
        var metres = All(P("T/O WALL", 300, 300), P("103.050", 300, 305), P("T/O SLAB", 300, 360), P("100.000", 300, 365));
        Is("T/O WALL 103.050 and T/O SLAB 100.000, 3.050 m apart", Between(metres.First(n => n.Surface == "Top"), metres.First(n => n.Surface is "Floor" or "Level")), "Low confidence 10.01");
        Is("the same on two sheets", Between(Mark("T/O WALL", "112'-0\""), Mark("T/O SLAB", "100'-0\"", 2)), Differ);
        Is("the same in feet and in millimetres", Between(Mark("T/O WALL", "112'-0\""), Mark("T/O SLAB", "100000")), Differ);
        Is("the level above the wall", Between(Mark("T/O WALL", "100'-0\""), Mark("T/O SLAB", "112'-0\"")), Differ);

        // A label and its value are lettered the same way: the fixture tag CH beside a dimension turned up the page is no ceiling height.
        TextPiece Up(string text, double x, double y) => new(text, new(x, y), 3) { W = 3, H = text.Length * 1.6 };
        string Heights(params TextPiece[] pieces) => string.Join("; ", Within(string.Concat(Enumerable.Range(0, 30).Select(i => $"\n{2400 + i} MM 1:100")), pieces).Select(Name));
        Is("CH with 3880 turned up the page beside it", Heights(P("CH", 300, 300) with { W = 5 }, Up("3880", 295, 302)), "");
        Is("CH with 3880 lettered like it", Heights(P("CH", 300, 300), P("3880", 300, 305)), "Ceiling 12.73");
        Is("CH turned up the page beside 3880", Heights(Up("C.H.", 295, 302), P("3880", 300, 300)), "");
        Is("both turned up the page", Heights(Up("C.H.", 300, 300), Up("3880", 305, 300)), "Ceiling 12.73");

        // One printed height in a room whose ceiling is not one height starts unticked, and the row says why.
        string Beside(string note, bool lid = true) => For(lid ? ceiling : wall, All(P(lid ? "C.H. 9'-0\"" : "WALL HT 9'-0\"", 300, 260), P(note, 300, 340))) is var row ? $"{row.Status} {row.Feet:0.##}{(row.Explanation.Contains(note, StringComparison.Ordinal) || row.Explanation.Contains("Open to above", StringComparison.Ordinal) ? ", said" : "")}" : "";
        foreach (var note in new[] { "C.H. VARIES", "CEILING HEIGHT VARIES", "VAULTED CEILING", "OPEN TO ABOVE" }) Is($"C.H. 9'-0\" beside {note}", Beside(note), "Low confidence 9, said");
        Is("C.H. 9'-0\" beside VARIES alone", Beside("VARIES"), "Medium confidence 9");
        Is("C.H. 9'-0\" beside 6:12 VAULTED CLG, whose slope is used", Beside("6:12 VAULTED CLG"), "Medium confidence 9");
        Is("WALL HT 9'-0\" beside OPEN TO ABOVE", Beside("OPEN TO ABOVE", false), "Low confidence 9, said");
        Is("WALL HT 9'-0\" beside C.H. VARIES", Beside("C.H. VARIES", false), "Medium confidence 9, said");

        // What a ceiling is made of can stand on the line over it.
        foreach (var (over, height) in new[] { ("SUSPENDED ACOUSTIC", "Acoustic 9"), ("WOOD", "Ceiling 9, wood, not drywall"), ("NEW GWB", "Ceiling 9"), ("WOOD SHOP", "Ceiling 9"), ("LOBBY", "Ceiling 9") })
            Is($"{over} over CEILING AT 9'-0\" AFF", string.Join("; ", All(P(over, 300, 300), P("CEILING AT 9'-0\" AFF", 300, 304.5)).Where(n => n.Feet == 9).Select(Name)), height);
        Is("SUSPENDED ACOUSTIC far over it", string.Join("; ", All(P("SUSPENDED ACOUSTIC", 300, 290), P("CEILING AT 9'-0\" AFF", 300, 304.5)).Where(n => n.Feet == 9).Select(Name)), "Ceiling 9");

        // A ceiling plan tag with an arrow to a beam or a bulkhead: the same in Auto heights, in Heights and in Floor heights.
        string Tagged(params Seg[] drawn)
        {
            var note = CeilingTags.Read(1, "", [P("REFLECTED CEILING PLAN", 500, 700) with { Size = 9 }, P("CORRIDOR", 100, 600), P("GWB", 300, 300), P("9'-0\"", 300, 304.5)], [], () => drawn).Single();
            var row = For(ceiling, [note]); var pick = PickedNotes.Read(true, [note]);
            return $"{row.Status}, {pick.Status}{(row.Explanation.Contains("A line with an arrow or a dot runs from this note to another place", StringComparison.Ordinal) ? ", row" : "")}{(pick.Message.Contains("a line with an arrow or a dot runs from the note to another place", StringComparison.Ordinal) ? ", Heights" : "")}{(FloorHeights.Found([note]).Single().Contains("a line with an arrow or a dot runs from it to another place", StringComparison.Ordinal) ? ", Floor heights" : "")}";
        }
        // An arrow as programs draw it: a line, and a filled triangle whose short side stands on the end of the line.
        Seg[] Arrowhead(Pt from, Pt end)
        {
            double run = from.Distance(end), x = (end.X - from.X) / run, y = (end.Y - from.Y) / run;
            Pt tip = new(end.X + 3.5 * x, end.Y + 3.5 * y), one = new(end.X + .6 * y, end.Y - .6 * x), two = new(end.X - .6 * y, end.Y + .6 * x);
            return [new(from, end), new(one, tip, true), new(tip, two, true), new(two, one, true)];
        }
        const string Sure = "Medium confidence, Medium confidence", Arrow = "Low confidence, Low confidence, row, Heights, Floor heights";
        Is("a line from the tag with one bend to an arrowhead", Tagged([.. Arrowhead(new(286, 302), new(280.7, 319.5)), new(new(286, 302), new(291, 302))]), Arrow);
        Is("a straight line from the tag to an arrowhead", Tagged(Arrowhead(new(292.5, 308.8), new(280.7, 319.5))), Arrow);
        Is("the same line without an arrowhead", Tagged(new(new(280.7, 319.5), new(286, 302)), new(new(286, 302), new(291, 302))), Sure);
        Is("an arrowhead of two sides that the filling closes", Tagged([.. Arrowhead(new(292.5, 308.8), new(280.7, 319.5)).Where((_, i) => i != 2)]), Arrow);
        Is("a line from the end of a wide ring around the tag", Tagged(Arrowhead(new(312.5, 302), new(330, 302))), Arrow);
        Is("a bend close to the tag", Tagged([.. Arrowhead(new(306.4, 302), new(306.4, 330)), new(new(305, 302), new(306.4, 302))]), Arrow);
        // A line that ends in a round dot, as the reader of the linework gives it (Linework.Dots): one slanted filled stroke across its end.
        Seg Dot(double x, double y) => new(new(x - .7, y + .7), new(x + .7, y - .7), true);
        Is("a level line from the tag to a dot", Tagged(new(new(305, 302), new(330, 302)), Dot(330, 302)), Arrow);
        Is("a line from the tag with one bend to a dot", Tagged(new(new(305, 302), new(310, 302)), new(new(310, 302), new(310, 330)), Dot(310, 330)), Arrow);
        Is("a line of the ceiling grid that ends at the starting point of the grid, a circle with two filled quarters", Tagged(new(new(305, 302), new(330, 302)), Dot(330, 302), new(new(330, 302), new(330, 301.3), true), new(new(329.3, 302), new(330, 302), true),
            new(new(330, 302), new(330, 302.7), true), new(new(330.7, 302), new(330, 302), true)), Sure);
        Is("the same line with a dot in its middle only", Tagged(new(new(305, 302), new(330, 302)), Dot(318, 302)), Sure);
        Is("the same line that ends at a filled square", Tagged(new(new(305, 302), new(330, 302)), Dot(330, 302), new(new(330.7, 301.3), new(330.7, 302.7), true)), Sure);
        Is("the same line that ends at the middle of the side of a larger filled square", Tagged(new(new(305, 302), new(330, 302)), new(new(330, 300), new(334, 300), true), new(new(334, 300), new(334, 304), true),
            new(new(334, 304), new(330, 304), true), new(new(330, 304), new(330, 300), true)), Sure);
        Is("the same line that runs into a narrow filled bar", Tagged(new(new(305, 302), new(330, 302)), new(new(330, 301.8), new(333.6, 301.8), true), new(new(333.6, 301.8), new(333.6, 302.5), true),
            new(new(333.6, 302.5), new(330, 302.5), true), new(new(330, 302.5), new(330, 301.8), true)), Sure);
        Is("an arrow of another note that passes by", Tagged(Arrowhead(new(250, 280), new(280.7, 319.5))), Sure);
        Is("an arrow line that crosses the sheet and only starts near the tag", Tagged(Arrowhead(new(291, 303), new(120, 330))), Sure);
        Is("an arrow beside the tag whose line does not lead to it", Tagged(Arrowhead(new(290, 302), new(290, 340))), Sure);
        Is("an arrow that points at the tag", Tagged([.. Arrowhead(new(260, 330), new(288, 302)), new(new(309, 302), new(291, 302))]), Sure);
        // The dots of a drywall ceiling are filled triangles about as wide as they are long, lying any way, and a line ends among them.
        Is("a line that ends at a dot of the ceiling", Tagged(new(new(292.5, 308.8), new(280.7, 319.5)), new(new(281.44, 320.31), new(279.22, 320.84), true), new(new(279.22, 320.84), new(279.96, 318.69), true), new(new(279.96, 318.69), new(281.44, 320.31), true)), Sure);
        Is("a line that ends at a narrow dot lying across it", Tagged(new(new(292.5, 308.8), new(280.7, 319.5)), new(new(280.26, 319.90), new(278.35, 316.91), true), new(new(278.35, 316.91), new(281.14, 319.10), true), new(new(281.14, 319.10), new(280.26, 319.90), true)), Sure);
        Is("an arrow within the tag itself", Tagged(Arrowhead(new(290, 302), new(302, 302))), Sure);

        // GWB 9'-0" is printed in two rooms. When the one a height came from is ignored or corrected, the other does not keep that height.
        HeightNote[] twice = [new(1, "Ceiling", 9, "GWB 9'-0\"", "") { At = new(300, 260) }, new(1, "Ceiling", 9, "GWB 9'-0\"", "") { At = new(600, 600) }];
        var taken = ceiling with { CeilingLevel = 9, HeightSource = "Direct note", HeightStatus = HeightStatus.Medium, HeightEvidence = HeightResolver.Evidence(null, "Direct note", HeightStatus.Medium, [twice[0]]) };
        string Still(HeightNote[] raw, params Correction[] made) => PickedNotes.Unsupported(taken, Corrections.Apply(raw, made).Notes, raw) ? "lost" : "kept";
        Correction Made(string kind, decimal? feet) => new(kind, "GWB 9'-0\"", 1, new(300, 260), feet, null, "checked", DateTimeOffset.UnixEpoch);
        Is("a height whose note is still there", Still(twice), "kept");
        Is("a height whose note was ignored, with the same tag in another room", Still(twice, Made(Corrections.Ignore, null)), "lost");
        Is("a height whose note was corrected, with the same tag in another room", Still(twice, Made(Corrections.Value, 8.5m)), "lost");
        Is("a height whose note moved on the page", Still([twice[0] with { At = new(320, 260) }, twice[1]]), "kept");

        // Two notes that are uncertain for different reasons do not make one another certain, and the row says so.
        HeightNote[] unsure = [new(1, "Ceiling", 9, "GWB 9'-0\"", "") { At = new(300, 260), Pointed = true }, new(1, "Ceiling", 9, "9'-0\"", "") { At = new(300, 340), Finish = CeilingNotes.NotKnown }];
        test("Together: a tag with an arrow and a height with no finish are Low, and both windows say that neither is certain", For(ceiling, unsure) is { Status: HeightStatus.Low } two && two.Explanation.Contains("None of these notes is certain by itself: check the drawing", StringComparison.Ordinal)
            && PickedNotes.Read(true, unsure) is { Status: HeightStatus.Low } hand && hand.Message.Contains("none of these notes is certain by itself: check the drawing", StringComparison.Ordinal));

        // Floor heights: the list beside the boxes says what is not known to be drywall.
        test("Together: Floor heights names a finish that is not drywall or not known", FloorHeights.Found([new(1, "Ceiling", 9, "CONCRETE CEILING 9'-0\"", "") { Finish = "concrete, not drywall" }, new(1, "Ceiling", 9, "9'-0\"", "") { Finish = CeilingNotes.NotKnown }, new(1, "Ceiling", 9, "CLG 9'-0\"", "")])
            is { Length: 3 } listed && listed.Count(x => x.Contains("concrete, not drywall", StringComparison.Ordinal)) == 1 && listed.Count(x => x.EndsWith(" • " + CeilingNotes.NotKnown, StringComparison.Ordinal)) == 1);

        test("Together: Floor heights says as well that a ceiling is low, and that a height was worked out from two elevations", FloorHeights.Found([new(1, "Ceiling", 7, "CLG 7'-0\"", ""), new(1, "Ceiling", 8, "CLG 8'-0\"", ""), .. level]) is [var strip, var eight, var apart]
            && strip.EndsWith(" • this is low for the ceiling of a whole room and may be only a bulkhead or a lowered strip: check the drawing", StringComparison.Ordinal) && eight.EndsWith("\"CLG 8'-0\"\"", StringComparison.Ordinal) && apart.EndsWith(" • worked out from two elevations, check that both are measured from the same level", StringComparison.Ordinal));

        // The height at the ridge can be corrected to the height the contractor wants, and a rule saved before 0.2.3.8 for the first of its two lines still counts.
        HeightNote ridge = new(1, "Ceiling", 9.58m, "CEILING HEIGHT = 9'-7\" UNDER RIDGE BEAM", "") { At = new(300, 260), Point = "the height under the ridge beam" };
        foreach (var line in new[] { ridge.Line, "CEILING HEIGHT = 9'-7\"" })
        {
            Correction flat = new(Corrections.Value, line, 1, new(300, 260), 8, null, "flat part", DateTimeOffset.UnixEpoch);
            var given = Corrections.Apply([ridge], [flat]).Notes;
            test($"Together: a corrected value for {line} is used in both windows", For(ceiling, [.. given]) is { Feet: 8, Status: HeightStatus.Medium } && PickedNotes.Read(true, given).Feet == 8);
            test($"Together: ... and only there ({line})", !Corrections.Matches(flat, ridge with { At = new(500, 260) }) && (line == ridge.Line || !Corrections.Matches(flat, ridge with { Point = null })));
        }

        Correction Given(string line, decimal feet) => new(Corrections.Value, line, 1, new(300, 260), feet, null, "measured", DateTimeOffset.UnixEpoch);
        test("Together: a rule for the whole note is used before an older one for its first line only", Corrections.Apply([ridge], [Given("CEILING HEIGHT = 9'-7\"", 8), Given(ridge.Line, 9)]) is { Notes: [{ Feet: 9 }], Log: [var older, var newer] }
            && older.Contains(" 0 readings ", StringComparison.Ordinal) && newer.Contains(" 1 reading ", StringComparison.Ordinal) && Corrections.Apply([ridge], [Given("CEILING HEIGHT = 9'-7\"", 8)]).Notes is [{ Feet: 8 }]);

        // A height given for a ceiling's elevation is of the ceiling that its words name.
        foreach (var (line, surface, status) in new[] { ("U/S ACOUSTIC PANEL CEILING 103.050", "Acoustic", HeightStatus.Missing), ("U/S CONC. CEILING 103.050", "Ceiling", HeightStatus.Low), ("U/S GWB CEILING 103.050", "Ceiling datum", HeightStatus.Medium) })
        {
            HeightNote up = new(1, "Ceiling datum", 338.09m, line, "") { At = new(300, 260), Datum = true };
            var given = Corrections.Apply([up], [new(Corrections.Value, line, 1, new(300, 260), 10, null, "measured", DateTimeOffset.UnixEpoch)]).Notes;
            var row = For(ceiling, [.. given]);
            test($"Together: a corrected value for {line} is of that ceiling: {given[0].Surface}, {row.Status}", given[0].Surface == surface && row.Status == status && PickedNotes.Read(true, given).Feet == (surface == "Acoustic" ? null : 10m));
        }

        // 2700 mm is 8.858267... ft with 28 digits. The walls, ceilings and bulkhead sides of a job are added in two
        // orders, and the last digit can then differ. Such a job must open, save and take a floor height like any other.
        int stopped = 0;
        for (int i = 1; i <= 100; i++)
        {
            Pt[] box = [new(0, 0), new(100 + 3.7 * i, 0), new(100 + 3.7 * i, 90 + 2.3 * i), new(0, 90 + 2.3 * i)];
            var lid = new Trace(Guid.NewGuid(), 1, true, box, 0, 1, []);
            var room = new Project { Name = "Metric", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, new(new(0, 0), new(100, 0), 10))
                .Add(new(Guid.NewGuid(), 1, false, [.. box, box[0]], 8, 1, []) { ScannedRoom = "1 A" }).Add(lid)
                .Add(CeilingTools.Drop(lid, 0, Vertical.Dimension("400 mm"))).Add(new(Guid.NewGuid(), 1, false, [new(20, 20), new(20, 60 + i)], 8, 2, []) { ScannedRoom = "2 B" });
            try { if (FloorHeights.Plan(room, [FloorHeights.Read(1, "2700 mm", "2700 mm")], false, false).Save().Calculate() is not { Area.Installed: > 0 }) stopped++; }
            catch (ArgumentException) { stopped++; }
        }
        test("Together: 100 jobs take a floor height of 2700 mm, whatever the last digit of their areas", stopped == 0);

        // A full-height opening made with 8.858 ft and 2700 mm typed later look the same with three decimals.
        var tight = new Project { Name = "Tight", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, new(new(0, 0), new(100, 0), 10))
            .Add(new(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 8.858m, 1, [new Opening(3, 8.858m, 1) { Shape = OpeningShape.FullHeight, Segment = 0 }]) { ScannedRoom = "1 A" });
        test("Together: two heights that differ by a hair are not both shown as 8.858 ft in the reason",
            FloorHeights.Plan(tight, [FloorHeights.Read(1, "2700 mm", "")], false, false).Text(1).Contains("its full-height opening is 8.858 ft tall, so it cannot be 8.858268 ft."));

        // The readiness item for scanned rooms names Floor heights: typing the same height there clears it.
        var scan = BuildingTakeoff.Apply(new Project { Name = "Scan", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, new(new(0, 0), new(100, 0), 10)),
            [new(1, "1 A", new Space([new(0, 0), new(100, 0), new(100, 100), new(0, 100)], 100, []), 9, 0, 0, [])]);
        ReadinessIssue[] Unchecked(Project p) => [.. Readiness.Issues(p).Where(i => i.Kind == Readiness.Unconfirmed)];
        test("Together: entering the height in Floor heights clears the readiness item that asks for it", Unchecked(scan) is [{ Message: var ask }] && ask.Contains("enter it in Floor heights")
            && Unchecked(FloorHeights.Plan(scan, [new(1, 9, null)], false, false).Save()).Length == 0);

        // The quotation and the customer PDF name the same extra items.
        var job = Documents.Sample(true) with { Company = "Co", Customer = "Client", Address = "1 Main St", Terms = new(LabourCost: .5m, Tax: 5, Method: Pricing.Markup) };
        // Without the job's own random number, which could hold the digits looked for below.
        string Html(JobCosts extras) => Revision.Create(job with { Extras = extras }, "Quotation", "Scope", "April", "Due", "Terms", "Review", 0).Html.Replace(job.Id.ToString("N"), "", StringComparison.Ordinal);
        const string None = "<h2>Additional supplies</h2><p>Excluded</p>";
        string plain = Html(new()), other = Html(new(Other: 250)), priced = Html(new() { Expenses = [new("Insulation", 90), new("Delivery", 0)] }), supplies = Html(new(Other: 250) { Supplies = [new("Compound", 400, 20)] });
        test("Together: a quotation with nothing else priced says other supplies are excluded", plain.Contains(None, StringComparison.Ordinal) && !plain.Contains("Additional scope included", StringComparison.Ordinal));
        test("Together: other job items in the price are named in the quotation, without the amount", other.Contains("<h2>Additional scope included</h2><p>Other job items</p>", StringComparison.Ordinal) && !other.Contains(None, StringComparison.Ordinal) && !other.Contains("250", StringComparison.Ordinal));
        test("Together: an expense with no cost is not said to be included in the quotation", priced.Contains("<h2>Additional scope included</h2><p>Insulation</p>", StringComparison.Ordinal) && !priced.Contains("Delivery", StringComparison.Ordinal) && !priced.Contains(None, StringComparison.Ordinal));
        test("Together: supplies are listed beside other items", supplies.Contains("<h2>Additional supplies</h2><p>Compound</p>", StringComparison.Ordinal) && supplies.Contains("<p>Other job items</p>", StringComparison.Ordinal));
    }
}
