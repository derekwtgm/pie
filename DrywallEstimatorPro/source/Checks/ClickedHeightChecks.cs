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
        Check("... and in one text also with words behind it, and with both figures of the fraction run together", Is(Read(Flat("8'-03 4 A.F.F.")), 8 + .75m / 12, "8'-0 3/4\"") && Is(Read(Flat("(8'-0 3 4)")), 8 + .75m / 12, "8'-0 3/4\"")
            && Is(Read(Flat("9'-6 34\"")), 9 + 6.75m / 12, "9'-6 3/4\"") && Is(Read(Flat("HIGHEST POINT 22'-10 34\" [6.96]")), 22 + 10.75m / 12, "22'-10 3/4\"") && Is(Read(Flat("7'-2 1516\"")), 7 + 2.9375m / 12, "7'-2 15/16\""));
        TextPiece rowOf = Flat("7'-6\"7'-1112\" 3'-412\""), broken = Flat("8'-6\" 8'-11516\" 9'-0\"");
        ClickedPrint At(TextPiece p, double part) => ClickedHeight.Read([p], new(p.At.X + part * p.W, p.At.Y));
        Check("... in a row each number is read on its own", Is(At(rowOf, -.4), 7.5m, "7'-6\"") && Is(At(rowOf, 0), 7 + 11.5m / 12, "7'-11 1/2\"") && Is(At(rowOf, .4), 3 + 4.5m / 12, "3'-4 1/2\"") && Is(Read(Flat("5'-412\" CLR")), 5 + 4.5m / 12, "5'-4 1/2\""));
        Check("... fine fractions are read, and a number with a fraction that cannot be read is not given without it", Is(Read(Flat("(17'-4 105/128\")")), 17 + (4 + 105m / 128) / 12, "17'-4 105/128\"") && Is(At(Flat("11' - 5 191/256\""), -.4), 11 + (5 + 191m / 256) / 12, "11'-5 191/256\"")
            && new[] { -.45, -.2, 0, .3 }.All(x => At(Flat("9'-4 7/100\""), x) is { Kind: ClickKind.Nothing, Choices.Count: 0 }) && Is(At(Flat("7'-6 1/2\"6 1/2\""), -.3), 7 + 6.5m / 12, "7'-6 1/2\""));
        Check("... also with a space at the stroke", Is(Read(Flat("9'-0 3 /4\"")), 9 + .75m / 12, "9'-0 3/4\"") && Is(Read(Flat("8' - 1 1 / 2\" A.F.F.")), 8 + 1.5m / 12, "8'-1 1/2\"") && Is(Read(Flat("12'-7 7 /8 (3.86)")), 12 + 7.875m / 12, "12'-7 7/8\""));
        Check("... and a click on one that cannot be read does not give the number beside it", Is(At(broken, -.4), 8.5m, "8'-6\"") && Is(At(broken, .42), 9, "9'-0\"")
            && new[] { -.1, 0, .1 }.All(x => At(broken, x) is { Kind: ClickKind.Nothing, Choices.Count: 0 } no && no.Said.StartsWith("\"8'-11516\"\" was read there")));
        Check("... also where they run into the inches, if only one reading is possible, and where the stroke comes last", Is(Read(Flat("11'-214\"")), 11 + 2.25m / 12, "11'-2 1/4\"") && Is(Read(Flat("4'-1118\"")), 4 + 11.125m / 12, "4'-11 1/8\"")
            && Is(Read(Flat("24'-1114\" [7.60m]")), 24 + 11.25m / 12, "24'-11 1/4\"") && Is(Read(Flat("9'-034\"")), 9 + .75m / 12, "9'-0 3/4\"") && Is(Read(Flat("9' - 9 1 2/ \"")), 9 + 9.5m / 12, "9'-9 1/2\"")
            && new[] { "8'-11516\"", "8'-100\"", "8'-124\"" }.All(t => Read(Flat(t)) is { Kind: ClickKind.Nothing, Choices.Count: 0 }));
        Check("... inches lettered 03 without an inch mark, or a figure left over at the end, are only a part of a number", new[] { "8'-03", "14'05", "8'-03 WIDE", "9'-0 3", "9'-6 35\"", "8'-3 3 [2.53m] 9'-0 1", "37'-3 1 4/", "9'-6 1/" }.All(Part)
            && Is(Read(Flat("14'-03\"")), 14.25m, "14'-03\"") && Is(Read(Flat("8'-03 1/2\"")), 8 + 3.5m / 12, "8'-03 1/2\"") && Is(Read(Flat("9'-0")), 9, "9'-0\"") && Is(Read(Flat("10'-00")), 10, "10'-00\""));

        // Places and sizes as they stand in real drawings.
        static TextPiece Box(string text, double x, double y, double size, double w, double h) => new(text, new(x, y), size) { W = w, H = h };
        TextPiece[] over = [Box("11'-9", 380.8, 230.8, 2.4, 8.1, 2.4), Box("1", 385.6, 229.4, 2.4, 1, 2.4), Box("2", 385.9, 232.4, 2.4, 1.8, 2.4), Box("\"", 387.6, 230, .8, .8, .7)],
            risingUp = [Box("10'-6", 414.5, 109, 2.6, 2.6, 7.2), Box("7", 413.6, 104.7, 1.9, 1.9, 1.3), Box("8\"", 414.9, 102.1, 1.9, 3.3, 2.8)], both = [Box("9'-10", 437.1, 430.5, 2.8, 2.8, 8.1), Box("34\"", 437.3, 424.6, 2.8, 6.6, 3.4)],
            lower = [Box("7'-7", 476.5, 207.4, 2.6, 6.2, 2.7), Box("1", 479.6, 206.6, 1.3, .5, 1.3), Box("2\"", 480.2, 207.4, 1.3, 1.9, 2.9)], narrow = [Box("9'-2", 193.5, 383.8, 1.9, 5.5, 1.9), Box("34\"", 197.7, 383.5, 1.3, 1.3, 3.9)], stroke = [Box("10'-6", 749, 123.6, 2.4, 2.4, 6.6), Box("3/4\"", 749, 116.4, 2.4, 2.5, 5.4)],
            bracketed = [Box("9'-4", 719.6, 323.4, 3.3, 5.8, 3.4), Box("1", 723.1, 321.9, 2.9, .9, 2.9), Box("4\" [2.85m]", 732.6, 323.9, 3.3, 16.3, 4.6)],
            down = [Box("9'-03", 165.5, 554.9, 2.2, 4.8, 6.8), Box("4\"", 166.1, 560, 2.2, 3.8, 2.1)], downOver = [Box("35'-5", 604, 448, 2.3, 4.6, 6), Box("3", 607.5, 450.7, 1.7, 1.7, 1.5), Box("4", 605.3, 452, 1.6, 1.6, 1.5), Box("\"", 607, 451.7, .8, .8, .7)];
        Check("a fraction whose figures are texts of their own belongs to the inches", Is(Read(over), 11 + 9.5m / 12, "11'-9 1/2\"") && Is(Read(risingUp), 10 + 6.875m / 12, "10'-6 7/8\"")
            && Is(Read(both), 9 + 10.75m / 12, "9'-10 3/4\"") && Is(Read(lower), 7 + 7.5m / 12, "7'-7 1/2\"") && Is(Read(Flat("4'-3"), Flat("1 \"", 505, 499, 1.6), Flat("4", 504.8, 501.2, 1.6)), 4 + 3.25m / 12, "4'-3 1/4\"") && Is(Read(narrow), 9 + 2.75m / 12, "9'-2 3/4\"") && Is(Read(stroke), 10 + 6.75m / 12, "10'-6 3/4\"") && Is(Read(bracketed), 9 + 4.25m / 12, "9'-4 1/4\"")
            && Is(Read(Flat("9'-0 3"), Flat("4\"", 506.5, 500.8, 2)), 9 + .75m / 12, "9'-0 3/4\"") && Is(Read(Flat("9'-4"), Flat("1", 505, 499, 1.7), Flat("/2\"", 507, 501, 2)), 9 + 4.5m / 12, "9'-4 1/2\"") && Is(Read(Flat("9'-4"), Flat("\"", 504.5, 499, 1)), 9 + 4m / 12, "9'-4\""));
        Check("... also where the text runs down the sheet", Is(Read(down), 9 + .75m / 12, "9'-0 3/4\"") && Is(Read(downOver), 35 + 5.75m / 12, "35'-5 3/4\""));
        Check("... also where every piece has the same size", Is(Read(Box("6'-0", 201.9, 381.2, 2.1, 2.1, 4.5), Box("1", 200.4, 378.1, 2.1, 2.1, .8), Box("2", 203.1, 378.1, 2.1, 2.1, 1.4), Box("\"", 201.2, 376.8, .8, .8, .8)), 6 + .5m / 12, "6'-0 1/2\""));
        Check("... and a click on the fraction gives the whole number", new[] { over, risingUp, both, lower, narrow, stroke, down, downOver }.All(p => ClickedHeight.Read(p, p[1].At) is { Kind: ClickKind.Height } f && f.Height == Read(p).Height));
        Check("... a lower figure that belongs to this number is taken where the text goes on with the next one", ClickedHeight.Read([Flat("9'-8"), Flat("5", 505, 499, 2), Flat("8\" 1", 508.3, 500.6, 2.2)], new(500, 500)) is var chain && Is(chain, 9 + 8.625m / 12, "9'-8 5/8\"") && Is(Read(Flat("3'-1"), Flat("1", 504.4, 498.8, 2.2), Flat("4\" 2\"", 508.1, 500.3, 2.2)), 3 + 1.25m / 12, "3'-1 1/4\"")
            && new[] { Flat("3'-3 1"), Flat("2\" 5'-6\"", 511.5) } is var two && Is(ClickedHeight.Read(two, new(500, 500)), 3 + 3.5m / 12, "3'-3 1/2\"") && Is(ClickedHeight.Read(two, new(513, 500)), 5.5m, "5'-6\""));
        bool Lacks(params TextPiece[] pieces) => Read(pieces) is { Kind: ClickKind.Nothing, Choices.Count: 0 } none && none.Said.StartsWith("Only a part of the number could be read: ");
        Check("... and where one of its figures is not found nothing is filled in", Lacks(Box("8'-11", 676.4, 325.2, .8, 1.6, 2.6), Box("4\"", 677.3, 323.6, .9, 1.1, 1.3)) && Lacks(Box("48'-11", 449.7, 30.2, 2.4, 8, 2.5), Box("1", 455.2, 28.6, 2.3, .6, 2.3))
            && Lacks(Flat("9'-6"), Flat("4\" STUDS", 511, 500)) && Lacks(Flat("5'-9"), Flat("1", 505, 499, 1.5), Flat("\"", 506.5, 498.5, 1)));
        Check("... a figure further away, on another line, or that is no part of a fraction does not count", new[] { Flat("4\"", 509.5), Flat("5/8\"", 505, 496), Flat("101", 506.5), Flat("12", 506), Flat("2", 505.5), Flat("35\"", 506.5) }.All(p => Is(Read(Flat("9'-0"), p), 9, "9'-0\"")));
        Check("... and a fraction between two numbers belongs to the one before it", Is(Read(Up("9'-0", 500, 500), Up("3/4\"", 500, 507.5), Up("8'-2", 500, 514.5)), 9, "9'-0\""));
        TextPiece[] upsideDown = [Box("9'-7", 487.6, 516.2, 4.8, 13.4, 5.2), Box("1/2\"", 470.9, 516.2, 5, 15.2, 5.2)], atAngle = [Box("20' - 10", 503.8, 209.6, 2.5, 4.4, 10), Box("5/8\" (6367MM)", 507.7, 194.2, 2.5, 7.2, 19.6)],
            bracket = [Box("(20'-6", 345.8, 373.8, 3.1, 6.3, 9.4), Box("1/2\")", 350.4, 365.1, 2.9, 6.2, 7.5)], nextLine = [Box("45'-10", 848.3, 333.1, 2.6, 2.7, 9.7), Box("3/4\"", 852.6, 333.1, 2.7, 2.7, 6)];
        Check("a whole fraction beside its number is added where the text is upside down or at an angle, or where it stands on the next line", Is(Read(upsideDown), 9 + 7.5m / 12, "9'-7 1/2\"") && Is(Read(atAngle), 20 + 10.625m / 12, "20'-10 5/8\"")
            && Is(Read(bracket), 20 + 6.5m / 12, "20'-6 1/2\"") && Is(Read(nextLine), 45 + 10.75m / 12, "45'-10 3/4\"") && Is(Read(Flat("8'-6"), Flat("1/2\"", 500, 504)), 8 + 6.5m / 12, "8'-6 1/2\"") && Is(ClickedHeight.Read(nextLine, nextLine[1].At), 45 + 10.75m / 12, "45'-10 3/4\""));
        Check("... not one above it, further away or with words behind it", new[] { Flat("1/2\"", 500, 496), Flat("1/2\"", 504.5, 504), Flat("1/2\"", 500, 506.5), Flat("1/2\"", 490), Flat("5/8\" GWB", 500, 504), Flat("3/5\"", 500, 504) }.All(p => Is(Read(Flat("8'-6"), p), 8.5m, "8'-6\"")));
        // Boxes that lie over each other, as they stand in real drawings; the second is a tag printed over a dimension.
        TextPiece[] crowded = [Box("NG 26.50'", 259.6, 538.7, 3.1, 13.4, 9.9), Box("FG 39.10'", 256.3, 543.2, 3.1, 13, 9.7), Box("FG 38.10'", 253.9, 546.8, 3.1, 13, 9.7)],
            covered = [Box("2'-71", 562.9, 338.2, 2, 6.2, 3.3), Box("2\"", 567.8, 338.9, 2, 2.3, 3.3), Box("C.H. 9'-0\"", 566.1, 336.8, .9, 14.8, 2.7)], beside = [Up("8'-0\"", 500, 500), Up("9'-6\"", 502, 500)],
            slanted = [Box("4-2X4", 504.3, 507.1, 2.9, 8, 8), Box("6'-5", 506.9, 503.5, 2.6, 2.6, 5.5), Box("1", 505.9, 500.3, 1.9, 1.9, .9), Box("2\"", 507.2, 497.9, 1.9, 3.2, 2.8)];
        static bool Gives(TextPiece[] lines, int i, decimal feet) => new[] { lines, [.. lines.Reverse()] }.All(l => ClickedHeight.Read(l, lines[i].At) is { Choices: [var c, ..] } && Math.Abs(c.Feet - feet) < .0005m);
        Check("where the boxes of prints lie over each other the print in the middle of the click is read, whichever was drawn first", Gives(crowded, 0, 26.5m) && Gives(crowded, 1, 39.1m) && Gives(crowded, 2, 38.1m)
            && Gives(covered, 2, 9) && Gives(beside, 0, 8) && Gives(beside, 1, 9.5m) && Gives(slanted, 1, 6 + 5.5m / 12));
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

        // Every character is put on the sheet by itself, as some drawing programs do. PDFium then breaks lines in the middle and, when the line is slanted, leaves out the second of two equal characters.
        static (string Text, double X, double Y, double Turn, double Em) Put(string text, double turn, double along = 0, double across = 0, double em = 10, double left = 300)
        {
            double c = Math.Cos(turn * Math.PI / 180), s = Math.Sin(turn * Math.PI / 180);
            return (text, left + along * c - across * s, 300 + along * s + across * c, turn, em);
        }
        static double Width(char letter) => 10 * (letter switch { '\'' => .191, '"' => .355, '-' => .333, ' ' or '/' or '.' => .278, 'H' or 'D' => .722, 'A' or 'P' or 'Y' => .667, 'G' or 'O' => .778, 'T' => .611, _ => .556 });
        // The size in the font operator may be any number, because the matrix brings the letters to 10 points. PDFium measures with it all the same.
        static async Task<List<TextPiece>> Lettered(int font, bool form, params (string Text, double X, double Y, double Turn, double Em)[] prints)
        {
            var content = new System.Text.StringBuilder($"BT /F {font} Tf\n");
            foreach (var (text, left, bottom, turn, em) in prints)
            {
                double x = left, y = bottom, c = Math.Cos(turn * Math.PI / 180) * em / font, s = Math.Sin(turn * Math.PI / 180) * em / font;
                // Letters in braces are put on the sheet together.
                foreach (System.Text.RegularExpressions.Match part in System.Text.RegularExpressions.Regex.Matches(text, "{.+?}|."))
                {
                    string letters = part.Value.Trim('{', '}');
                    if (letters != " ") content.Append(FormattableString.Invariant($"{c:0.#######} {s:0.#######} {-s:0.#######} {c:0.#######} {x:0.###} {y:0.###} Tm ({letters}) Tj\n"));
                    x += letters.Sum(Width) / 10 * font * c; y += letters.Sum(Width) / 10 * font * s;
                }
            }
            content.Append("ET"); string page = form ? "/X Do" : content.ToString();
            string raw = "%PDF-1.4\n1 0 obj <</Type/Catalog/Pages 2 0 R>> endobj\n2 0 obj <</Type/Pages/Kids[3 0 R]/Count 1>> endobj\n"
                + "3 0 obj <</Type/Page/Parent 2 0 R/MediaBox[0 0 1000 700]/Contents 4 0 R/Resources<</Font<</F 5 0 R>>/XObject<</X 6 0 R>>>>>> endobj\n"
                + $"4 0 obj <</Length {page.Length}>> stream\n{page}\nendstream endobj\n5 0 obj <</Type/Font/Subtype/Type1/BaseFont/Helvetica/Encoding/WinAnsiEncoding>> endobj\n"
                + $"6 0 obj <</Type/XObject/Subtype/Form/BBox[0 0 1000 700]/Resources<</Font<</F 5 0 R>>>>/Length {content.Length}>> stream\n{content}\nendstream endobj\ntrailer <</Size 7/Root 1 0 R>>\n%%EOF\n";
            using var sheet = await Blueprint.Open(s => s.Write(System.Text.Encoding.ASCII.GetBytes(raw)));
            return sheet.Pieces(1).Lines;
        }
        var turns = new List<string>(); int[] angles = [0, 8, 20, 45, -35, 60, 70, 90, -65, -90];
        async Task Reads(int font, string wanted, params (string Text, double X, double Y, double Turn, double Em)[] prints)
        {
            string got = string.Join(" | ", (await Lettered(font, false, prints)).Select(l => l.Text)); if (got != wanted) turns.Add($"{prints[0].Turn}/{font}: {got} instead of {wanted}");
        }
        void AllRead(string name) { Check(name + string.Concat(turns.Select(t => " " + t)), turns.Count == 0); turns.Clear(); }
        string[] doubled = ["22'-11 5/8\"", "11'-0\"", "100", "HALL", "8'-8\"", "1111", "9'-11", "8'8\"", "5 5/8\"", "3.33", "300"];
        foreach (int font in new[] { 1, 40, 1000 }) foreach (int turn in angles) await Reads(font, string.Join(" | ", doubled), [.. doubled.Select((t, i) => Put(t, turn, left: 100 + 80 * i))]);
        // The marks of the inches are put on the sheet in another order, the second one last.
        foreach (int turn in new[] { 45, 60, -65 }) await Reads(40, "8''W", Put("8", turn), Put("'", turn, 5.56), Put("W", turn, 9.38), Put("'", turn, 7.47));
        AllRead("lettering that was put on the sheet character by character is read whole at every angle, also two equal characters beside each other");
        var once = await Lettered(40, false, Put("9'-11\"", 45)); var inside = await Lettered(40, true, Put("9'-11\"", 60));
        Check("... at their places, so that a click finds them, and in a drawing that was placed on the sheet as a whole", once is [{ } only] && Is(ClickedHeight.Read(once, only.At), 9 + 11m / 12, "9'-11\"") && only.W is > 17 and < 21 && only.H is > 20 and < 25 && only.At.Distance(new(304.8, 388.6)) < 1 && inside is [{ Text: "9'-11\"" }]);
        foreach (int font in new[] { 1, 40, 1000 }) foreach (int turn in angles)
        {
            foreach (string text in new[] { "69", "103", "2743", "20'-3", "9'-11", "8'-8", "HALL" }) foreach (double by in new[] { 0, font == 1 ? .1 : .3 }) await Reads(font, text, Put(text, turn), Put(text, turn, by, by));
            // A shadow, printed before each letter.
            double gone = 0; var shaded = new List<(string Text, double X, double Y, double Turn, double Em)>(); foreach (char c in "GOOD69") { shaded.Add(Put($"{c}", turn, gone + .4, -.4)); shaded.Add(Put($"{c}", turn, gone)); gone += Width(c); }
            await Reads(font, "GOOD69", [.. shaded]);
        }
        foreach (int turn in new[] { 45, 60, 70 }) await Reads(40, "6'-9", Put("6'-9", turn), Put("6'-9", turn, 1.5));
        // PDFium also leaves out a whole text that follows an equal one. That stays lost, but no single letter of it is put in.
        foreach (int turn in new[] { 60, -60 }) await Reads(1000, "8'", Put("{8'}{8'}", turn));
        // PDFium keeps both prints of a longer text. Neither of them loses a figure.
        foreach (int turn in new[] { 45, 60, -65 }) await Reads(40, "22'-11 5/8\" | 22'-11 5/8\"", Put("22'-11 5/8\"", turn), Put("22'-11 5/8\"", turn));
        AllRead("... and a text that is printed twice in one place, or with a shadow, is not doubled");
        double tail = "9'-0".Sum(Width); foreach (int turn in new[] { 70, -65 }) await Reads(40, "9'-0 | TYP", Put("9'-0", turn), Put("TYP", turn, tail + 2.5, em: 6));
        foreach (int turn in new[] { 45, 60, -65 })
        {
            await Reads(40, "9'-0 | 3", Put("9'-0", turn), Put("3", turn, tail + 2.5, 3)); await Reads(40, "9'-0 | 8'-0", Put("9'-0", turn), Put("8'-0", turn, tail + 7)); await Reads(40, "9'-0 | 10", Put("9'-0", turn), Put("10", turn, -11.12)); await Reads(40, "9 | 10", Put("9", turn), Put("10", turn, -14));
        }
        await Reads(40, "1", Put("1", 0), Put("1", 0, 0, -4));
        foreach (int turn in new[] { 85, 95, 60 }) await Reads(40, "9'-0 | TYP", Put("9'-0", 90), Put("TYP", 90, tail + .5) with { Turn = turn });
        AllRead("... while a smaller note, a raised figure, a word in another direction and a number before or farther behind it stay by themselves, and a figure below it is not put into the line");
        // Rules that no check above needs.
        Check("a row of figures lettered one by one is read where one of them stands a little lower, and where another number stands above it", 
            Read(Flat("2", 500, 500), Flat(".", 501.7, 500.9, 1), Flat("9", 502.8), Flat("0", 504.6), Flat("7", 503, 495.5)) is var dropped && Is(dropped, 2.9m / .3048m, "2.90 m")
            && Read(Flat("2", 500, 500), Flat(".", 501.7, 500.5, 1), Flat("9", 502.8), Flat("0", 504.6), Flat("3", 500, 496.7), Flat("1", 502.8, 496.7), Flat("0", 504.6, 496.7)) is var stacked && Is(stacked, 2.9m / .3048m, "2.90 m"));
        Check("a whole fraction printed over a number, straight beside one that runs at an angle, or behind one that has a top number already is not added to it", Is(Read(Flat("9'-0"), Flat("1/2\" [2.75]", 504)), 9, "9'-0\"")
            && Is(Read(Box("9'-0", 500, 500, 2.5, 7, 7), Box("1/2\"", 500, 506, 2.5, 6, 5)), 9, "9'-0\"") && Lacks(Flat("9'-0 3"), Flat("1/2\"", 500, 504)));
        Check("a note over the end of a number that runs up the sheet is not its fraction, and 3 over 4 in one square text is", Is(Read(Up("9'-0"), Flat("3/4\" PLYWOOD", 500, 494.5)), 9, "9'-0\"")
            && Is(Read(Up("9'-0"), Box("3 4\"", 500, 494.5, 1.6, 3, 3)), 9 + .75m / 12, "9'-0 3/4\""));
        Check("a figure to the right of a short number that runs up the sheet is not its fraction", Is(Read(Up("9'6"), Flat("34\"", 504.5)), 9.5m, "9'-6\""));
        Check("a figure that starts inside the box of a number with raised figures is its fraction", Is(Read(Box("9'-2", 500, 500, .8, 8, 2.4), Box("34\"", 504.3, 500, .8, 3, 1.5)), 9 + 2.75m / 12, "9'-2 3/4\""));
        Check("... and what stands behind or beside a complete fraction or its inch mark is no part of it", Is(Read(Flat("9'-2"), Flat("1", 504.2, 498.8, 1.6), Flat("2", 504.4, 501.2, 1.6), Flat("16", 506, 500, 1.6)), 9 + 2.5m / 12, "9'-2 1/2\"")
            && new[] { Flat("5\"", 508, 500, 2), Flat("2", 507.6, 501.2, 2), Flat("2", 505.6, 500.2, 2) }.All(p => Is(Read(Flat("9'-2"), Flat("34\"", 505, 500, 2), p), 9 + 2.75m / 12, "9'-2 3/4\"")) && Lacks(Flat("9'-2"), Flat("4\"", 505, 500.8, 2), Flat("2\"", 505.6, 498, 2)));
        Check("... and two figures of which the left one stands lower are no fraction", Is(Read(Flat("9'-2"), Flat("1", 504.2, 501.2, 1.6), Flat("2", 505.5, 498.8, 1.6)), 9 + 2m / 12, "9'-2\""));
        Check("... and a lower figure that starts under the inches is found, but an odd figure behind a number that has its top number already is not taken for more of it", Is(Read(Flat("10'-6"), Flat("3", 504, 498.9, 1.6), Flat("4\"", 501.9, 500.9, 1.6)), 10 + 6.75m / 12, "10'-6 3/4\"")
            && Lacks(Flat("9'-0 3"), Flat("5\" [2.75M]", 511, 500, 2)));
        Check("21316\" behind the feet is 2 13/16 inches, because there are no 21", Is(Read(Flat("8'-21316\"")), 8 + 2.8125m / 12, "8'-2 13/16\""));
        TextPiece sentence = Flat("9'-4 7/100\" AT THE TOP OF THE LOW STONE WALL AND 8'-0\" AT");
        Check("a number that cannot be read is said only when the click is on it or right beside it", Is(At(broken, -.28), 8.5m, "8'-6\"") && At(sentence, -.42).Said.StartsWith("\"7/100\"\" was read there", StringComparison.Ordinal)
            && At(sentence, -.05) is { Kind: ClickKind.Nothing, Choices.Count: 0, Said: "The click is on words. Click the number itself, or type the height yourself." });
        // The box of a line does not show which way it is read. The letters do.
        async Task<ClickedPrint[]> Clicked(string text, int turn, params double[] along)
        {
            // Another line, read the other way, comes first.
            var sheet = await Lettered(40, false, Put("{HAPPY DAY HAPPY DAY}", turn + 180, across: 60, left: 700), Put("{" + text + "}", turn)); double c = Math.Cos(turn * Math.PI / 180), s = Math.Sin(turn * Math.PI / 180);
            return [.. along.Select(a => ClickedHeight.Read(sheet, new(300 + a * c - 3.5 * s, 400 - a * s - 3.5 * c)))];
        }
        foreach (int turn in new[] { 0, 90, 180, -90, 45, 135, -45, -135 })
        {
            var ends = await Clicked("9'-0\" OH 12'-6\"", turn, 10, 53);
            if (ends is not [{ Choices: [{ Feet: 9 }, ..] }, { Choices: [{ Feet: 12.5m }, ..] }] || turn % 90 == 0 && ends.Any(r => r.Kind != ClickKind.Height)) turns.Add($"{turn}: {ends[0].Said} {ends[1].Said}");
            if (turn % 90 == 0 && await Clicked("HAPPY DAY 9'-0\"", turn, 72, 15) is var note && note is not [{ Height: 9 }, { Kind: ClickKind.Nothing }]) turns.Add($"{turn}: {note[0].Said} {note[1].Said}");
            if (turn % 90 == 0 && await Clicked("9'-4 7/100\" OH 8'-0\"", turn, 22, 78) is var cut && !(cut[0].Said.StartsWith("\"7/100\"\" was read there", StringComparison.Ordinal) && cut[1].Height == 8)) turns.Add($"{turn}: {cut[0].Said} {cut[1].Said}");
        }
        AllRead("of two numbers in one line the clicked one is taken, and a click on the words of a note is no click on its number, whichever way the line is read");
        bool Scanned(PagePart.Way way, double x, double y, Pt first, Pt second) => big.Pieces([new("9'-0\" OH 12'-6\"", x, y, 144, 20)], way) is var pieces
            && ClickedHeight.Recognized(pieces, first) is { Height: 9 } && ClickedHeight.Recognized(pieces, second) is { Height: 12.5m };
        Check("... also on a scanned page", Scanned(PagePart.Way.Upright, 100, 90, new(160, 250), new(203, 250)) && Scanned(PagePart.Way.Up, 28, 190, new(200, 276), new(200, 233)) && Scanned(PagePart.Way.Down, 28, 190, new(200, 224), new(200, 267)));
        // Two short numbers on end, side by side, come from the PDF library as one line when most of the sheet is lettered level. Its box is as wide as that of a level line, or as high as that of one number on end.
        foreach (int turn in new[] { 90, -90 })
            foreach (var (first, second, apart) in new (string, string, double)[] { ("8'", "9'", 17.7), ("8'", "9'", -17.7), ("8'-0\"", "9'-0\"", 10.5), ("8'-0\"", "9'-0\"", -10.5), ("10'-6\"", "9'-6\"", turn > 0 ? 10.5 : -10.5) })
            {
                var pair = await Lettered(40, false, Put("{HAPPY DAY HAPPY DAY HAPPY DAY HAPPY DAY HAPPY DAY HAPPY DAY HAPPY DAY HAPPY DAY HAPPY DAY}", 0, across: 90, left: 30), Put("{" + first + "}", turn), Put("{" + second + "}", turn, across: apart));
                double s = Math.Sin(turn * Math.PI / 180); bool single = pair.Any(l => l.Text.Contains(first, StringComparison.Ordinal) && l.Text.Contains(second, StringComparison.Ordinal));
                foreach (var (print, across) in new[] { (first, 0), (second, apart) })
                {
                    var read = ClickedHeight.Read(pair, new(300 - (across + 3.5) * s, 400 - print.Sum(Width) / 2 * s));
                    if (!single || read.Choices.FirstOrDefault()?.Print != print || print.Length == 2 && read.Height == null) turns.Add($"{turn}/{apart} {print}: {(single ? read.Said : "not one line")}");
                }
            }
        AllRead("of two short numbers on end, side by side, the clicked one comes first");
        TextPiece[] unknown = [new("8'-0\" 9'-6\"", new(300, 300), 7) { W = 7, H = 60 }];
        Check("a line on end whose direction is not known is read from the bottom up", Is(ClickedHeight.Read(unknown, new(300, 316)), 8, "8'-0\"") && Is(ClickedHeight.Read(unknown, new(300, 284)), 9.5m, "9'-6\""));
        TextPiece[] sideBySide = [new("10'-6\" 11'-6\"", new(300, 300), 7) { W = 18, H = 24, Run = new(20, -12) }];
        Check("two numbers on end side by side are told apart by their place across, also when their box is higher than wide", ClickedHeight.Read(sideBySide, new(293, 300)).Choices[0].Print == "10'-6\"" && ClickedHeight.Read(sideBySide, new(307, 300)).Choices[0].Print == "11'-6\"");
        Check("... and by the width of the box, not by its height", ClickedHeight.Read([new("8' 10'-6\"", new(300, 300), 7) { W = 18, H = 24, Run = new(20, -12) }], new(294.2, 300)).Choices[0].Print == "8'");
        Check("the degrees, minutes and seconds of an angle are no feet and inches", new[] { "24\u00b0 21' 09\"", "N38\u00b050'10\"E", "131\u02da42'", "6\u00ba 52'", "45\u00b0 30.5'", "71 \u00b0 10 ' 05.5 \"" }.All(t => Read(Flat(t)) is { Kind: ClickKind.Nothing, Choices.Count: 0 } angle && angle.Said.EndsWith("but not as a length. Look at the picture and type the height yourself.", StringComparison.Ordinal))
            && Is(On("24\u00b0 21' 09\" 8'-6\"", "8'-6\""), 8.5m, "8'-6\"") && Is(On("45\u00b0 9'-0\" HIGH", "9'-0\""), 9, "9'-0\"") && Is(On("9'-0\" 45\u00b0 30'", "9'-0\""), 9, "9'-0\""));
        Check("a digit right behind the foot mark that cannot be read as inches leaves no whole feet", new[] { "10'6X5'0", "19'6x19'0", "7'6'", "12'11'", "8'115", "8'9'-0\"" }.All(t => Read(Flat(t)) is { Height: null, Choices.Count: 0 }));
        ClickedPrint Under(string words, double x) => ClickedHeight.Read([new(words, new(300, 300), 7) { W = 76, H = 7 }, new("9'-0\"", new(300, 310), 7) { W = 24, H = 7 }], new(x, 300));
        Check("a line of words with a number in feet or inches that is not read gives no number of the next line", new[] { "6'0' ABOVE GRADE", "24° 21' SLOPE", "CEILING10'-03", "SCALE 1/4\" = 1'-0\"" }.All(t => Under(t, 268) is { Height: null, Choices.Count: 0 } && Under(t, 300) is { Height: null, Choices.Count: 0 }) && Under("DETAIL 'A1'", 300).Height == 9 && Under("BEDROOM", 300).Height == 9);
        // Three numbers on end that the PDF library hands over as 9'9'4 11', read from the bottom up: only the last one can be read.
        ClickedPrint Three(Pt run, double y) => ClickedHeight.Read([new("9'9'4 11'", new(300, 300), 5) { W = 6.5, H = 32.8, Run = run }], new(300, y));
        Check("a line on end whose letters show the way is not tried the other way round", Three(new(-18, -187), 314) is { Height: null, Choices.Count: 0 } && Three(new(-18, -187), 286).Height == 11 && Three(new(18, 187), 286) is { Height: null, Choices.Count: 0 } && Three(new(18, 187), 314).Height == 11);
        ClickedPrint Beside(string t, double share) => ClickedHeight.Read([Flat(t)], new(500 + (share - .5) * t.Length * 3 * .55, 500));
        Check("a number that is not read is no click on the number that runs into it", Beside("8'-0\"/7'6'", .8) is { Height: null, Choices.Count: 0 } && Beside("8'-0\"/7'6'", .1).Height == 8 && Beside("7'6'/8'-0\"", .2) is { Height: null, Choices.Count: 0 } && Beside("7'6'/8'-0\"", .9).Height == 8 && Beside("8'-0\"X10'6X5'0", .5) is { Height: null, Choices.Count: 0 });
        Check("both numbers of a size without spaces can be chosen, the clicked one first", new[] { ("3'-0\"x6'-8\"", 3m, 6m + 8 / 12m), ("10'x12'", 10, 12), ("3' - 0\"x7' - 0\"", 3, 7), ("12'-0\"×4'-6\"", 12, 4.5m) }.All(t =>
            Beside(t.Item1, .1) is { Kind: ClickKind.Choose, Choices.Count: 2 } l && l.Choices[0].Feet == t.Item2 && Beside(t.Item1, .9) is { Kind: ClickKind.Choose, Choices.Count: 2 } r && Math.Abs(r.Choices[0].Feet - t.Item3) < .0005m) && Read(Flat("RX8'-0\"")) is { Height: null, Choices.Count: 0 });
        Check("a fraction whose figures are stored together is read also when words follow, and a size behind the inches is none", Is(Read(Flat("7'-8 12\" R.O.")), 7 + 8.5m / 12, "7'-8 1/2\"") && Is(Read(Flat("9'-1 34\" A.F.F.")), 9 + 1.75m / 12, "9'-1 3/4\"") && Is(Read(Flat("8'-0 516\"CLG")), 8 + .3125m / 12, "8'-0 5/16\"")
            && Read(Flat("8'-0 12\" X 12\"")) is { Choices.Count: > 0 } size && size.Choices.All(c => c.Feet is 8 or 1) && Read(Flat("8'-6 24\" WIDE")).Choices.All(c => c.Feet is 8.5m or 2));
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
