using System.Text.Json;

namespace Drywall;

// Pick height: what is read at a clicked place, two marks, and what is saved (Engine/ClickedHeight.cs, Infrastructure/ClickPicture.cs).
public static class ClickedHeightChecks
{
    static string Json(object? x) => JsonSerializer.Serialize(x);
    static string Message(Action action) { try { action(); return ""; } catch (ArgumentException e) { return e.Message; } }

    // Lettering 3 units high, as wide as ordinary letters are, with its middle at x, y.
    static TextPiece Flat(string text, double x = 500, double y = 500, double size = 3) => new(text, new(x, y), size) { W = text.Length * size * .55, H = size };
    static TextPiece Up(string text, double x = 500, double y = 500, double size = 3) => new(text, new(x, y), size) { W = size, H = text.Length * size * .55 };
    static ClickedPrint Read(params TextPiece[] lines) => ClickedHeight.Read(lines, lines[0].At);
    // A click on one part of a line of text.
    static ClickedPrint On(string text, string part)
    {
        var line = Flat(text);
        return ClickedHeight.Read([line], new(line.At.X - line.W / 2 + (text.IndexOf(part, StringComparison.Ordinal) + part.Length / 2d) / text.Length * line.W, line.At.Y));
    }
    static bool Is(ClickedPrint read, decimal feet, string entry) => read.Kind == ClickKind.Height && Math.Abs(read.Height!.Value - feet) < .0005m && read.Choices[0].Entry == entry && Math.Abs(HeightPick.Read(entry) - feet) < .0005m;
    static bool Level(ClickedPrint read) => read is { Kind: ClickKind.Level, Height: null, Buttons.Count: 0, CanSubtract: true } && read.Said.Contains("so it was not filled in as a height. To get a height from it", StringComparison.Ordinal);

    public static async Task Run(Action<string, bool> test, Action<string, Action> reject, string folder)
    {
        void Check(string name, bool ok) => test("Pick height: " + name, ok);

        // ---- One print
        foreach (var (print, feet, entry) in new (string, decimal, string)[]
        {
            ("8'-1 1/8\"", 8 + 1.125m / 12, "8'-1 1/8\""), ("8' 1½\"", 8.125m, "8'-1 1/2\""), ("8'1\"", 8 + 1m / 12, "8'-1\""), ("9'", 9, "9'-0\""), ("8'-111/2\"", 8 + 11.5m / 12, "8'-11 1/2\""),
            ("96\"", 8, "96\""), ("96 1/2\"", 8 + 1m / 24, "96 1/2\""), ("2740 MM", 2740 / 304.8m, "2740 mm"), ("2,440mm", 2440 / 304.8m, "2440 mm"), ("2.44 m", 2.44m / .3048m, "2.44 m"), ("2,44 m", 2.44m / .3048m, "2.44 m"),
            ("8.5'", 8.5m, "8.5"), ("9 FT", 9, "9'-0\"")
        }) Check($"{print} is read as printed", Is(Read(Flat(print)), feet, entry) && !Read(Flat(print)).Said.Contains("No unit", StringComparison.Ordinal));
        Check("both units in one line are one height, in feet", Is(Read(Flat("8'-1\" [2.46M]")), 8 + 1m / 12, "8'-1\"") && Is(Read(Flat("2743 (9'-0\")")), 9, "9'-0\""));
        Check("both units under one another are one height, in feet", Is(ClickedHeight.Read([Flat("9'-0\"", 500, 498), Flat("[2.74M]", 500, 502)], new(500, 502)), 9, "9'-0\""));
        Check("two units that do not agree are a choice of both", Read(Flat("8'-1\" [2.90M]")) is { Kind: ClickKind.Choose, Height: null, Buttons.Count: 2 });
        Check("a number without a unit beside the feet that does not agree with them stays a number of its own", On("9'-0\" 1200", "1200") is var own && Is(own, 1200 / 304.8m, "1200 mm") && own.Buttons.Count == 2);
        Check("the inches lettered apart belong to the feet", Is(ClickedHeight.Read([Flat("8' ", 500), Flat("- 6\"", 504.6)], new(500, 500)), 8.5m, "8'-6\""));
        Check("a stacked fraction belongs to the inches", Is(ClickedHeight.Read([Flat("8'-1", 500, 500), Flat("1", 505, 499, 1.5), Flat("8", 505, 501.4, 1.5)], new(500, 500)), 8 + 1.125m / 12, "8'-1 1/8\""));
        var drawn = Up("6'-6 1 2\"", 500, 500);
        Check("a stacked fraction whose stroke is not in the text is not dropped", Is(Read(Flat("7'-1 1 2\"")), 7 + 1.5m / 12, "7'-1 1/2\"") && Is(Read(Flat("56'-0 15 16\"")), 56 + .9375m / 12, "56'-0 15/16\"")
            && new[] { -1, 0, 1 }.All(end => Is(ClickedHeight.Read([drawn], new(500, 500 + end * (drawn.H / 2 - .5))), 6.5m + .5m / 12, "6'-6 1/2\"")));
        Check("... and two figures that are no fraction of an inch make none", new[] { "7'-1 2 4\"", "7'-1 3 2\"", "7'-1 1 3\"", "7' 1 2\"" }.All(t => Read(Flat(t)).Choices.All(c => !c.Entry.Contains('/'))));
        Check("the top number of a fraction that runs into the inches is not read as inches", Is(Read(Flat("8'-03 4\"")), 8 + .75m / 12, "8'-0 3/4\"") && Is(Read(Flat("9'-03 4")), 9 + .75m / 12, "9'-0 3/4\"")
            && Is(Read(Flat("9'-83 4\"")), 9 + 8.75m / 12, "9'-8 3/4\"") && Is(Read(Flat("5'-1015 16\"")), 5 + 10.9375m / 12, "5'-10 15/16\"") && Is(Read(Flat("5'-113 4\" [1.82m]")), 5 + 11.75m / 12, "5'-11 3/4\"") && Is(Read(Flat("8'-03 4 [2.46m]")), 8 + .75m / 12, "8'-0 3/4\"") && Is(Read(Flat("7'-1 1 2")), 7 + 1.5m / 12, "7'-1 1/2\""));
        bool Part(string text) => Read(Flat(text)) is { Kind: ClickKind.Nothing, Choices.Count: 0 } none && none.Said.StartsWith("Only a part of the number could be read: ");
        Check("... with two possible readings, or with its top number missing, nothing is filled in", new[] { "8'-115 16\"", "8'-13 16\"", "8'-11 2\"", "4'-10 2", "9'-8 4", "8'-1 2\" [2.48m]", "7'-1 2 4\"", "CLG HT 9'-8 4\"" }.All(Part));
        Check("... and a number behind a complete height does not count", Is(Read(Flat("8'-0\" 4")), 8, "8'-0\"") && Is(Read(Flat("9'-6 2 LAYERS")), 9.5m, "9'-6\"") && Read(Flat("24'4 8'0")).Choices.Count == 2);
        Check("turned text with an inline fraction is one print", Is(ClickedHeight.Read([Up("8'-1", 500, 500), Up("1/8\"", 500, 493.5)], new(500, 500)), 8 + 1.125m / 12, "8'-1 1/8\""));
        TextPiece[] letters = [.. "2.74".Select((c, i) => new TextPiece(c.ToString(), new(c == '.' ? 501 : 500, 503 - 1.4 * i), c == '.' ? .4 : 2) { W = c == '.' ? .4 : 2, H = c == '.' ? .4 : 1.2 })];
        Check("figures lettered one by one up the sheet are one number", Is(ClickedHeight.Read(letters, letters[2].At), 2.74m / .3048m, "2.74 m"));
        TextPiece[] rows = [.. "2743".Select((c, i) => new TextPiece(c.ToString(), new(500, 500 + 3.2 * i), 2) { W = 1.2, H = 2 })];
        Check("a column of single figures is no number", ClickedHeight.Read(rows, rows[1].At).Choices.Count == 0);
        Check("a foot mark and a dash alone are only a part of a number", Read(Flat("8'-")) is { Kind: ClickKind.Nothing } half && half.Said.StartsWith("Only a part of the number could be read", StringComparison.Ordinal));
        Check("a fraction that could start at either figure is not guessed", Read(Flat("8'-111/16\"")).Choices.Count == 0);
        Check("a missing foot mark is said", Read(Flat("9-6\"")) is var lost && Is(lost, 9.5m, "9'-6\"") && lost.Said.Contains("foot mark is missing", StringComparison.Ordinal));

        Check("feet and inches written as words are one height and not the feet alone", Is(Read(Flat("8 FT. 6 IN.")), 8.5m, "8'-6\"") && Is(Read(Flat("8 FT 6 1/2 IN")), 8 + 6.5m / 12, "8'-6 1/2\"") && On("8 FT X 4 FT", "8 FT").Choices[0] is { Feet: 8, Entry: "8'-0\"" });
        Check("inches behind the feet without a dash or an inch mark are not dropped, and a word behind them makes them a count", Is(Read(Flat("8' 6")), 8.5m, "8'-6\"") && Is(On("14' 2 STUDS", "14'"), 14, "14'-0\""));
        Check("10-6 1/2\" is not shown as half an inch", Read(Flat("10-6 1/2\"")).Choices.Count == 0);

        Check("twelve inches or an improper fraction is no reading of feet and inches", new[] { "8'-12\"", "8'-1 9/8\"", "8'-1.5 1/2\"" }.All(t => Read(Flat(t)).Choices.Count == 0));
        var falling = Up("9'-0\" CLG HT");
        Check("text lettered down the sheet gives its number at the other end", Is(ClickedHeight.Read([falling], new(500, 500 - falling.H / 2 + 1)), 9, "9'-0\"") && Is(ClickedHeight.Read([falling], new(500, 500 + falling.H / 2 - 1)), 9, "9'-0\""));

        // ---- Numbers that are no height
        Check("a size is asked about wherever it is clicked, and never filled in", new[] { ("9'-0\" X 7'-0\"", "9'-0\""), ("3'-0\" x 6'-8\"", "6'-8\""), ("10'x12'", "10'"), ("3600 x 2400", "2400"), ("2'-0\"W x 7'-0\"H", "7'-0\"") }
            .All(t => On(t.Item1, t.Item2) is { Kind: ClickKind.Choose, Height: null, Buttons.Count: > 0, Said: "A size is printed there. Choose a number only if it is the height." }));
        Check("a spacing, a width or a length is said and not filled in, and can still be chosen", new[] { ("4'-0\" O.C.", "spacing"), ("48\" OC", "spacing"), ("1200 O/C", "spacing"), ("1200 C/C", "spacing"), ("7'-0\" WIDE", "width"), ("10'-0\" LG", "length"), ("1500 LONG", "length"), ("3'-6\" DEEP", "depth"), ("4'-0\" DIA.", "diameter") }
            .All(t => Read(Flat(t.Item1)) is { Kind: ClickKind.Other, Height: null, Buttons.Count: 1 } no && no.Said.EndsWith($" is printed as a {t.Item2}, so it was not filled in as a height.", StringComparison.Ordinal)));
        Check("... while the same number with a word for a height is filled in", new[] { "4'-0\" HIGH", "9'-0\" CLG", "9'-0\" CLEAR", "9'-0\" OCCUPIED" }.All(t => Read(Flat(t)).Height != null));
        Check("the inches of R4'-0\" are not taken alone", Read(Flat("R4'-0\"")).Choices.Count == 0);
        Check("a thickness in inches is no level", Read(Flat("5 1/2\" SLAB")) is { Kind: ClickKind.Other } thick && thick.Said.Contains("is less than 3 ft", StringComparison.Ordinal) && Level(Read(Flat("9'-0\" SLAB"))));
        const string Numbered = "No unit is printed at 2104, and it may be the number of a room, a door or a detail. Choose it only if it is a height in millimetres.";
        bool Asked(params TextPiece[] sheet) => Read(sheet) is { Kind: ClickKind.Choose, Height: null, Buttons: [{ Entry: "2104 mm" }] } ask && ask.Said == Numbered;
        TextPiece[] inFeet = [Flat("12'-4\"", 100, 100), Flat("8'-0 1/2\"", 200, 100), Flat("6'-8\"", 300, 100)];
        Check("four digits under a room's name are asked about", Asked(Flat("2104"), Flat("OFFICE", 500, 495)) && Read(Flat("2104"), Flat("CEILING HEIGHT", 500, 495)).Height != null);
        Check("... and behind RM or DOOR", Asked(Flat("RM 2104")) && Asked(Flat("DOOR 2104")) && Read(Flat("CLG 2104")).Height != null);
        Check("... and on a sheet that writes its lengths in feet, but not where it writes millimetres too", Asked([Flat("2104"), .. inFeet]) && Read([Flat("2104"), .. inFeet[..2]]).Height != null && Read([Flat("2104"), .. inFeet, Flat("ALL DIMENSIONS IN MILLIMETRES", 100, 200)]).Height != null);

        // ---- No unit
        Check("2440 is millimetres and that is said", Read(Flat("2440")) is var mm && Is(mm, 2440 / 304.8m, "2440 mm") && mm.Said == "No unit is printed at 2440. It was taken as millimetres.");
        Check("2.44 can only be metres and that is said", Read(Flat("2.44")) is var metres && Is(metres, 2.44m / .3048m, "2.44 m") && metres.Said.Contains("taken as metres, because 2.44 ft is not a possible height", StringComparison.Ordinal));
        Check("32.50 can only be feet and that is said", Read(Flat("32.50")) is var decimals && Is(decimals, 32.5m, "32.50") && decimals.Said.Contains("taken as feet", StringComparison.Ordinal));
        Check("9.00 can be metres or feet: the user chooses", Read(Flat("9.00")) is { Kind: ClickKind.Choose, Height: null } either && either.Buttons.Select(b => b.Entry).SequenceEqual(["9.00 m", "9.00"]));

        Check("an area, a weight, a percentage, money or a ratio is no length", new[] { "1200 SF", "1200 SQ. FT.", "12.5 m²", "12.5 M2", "120 FT²", "3.5 KPA", "8.5%", "9.5°", "$4500", "#1042", "SCALE 1:1000", "2600 CM" }.All(t => On(t, t.First(char.IsAsciiDigit) + "").Choices.Count == 0)
            && Read(Flat("10\" SQ")).Choices.Count == 1);

        // ---- Several, far, near, nothing
        var several = Flat("8'-0\"          9'-6\"");
        Check("of two numbers in a line the clicked one comes first", ClickedHeight.Read([several], new(several.At.X - several.W / 2 + 2, 500)) is var left && Is(left, 8, "8'-0\"") && left.Buttons.Count == 2
            && Is(ClickedHeight.Read([several], new(several.At.X + several.W / 2 - 2, 500)), 9.5m, "9'-6\""));
        Check("a click between two numbers leaves the choice open", Read(Flat("8'-0\" 9'-6\"")) is { Kind: ClickKind.Choose, Height: null, Buttons.Count: 2 });
        Check("a click a letter beside the number still reads it", Is(ClickedHeight.Read([Flat("8'-0\"")], new(500, 505)), 8, "8'-0\""));
        Check("a click further away reads nothing", ClickedHeight.Read([Flat("8'-0\"")], new(500, 507)) is { Kind: ClickKind.Nothing, Choices.Count: 0, NoText: true });
        var words = Flat("PAINT ALL WALLS IN THE CORRIDOR AND THE STAIR TO 8'-0\"");
        Check("a click on the words of a line does not take its number, or one from the line beside it", ClickedHeight.Read([words, Flat("4'-0\"", words.At.X - 30, 503)], new(words.At.X - 30, 500)) is { Kind: ClickKind.Nothing, NoText: false, Said: "The click is on words. Click the number itself, or type the height yourself." });
        Check("a room number under the click is not replaced by the length beside it", ClickedHeight.Read([Flat("204"), Flat("8'-0\"", 500, 504)], new(500, 500)) is { Kind: ClickKind.Nothing, Choices.Count: 0 });
        Check("a scale is no height", Read(Flat("1/4\" = 1'-0\"")).Choices.Count == 0);

        // ---- Outside the limits, approximate
        Check("a length under 3 ft is shown with the reason and not filled in", Read(Flat("2'-6\"")) is { Kind: ClickKind.Other, Height: null, Print: "2'-6\"" } small && small.Said.StartsWith("2'-6\" is less than 3 ft", StringComparison.Ordinal));
        Check("a length over 60 ft is shown with the reason and not filled in", Read(Flat("82'-0\"")) is { Kind: ClickKind.Other, Height: null, CanSubtract: true } large && large.Said.StartsWith("82'-0\" is more than 60 ft", StringComparison.Ordinal));
        Check("3 ft and 60 ft are the limits Floor heights warns at", new[] { 2.9m, 3, 60, 60.1m }.All(h => (HeightPick.Unusual(h) != "") == FloorHeights.Plan(Documents.Sample(true), [new(1, h, null)], true, false).Text(1).Contains("unusual", StringComparison.Ordinal)));
        Check("an approximate mark is said", new[] { "8'-0\" +/-", "±8'-0\"", "+/- 8'-0\"", "8'-0\" V.I.F.", "8'-0\"±" }.All(t => Read(Flat(t)) is { Approximate: true } about && Is(about, 8, "8'-0\"") && about.Said.Contains("approximate", StringComparison.Ordinal)) && !Read(Flat("8'-0\"")).Approximate);

        // ---- Level marks
        foreach (var mark in new[] { "EL. 9'-1\"", "ELEV. 9.40", "T/O PLATE 9'-6\"", "T.O.S. 10'-3\"", "SECOND FLOOR 12'-6\"", "LEVEL 2 +3.20", "MAIN CEILING 983'-5\"", "+3.20", "-9'-0\"", "-9'-0\" CLG", "TOP PLATE 18'-2 7/8\"" })
            Check($"{mark} is a level and no height", Level(Read(Flat(mark))));
        Check("words of a height keep the number a height", new[] { "CEILING HEIGHT 9'-0\"", "9'-0\" AFF", "SECOND FLOOR CEILING HEIGHT 9'-0\"", "+9'-0\" CLG", "WALL HT. 9'-0\"", "9'-0\" ABOVE FIN. FLOOR" }.All(t => Is(On(t, "9'-0\""), 9, "9'-0\"")));
        Check("a level named over or beside its value is a level", Level(Read(Flat("12'-6\""), Flat("SECOND FLOOR", 500, 495))) && Level(Read(Flat("7600"), Flat("L3", 488, 500))) && Level(Read(Flat("0"), Flat("LEVEL 1", 488, 500))));
        Check("a level name lettered on two lines still names the value", Level(Read(Flat("28'-3\"", 500, 500), Flat("LEVEL 3 (NORTH)", 507.4, 489), Flat("(EXG)", 510, 494.5))));
        Check("HIGH ROOF is the name of a roof and no word of a height", Level(Read(Flat("36' - 0\""), Flat("HIGH ROOF EAVE", 497, 493.5))) && Is(Read(Flat("9'-0\""), Flat("HIGH", 500, 504.5)), 9, "9'-0\""));
        Check("T.O. U.S. TRUSS is a level mark as well, although it names an underside", Level(Read(Flat("9'-0\""), Flat("T.O. U.S.", 499, 491.5), Flat("TRUSS", 498, 496))));
        Check("a ceiling height beside a level mark's name, turned like a dimension, stays a height", Is(Read(Up("9'-0\""), Flat("SECOND FLOOR", 500, 490)), 9, "9'-0\""));
        Check("the number over a garage's name is its ceiling height", Is(Read(Flat("9'-0\""), Flat("2 CAR GARAGE", 500, 504.5)), 9, "9'-0\"") && Level(Read(Flat("9'-0\""), Flat("GARAGE", 500, 495.5))));
        Check("+9'-0\" with CEILING under it is a height", Is(Read(Flat("+9'-0\""), Flat("CEILING", 500, 504.5)), 9, "9'-0\""));
        TextPiece[] column = [Flat("GROUND CEILING", 500, 480), Flat("9'-5\"", 495, 484), Flat("GROUND FLOOR", 500, 516), Flat("0'-0\"", 495, 520), Flat("SECOND FLOOR", 500, 470), Flat("10'-6\"", 495, 474)];
        Check("a ceiling in a column of level marks is an elevation", Level(ClickedHeight.Read(column, column[1].At)));

        TextPiece[] storeys = [.. new[] { ("SECOND FLOOR CEILING 19'-5\"", 460), ("SECOND FLOOR 10'-6\"", 480), ("GROUND FLOOR 0'-0\"", 520) }.Select(x => Flat(x.Item1, 490 + x.Item1.Length * .825, x.Item2))];
        Check("the ceiling of an upper floor in such a column is an elevation, also with its name in the same line", Level(ClickedHeight.Read(storeys, new(storeys[0].At.X + storeys[0].W / 2 - 3, 460))));
        Check("a number far too high for a ceiling is a level, also over a garage's name", Level(Read(Flat("983'-5\""), Flat("2 CAR GARAGE", 500, 504.5))));

        // ---- Two marks
        ClickedPrint Two(string upper, string lower) => ClickedHeight.Difference(Read(Flat(upper)), Read(Flat(lower)));
        Check("two marks in feet and inches are subtracted, and the subtraction is shown", Two("EL. 109'-1 1/8\"", "EL. 100'-0\"") is var feetMarks && Is(feetMarks, 9 + 1.125m / 12, "9'-1 1/8\"")
            && feetMarks.Said.StartsWith("109'-1 1/8\" minus 100'-0\" = 9'-1 1/8\".", StringComparison.Ordinal));
        Check("two marks in metres or millimetres are subtracted", Is(Two("EL. 103.050 M", "EL. 100.000 M"), 3.05m / .3048m, "3.050 m") && Is(Two("EL. 5400", "EL. 2400"), 3000 / 304.8m, "3000 mm"));
        Check("marks without a unit that fit both units are a choice", Two("LEVEL 2 +4.20", "LEVEL 1 +0.00") is { Kind: ClickKind.Choose, Height: null } open && open.Buttons.Select(b => b.Entry).SequenceEqual(["4.200 m", "4.2"]));
        Check("marks without a unit that fit one unit only are said to be assumed", Two("EL. 103.050", "EL. 100.350") is var one && Is(one, 2.7m / .3048m, "2.700 m") && one.Said.Contains("No unit is printed", StringComparison.Ordinal));
        Check("a floor above the first mark is refused", Two("EL. 100'-0\"", "EL. 109'-0\"") is { Kind: ClickKind.Other, Height: null, Choices.Count: 0 } wrong && wrong.Said.Contains("higher than", StringComparison.Ordinal));
        Check("the same level twice is refused", Two("EL. 100'-0\"", "EL. 100'-0\"") is { Height: null, Choices.Count: 0 } same && same.Said.Contains("the same level", StringComparison.Ordinal));
        Check("feet and metres are not subtracted", Two("EL. 109'-0\"", "EL. 30.480 M") is { Height: null, Choices.Count: 0 } mixed && mixed.Said.Contains("not in the same unit", StringComparison.Ordinal));
        Check("a difference over 60 ft is not filled in", Two("EL. 200'-0\"", "EL. 100'-0\"") is { Kind: ClickKind.Other, Height: null } far && far.Said.Contains("more than 60 ft", StringComparison.Ordinal));
        Check("a second click on no mark gives nothing", ClickedHeight.Difference(Read(Flat("EL. 109'-0\"")), Read(Flat("NORTH"))) is { Height: null, Choices.Count: 0 });

        Check("the subtraction says how many marks have no unit and what they were taken as", Two("EL. 109'-6\"", "EL. 100.00").Said.Contains("No unit is printed at one of these marks. It was taken as feet.", StringComparison.Ordinal)
            && Two("EL. 103.050", "EL. 100.350").Said.Contains("No unit is printed at these marks. They were taken as metres.", StringComparison.Ordinal) && Two("EL. 5400", "EL. 2400").Said.Contains("They were taken as millimetres.", StringComparison.Ordinal));
        Check("±0.00 is the lowest level of a metric drawing and not an approximate value", Two("LEVEL 2 +3.20", "LEVEL 1 ±0.00") is { Approximate: false } ground && ground.Choices[0].Entry == "3.200 m" && !Read(Flat("±0.00")).Approximate);

        Check("a subtraction says when a mark is approximate or was read by text recognition", Two("EL. 109'-0\" +/-", "EL. 100'-0\"").Said.Contains("one of the two is approximate", StringComparison.Ordinal)
            && ClickedHeight.Difference(Read(Flat("EL. 109'-0\"")), ClickedHeight.Read([Flat("EL. 100'-0\"")], new(500, 500), OcrText.Method)) is { Height: 9 } seen2 && seen2.Said.Contains("check every digit", StringComparison.Ordinal));
        var sides = Flat("EL. 109'-0\"            EL. 105'-0\"");
        Check("of two marks in one line only the clicked one is subtracted", ClickedHeight.Difference(ClickedHeight.Read([sides], new(500 - sides.W / 2 + 8, 500)), Read(Flat("EL. 100'-0\""))) is { Height: 9, Choices.Count: 1 });

        // ---- Text recognition
        var scanned = ClickedHeight.Recognized([Flat("8'-0\"")], new(500, 500));
        Check("a height read by text recognition says so", scanned != null && Is(scanned, 8, "8'-0\"") && scanned.Method == OcrText.Method && scanned.Said.Contains("check every digit", StringComparison.Ordinal));
        Check("a misread zero is corrected only for text recognition, and what was recognized is shown", ClickedHeight.Recognized([Flat("9'-O")], new(500, 500)) is { } corrected && Is(corrected, 9, "9'-0\"") && corrected.Said.Contains("Text recognition read \"9'-O\".", StringComparison.Ordinal)
            && Read(Flat("9'-O\"")).Choices.Count == 0);
        byte[] pixels = new byte[4 * 6]; for (int i = 0; i < 6; i++) pixels[4 * i] = (byte)(i + 1);
        var part = new PagePart(pixels, 3, 2, 100, 200, 2);
        // The rows 1 2 3 and 4 5 6 turned to the right are 4 1, 5 2, 6 3; turned to the left 3 6, 2 5, 1 4.
        byte[] First(PagePart p) => [.. Enumerable.Range(0, p.Width * p.Height).Select(i => p.Pixels[4 * i])];
        Check("a picture is turned both ways", part.Turn(PagePart.Way.Up) is { Width: 2, Height: 3 } right && First(right).SequenceEqual<byte>([4, 1, 5, 2, 6, 3]) && First(part.Turn(PagePart.Way.Down)).SequenceEqual<byte>([3, 6, 2, 5, 1, 4]));
        var big = new PagePart([], 400, 200, 100, 200, 2);
        // The same word at 60, 150 on the picture, 40 long and 10 high as lettered.
        Check("recognized lines get their place on the page whichever way the picture was turned",
            big.Pieces([new("A", 40, 145, 40, 10)], PagePart.Way.Upright) is [{ At: { X: 130, Y: 275 }, W: 20, H: 5 }]
            && big.Pieces([new("A", 30, 55, 40, 10)], PagePart.Way.Up) is [{ At: { X: 130, Y: 275 }, W: 5, H: 20, Size: 5 }]
            && big.Pieces([new("A", 130, 335, 40, 10)], PagePart.Way.Down) is [{ At: { X: 130, Y: 275 }, W: 5, H: 20 }]);

        // A real page: the practice drawing, whose text and lines are known.
        string pdf = Path.Combine(folder, "pick.pdf"); Documents.WriteSample(pdf);
        using (var drawing = await Blueprint.Open(s => { using var f = File.OpenRead(pdf); f.CopyTo(s); }))
        {
            var ink = await drawing.Part(1, new(500, 300), 1000, 600, 1000);
            var whole = await drawing.Render(1);
            bool Dark(byte[] p, int w, double x, double y) => Enumerable.Range(-2, 5).Any(dx => Enumerable.Range(-2, 5).Any(dy => { int i = 4 * (((int)y + dy) * w + (int)x + dx); return i >= 0 && i < p.Length && p[i] < 128; }));
            // The part shows what the page shows: a dark place of the whole page is dark in the part as well.
            double k = whole.Width / 1000d; int seen = 0, agree = 0;
            for (double y = 60; y < 540; y += 6) for (double x = 60; x < 940; x += 6)
                if (whole.Pixels[4 * ((int)(y * k) * whole.Width + (int)(x * k))] < 100) { seen++; if (Dark(ink.Pixels, ink.Width, (x - ink.Left) * ink.Scale, (y - ink.Top) * ink.Scale)) agree++; }
            Check($"the picture of a place shows that place ({agree} of {seen})", seen > 20 && agree == seen);
            var corner = await drawing.Part(1, new(0, 0), 100, 60, 500);
            Check("a click at the edge of the sheet gives a smaller picture", corner is { Left: 0, Top: 0, Width: > 200 and < 300, Height: > 100 and < 200 });

            Check("the places the Windows smoke test clicks give what it expects", await ClickReader.At(drawing, 2, new(490, 130)) is var smoke && Is(smoke, 12, "12'-0\"") && smoke is { Print: "12 ft" }
                && await ClickReader.At(drawing, 1, new(860, 520)) is { Kind: ClickKind.Nothing, NoText: true } && await ClickReader.At(drawing, 2, new(860, 520)) is { Kind: ClickKind.Nothing, NoText: true });

            // A place without text: recognition is asked upright first, then turned to the right, then to the left.
            var (lines, _) = drawing.Pieces(1);
            var blank = Enumerable.Range(0, 400).Select(i => new Pt(50 + 45 * (i % 20), 50 + 25 * (i / 20))).First(p => lines.All(l => Math.Abs(l.At.X - p.X) > l.W + 15 || Math.Abs(l.At.Y - p.Y) > l.H + 15));
            List<(int W, int H)> asked = [];
            Func<PagePart, CancellationToken, Task<List<OcrLine>>> Fake(int answer) => (p, _) =>
            {
                asked.Add((p.Width, p.Height));
                return Task.FromResult<List<OcrLine>>(asked.Count == answer ? [new("8'-0\"", answer == 1 ? (blank.X - p.Left) * p.Scale - 20 : p.Width - (blank.Y - p.Top) * p.Scale - 20, answer == 1 ? (blank.Y - p.Top) * p.Scale - 6 : (blank.X - p.Left) * p.Scale - 6, 40, 12)] : []);
            };
            var turned = await ClickReader.At(drawing, 1, blank, Fake(2));
            Check("lettering without text is recognized, also when it runs up the sheet", Is(turned, 8, "8'-0\"") && turned.Method == OcrText.Method && asked.Count == 2 && turned.Piece is { H: > 0 } piece && piece.H > piece.W && piece.At.Distance(blank) < 1);
            asked.Clear();
            Check("nothing recognized leaves the box empty and says so", await ClickReader.At(drawing, 1, blank, Fake(9)) is { Kind: ClickKind.Nothing, Height: null } none && none.Said.Contains("text recognition found no height", StringComparison.Ordinal) && asked.Count == 3);
            Check("text recognition that fails leaves the box empty and says so", await ClickReader.At(drawing, 1, blank, (_, _) => throw new InvalidOperationException("no language")) is { Kind: ClickKind.Nothing, Height: null } failed && failed.Said.Contains("could not read it", StringComparison.Ordinal));
            // Text recognition that hangs. The limit is for the three readings together, and Esc ends the wait at once.
            int begun = 0;
            Func<PagePart, CancellationToken, Task<List<OcrLine>>> hangs = async (_, token) => { begun++; await Task.Delay(TimeSpan.FromSeconds(20), token); return []; };
            Check("text recognition that takes too long is given up once and not three times", await ClickReader.At(drawing, 1, blank, hangs, default, TimeSpan.FromMilliseconds(50)) is { Kind: ClickKind.Nothing, Height: null } late && late.Said.Contains("could not read it", StringComparison.Ordinal) && begun == 1);
            using var esc = new CancellationTokenSource(50);
            bool ended = false;
            try { await ClickReader.At(drawing, 1, blank, hangs, esc.Token); } catch (OperationCanceledException) { ended = true; }
            Check("Esc ends the reading of a clicked place without an answer", ended && begun == 2);
            asked.Clear();
            var text = lines.First(l => l.Text.Length > 4);
            await ClickReader.At(drawing, 1, text.At, Fake(1));
            Check("a place with text is never sent to text recognition", asked.Count == 0);
        }

        // The same print as text of the drawing (0 Tr) and as invisible text over a picture of the sheet (3 Tr), as a scanner writes what it recognized.
        static async Task<ClickedPrint> Sheet(int tr)
        {
            string content = $"q 600 0 0 400 0 0 cm /Im Do Q BT /F 12 Tf {tr} Tr 100 200 Td (CLG HT 9'-0\") Tj ET";
            string raw = "%PDF-1.4\n1 0 obj <</Type/Catalog/Pages 2 0 R>> endobj\n2 0 obj <</Type/Pages/Kids[3 0 R]/Count 1>> endobj\n"
                + "3 0 obj <</Type/Page/Parent 2 0 R/MediaBox[0 0 600 400]/Contents 4 0 R/Resources<</Font<</F 5 0 R>>/XObject<</Im 6 0 R>>>>>> endobj\n"
                + $"4 0 obj <</Length {content.Length}>> stream\n{content}\nendstream endobj\n5 0 obj <</Type/Font/Subtype/Type1/BaseFont/Helvetica>> endobj\n"
                + "6 0 obj <</Type/XObject/Subtype/Image/Width 1/Height 1/ColorSpace/DeviceGray/BitsPerComponent 8/Length 1>> stream\n~\nendstream endobj\ntrailer <</Size 7/Root 1 0 R>>\n%%EOF\n";
            using var sheet = await Blueprint.Open(s => s.Write(System.Text.Encoding.ASCII.GetBytes(raw)));
            var line = sheet.Pieces(1).Lines.Single(l => l.Text.StartsWith("CLG HT", StringComparison.Ordinal));
            return await ClickReader.At(sheet, 1, new(line.At.X + line.W / 2 - 1, line.At.Y));
        }
        var printed = await Sheet(0); var hidden = await Sheet(3);
        Check("the text a scanner put on the page is said to be recognized text, and printed text is not", Is(printed, 9, "9'-0\"") && printed.Method == null && Is(hidden, 9, "9'-0\"") && hidden.Method == OcrText.Method && hidden.Said.Contains("check every digit", StringComparison.Ordinal));

        // ---- The height in the box
        Check("a typed height is read as in Heights", HeightPick.Read(" 9' 6\" ") == 9.5m && HeightPick.Read("2700 mm") == 2700 / 304.8m);
        Check("a wrong entry is refused in plain words", Message(() => HeightPick.Read("")) == "Type the height first." && Message(() => HeightPick.Read("abc")).StartsWith("\"abc\" is not a height.", StringComparison.Ordinal)
            && Message(() => HeightPick.Read("0")) == "A height must be more than 0." && Message(() => HeightPick.Read("2700")).Contains("too high", StringComparison.Ordinal));

        Saving(Check, folder);
    }

    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10);
    static void Saving(Action<string, bool> check, string folder)
    {
        Pt[] Square(double x) => [new(x, 0), new(x + 100, 0), new(x + 100, 100), new(x, 100)];
        Trace Wall(int page, double x, decimal height = 8) => new(Guid.NewGuid(), page, false, [.. Square(x), Square(x)[0]], height, 1, []);
        Trace Lid(int page, double x) => new(Guid.NewGuid(), page, true, Square(x), 0, 1, []);
        Trace wall = Wall(1, 0) with { Reviewed = true }, lid = Lid(1, 0), other = Wall(2, 0), locked = Wall(2, 200) with { Locked = true }, side = Wall(2, 400, 1) with { HeightSource = "Manual bulkhead side" },
            profile = Wall(2, 600, 9) with { Tops = [8, 9, 8, 9, 8] }, vault = Lid(2, 0) with { CeilingLevel = 8, RisePer12 = 4, HeightSource = "Manual vault • eave 8 ft • ridge 10 ft" }, tall = Wall(3, 0, 12) with { Openings = [new(3, 11, 1)] },
            torn = Lid(3, 0) with { HeightStatus = HeightStatus.Conflict };
        var job = new Project { Name = "Pick", Customer = "Customer", Company = "Company", Drawing = "Practice.pdf", Pages = 5, Terms = new(Tax: 0) }.Calibrate(1, Scale).Calibrate(2, Scale).Calibrate(3, Scale)
            with { Traces = [wall, lid, other, locked, side, profile, vault, tall, torn] };
        var read = Read(Flat("8'-1 1/8\""));
        var place = new PickedPlace(5, new(410, 220), read);
        decimal feet = read.Height!.Value;
        PickPlan Plan(IEnumerable<Trace> ticked, bool locks = false, decimal? typed = null) => HeightPick.Plan(job, [place], read, typed ?? feet, ticked.Select(t => t.Id).ToHashSet(), locks);
        Trace Now(Project p, Trace t) => p.Traces.Single(x => x.Id == t.Id);

        var rows = HeightPick.Rows(job, null).ToDictionary(r => r.Trace);
        check("every measurement of every page is listed", rows.Count == job.Traces.Length && HeightPick.Rows(job, null).Select(r => r.Page).SequenceEqual([1, 1, 2, 2, 2, 2, 2, 3, 3]));
        check("measurements that cannot take a height say why, as in Floor heights", rows[locked.Id].Why == FloorHeights.Locked && rows[side.Id].Why == FloorHeights.BulkheadSide && rows[profile.Id].Why == FloorHeights.Varies && rows[vault.Id].Why == FloorHeights.Vault
            && new[] { wall, lid, other, tall, torn }.All(t => rows[t.Id].Why == null));
        check("the list says where a present height came from", rows[wall.Id].Present == "8 ft • typed for this wall" && rows[lid.Id].Present == "no height yet" && rows[torn.Id].Present == "the drawings disagree"
            && HeightPick.Rows(job with { Traces = [lid with { HeightStatus = HeightStatus.Ambiguous }] }, null)[0].Present == "a height note fits more than one room");
        check("an opening that does not fit is named only once there is a height", HeightPick.Rows(job, 9).Single(r => r.Trace == tall.Id).Why!.Contains("opening", StringComparison.Ordinal));

        var plan = Plan(job.Traces);
        var after = plan.Save();
        check("only ticked measurements that can take it change", plan.Changed.Select(r => r.Trace).ToHashSet().SetEquals([wall.Id, lid.Id, other.Id, torn.Id])
            && new[] { locked, side, profile, vault, tall }.All(t => Json(Now(after, t)) == Json(t)) && Json(Now(Plan([wall]).After, lid)) == Json(lid));
        check("walls take it as their height and ceilings as their level", Now(after, wall) is { Tops: null, CeilingLevel: null } w && w.Height == feet && Now(after, lid) is { Height: 0 } l && l.CeilingLevel == feet);
        check("a changed measurement has to be checked again", !Now(after, wall).Reviewed);
        check("the source says that it was picked, where, and what is printed", Now(after, wall) is { HeightStatus: null, Locked: false, HeightSource: "Manual • picked on page 5: 8'-1 1/8\"" });
        check("a click settles a room the drawings disagree about", Now(after, torn).HeightStatus == null && rows[torn.Id].Why == null);
        check("go to source leads to the clicked place", Now(after, lid).Evidence() is [{ Page: 5, At: { X: 410, Y: 220 }, Line: "8'-1 1/8\"", File: "Practice.pdf", Surface: "Ceiling" } source] && source.Value == feet);
        check("a lock is a confirmed height", Now(Plan([wall], true).After, wall) is { Locked: true, HeightStatus: HeightStatus.Confirmed } && Now(Plan([wall], true).After, wall).Evidence().Length == 1);
        var typedPlan = Now(Plan([wall], typed: 9).After, wall);
        check("a height typed instead is not said to be printed there", typedPlan is { Height: 9, HeightSource: "Manual • typed at a place clicked on page 5" } && typedPlan.Evidence() is [{ Page: 5, Reading: "typed by hand", Line: "typed at this place", Value: 9 }]);
        check("nothing ticked is refused, and so is a tick that cannot take it", Message(() => Plan([]).Save()).StartsWith("Tick at least one", StringComparison.Ordinal) && Message(() => Plan([locked]).Save()).StartsWith("None of the ticked", StringComparison.Ordinal));
        check("the estimate is shown before and after", plan.Totals() is var totals && totals.Contains("Whole job now: ", StringComparison.Ordinal) && totals.Contains("\nWith this height: ", StringComparison.Ordinal) && !Plan([]).Totals().Contains("With this height", StringComparison.Ordinal));
        check("the status line names what was saved and what was not", Plan([wall, lid]).Done() == "8.094 ft saved for 1 wall and 1 ceiling. Undo edit puts them back." && Plan([other, locked]).Done().EndsWith("Not changed: page 2 wall #2.", StringComparison.Ordinal));

        // Two numbers in one line, and the one beside the click is taken: the source names the number that was used.
        var pair = Flat("8'-0\"          9'-6\""); var both = ClickedHeight.Read([pair], new(pair.At.X - pair.W / 2 + 2, 500));
        Trace Taken(decimal height) => Now(HeightPick.Plan(job, [new(5, pair.At, both)], both, height, [wall.Id], false).After, wall);
        check("the source names the number that was taken, and not the one beside it", Taken(9.5m) is { HeightSource: "Manual • picked on page 5: 9'-6\"" } beside && beside.Evidence() is [{ Line: "9'-6\"", Value: 9.5m }] && Taken(8) is { HeightSource: "Manual • picked on page 5: 8'-0\"" });
        Trace full = Wall(4, 0) with { Openings = [new(3, 8, 1) { Shape = OpeningShape.FullHeight }] };
        var tight = job.Calibrate(4, Scale) with { Traces = [full] };
        check("a wall with a full-height opening is not refused before there is a height", HeightPick.Rows(tight, null).Single().Why == null && HeightPick.Rows(tight, 8).Single().Why == null && HeightPick.Rows(tight, 9).Single().Why!.Contains("full-height opening", StringComparison.Ordinal));

        // Two marks: both places are kept, the upper one first.
        var upper = new PickedPlace(5, new(100, 200), Read(Flat("EL. 109'-1\""))); var lower = new PickedPlace(5, new(100, 300), Read(Flat("EL. 100'-0\"")));
        var between = ClickedHeight.Difference(upper.Print, lower.Print);
        var two = Now(HeightPick.Plan(job, [upper, lower], between, between.Height!.Value, [wall.Id], false).After, wall);
        check("two marks keep both places and the subtraction", two.HeightSource == "Manual • picked on page 5: 109'-1\" minus 100'-0\"" && two.Evidence().Select(e => (e.At!.Value.Y, e.Value, e.Line)).SequenceEqual([(200d, 109 + 1m / 12, "109'-1\""), (300d, 100m, "100'-0\"")]) && two.Height == between.Height);

        PickedPlace[] plain = [new(5, new(100, 200), Read(Flat("EL. 109.50"))), new(5, new(100, 300), Read(Flat("EL. 100.00")))];
        var open = ClickedHeight.Difference(plain[0].Print, plain[1].Print);
        check("marks without a unit are kept in the unit that was chosen", open.Buttons.Count == 2 && Now(HeightPick.Plan(job, plain, open, 9.5m, [wall.Id], false).After, wall).Evidence().Select(e => e.Value).SequenceEqual([109.5m, 100m]));

        // Treated as a height set by hand everywhere, although no reading of the drawings has it.
        HeightNote[] notes = [new(1, "Ceiling", 9, "CLG 9'-0\"", "FLOOR PLAN") { At = new(50, 50) }];
        var proposals = HeightResolver.ProposeAll(after, notes, _ => null);
        var marked = HeightResolver.Mark(after, proposals, notes, notes);
        check("Auto heights does not mark it as missing", new[] { wall, lid, other }.All(t => Now(marked, t).HeightStatus != HeightStatus.Missing) && !PickedNotes.Unsupported(Now(after, wall), notes));
        check("Auto heights does not tick a proposal over it", PickedNotes.SetByHand(Now(after, lid)) && proposals.Any(p => p.Trace == lid.Id && p.Applicable) && proposals.Where(p => p.Trace == lid.Id).All(p => !PickedNotes.StartsTicked(p, Now(after, lid))));
        check("Floor heights keeps it as entered earlier", FloorHeights.Plan(after, [new(1, 10, 10)], false, false).Items.All(i => i.Why == FloorHeights.Entered));
        check("Heights keeps the kind of surface and does not take it for a tool's height", HeightResolver.Protected(Now(after, wall)) == null && HeightResolver.Protected(Now(after, lid)) == null && SurfaceKind.Of(Now(after, lid)) == SurfaceKind.Of(lid) && PickedNotes.ByHand(Now(after, lid)) == "Manual");
        bool Named(Project p, Trace t) => Readiness.Issues(p).Any(i => i.Trace == t.Id && i.Kind is Readiness.MissingHeight or Readiness.HeightConflict or Readiness.Ambiguous or Readiness.Unverified);
        var missing = HeightResolver.Mark(job, HeightResolver.ProposeAll(job, [], _ => null));
        var settled = HeightPick.Plan(missing, [place], read, feet, [wall.Id, lid.Id], false).After;
        check("the readiness list has no height left to settle for it", Named(missing, lid) && !Named(settled, lid) && !Named(settled, wall) && Named(job, torn) && !Named(after, wall) && !Named(after, lid) && !Named(after, torn));

        // Saved, backed up, restored; the saved record has the fields 0.2.3.8 knows and no other.
        string path = Path.Combine(folder, "pick.db"), pdf = Path.Combine(folder, "pick.pdf");
        var store = new Store(path);
        using (var f = File.OpenRead(pdf)) store.Save(after, f);
        check("it is saved and loaded as it was", Json(store.Load(job.Id)) == Json(after));
        store.Backup(path + ".backup");
        Store.Restore(path + ".backup", Path.Combine(folder, "pick2.db")); var restored = new Store(Path.Combine(folder, "pick2.db"));
        check("it survives a backup and restore", Json(restored.Load(job.Id)) == Json(after));
        var sample = Documents.Sample(true);
        check("the worked example stays at 451 sq ft, 16 sheets and $383.35 when a height is looked at and not saved", HeightPick.Plan(sample, [place], read, feet, [], false).After is var same && ReferenceEquals(same, sample) && same.Calculate() is { Area.Installed: 451, Sheets: 16, Subtotal: 383.35m });
    }
}
