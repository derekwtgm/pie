using System.Globalization;
namespace Drywall;

// Section 7 dimension-line recognition on drawn geometry (built here, so the expected answer
// is known exactly), plus a dump mode for real drawings.
public static class DimensionChecks
{
    // A vertical dimension line at x from y1 to y2 with architectural ticks at each mark.
    static IEnumerable<Seg> Line(double x, params double[] marks)
    {
        yield return new Seg(new(x, marks.Min()), new(x, marks.Max()));
        foreach (var y in marks) yield return new Seg(new(x - .7, y + .7), new(x + .7, y - .7));
    }
    static IEnumerable<Seg> Arrowed(double x, double y1, double y2)
    {
        yield return new Seg(new(x, y1), new(x, y2));
        foreach (var (y, s) in new[] { (y1, 1), (y2, -1) })
        {
            yield return new Seg(new(x, y), new(x - .4, y + s * 1.5), true);
            yield return new Seg(new(x, y), new(x + .4, y + s * 1.5), true);
        }
    }
    static PlacedText Turned(string text, double x, double y) => new(text, new(x, y), 1.2, 1.2, 4);
    static PlacedText Flat(string text, double x, double y) => new(text, new(x, y), 1.2, 1.2 * text.Length * .6, 1.2);

    // 0.2.3.7: decimals and separate fractions on dimension lines, ends named T/O or U/S something, and the height
    // below a structure.
    static void OtherForms(Action<string, bool> test)
    {
        foreach (var (text, feet) in new (string, decimal?)[]
        {
            ("2.46m", 2.46m / .3048m), ("3.00 m", 3m / .3048m), ("12.00 ft", 12m), ("9.5'", 9.5m),
            // Decimals without a unit, and lengths no room has.
            ("2.464", null), ("0.15 m", null), ("45.0 m", null), ("0.5'", null)
        }) test($"Dimension text {text} is {(feet is decimal f ? f.ToString("0.###", CultureInfo.InvariantCulture) + " ft" : "no length")}", Dimensions.Length(text) is var got && (got == null) == (feet == null) && Math.Abs((got ?? 0) - (feet ?? 0)) < .0001m);

        // 8'-0" at 12 units to the foot, floor at y=300 and ceiling at y=204.
        PlacedText[] ends = [Flat("MAIN FLOOR", 240, 300), Flat("U/S CLG", 240, 204)];
        decimal? Read(IEnumerable<Seg> strokes, params PlacedText[] texts) => Dimensions.Find(3, strokes.ToList(), [.. texts, .. ends]).Found.Where(f => f.Kind == DimensionKind.FloorToCeiling).Select(f => (decimal?)f.Feet).SingleOrDefault();

        // A fraction lettered as a text of its own: 7'-11 and 1/2", flat and turned, in one text and stacked.
        test("7'-11 with a separate 1/2\" beside it is 7'-11 1/2\"", Read(Line(100, 204, 300), new("7'-11", new(95, 252), 1.2, 3, 1.2), new("1/2\"", new(97.4, 252), .9, 1.4, .9)) == 7m + 11.5m / 12);
        test("A text that starts with a space does not lose the ones after it", Read(Line(100, 204, 300), new(" A1", new(20, 20), 1.2, 3, 1.2), new("7'-11", new(95, 252), 1.2, 3, 1.2), new("1/2\"", new(97.4, 252), .9, 1.4, .9)) == 7m + 11.5m / 12);
        test("The same turned on its side", Read(Line(100, 204, 300), new("7'-11", new(98, 252), 1.2, 1.2, 3), new("1/2\"", new(98, 249.6), .9, .9, 1.4)) == 7m + 11.5m / 12);
        test("And turned with the fraction stacked", Read(Line(100, 204, 300), new("7'-11", new(98, 252), 1.2, 1.2, 3), new("1", new(97.7, 249.8), .7, .7, .4), new("2", new(98.5, 249.8), .7, .7, .4)) == 7m + 11.5m / 12);
        test("A fraction farther along is another text", Read(Line(100, 204, 300), new("7'-11", new(98, 252), 1.2, 1.2, 3), new("1/2\"", new(98, 243), .9, .9, 1.4)) == 7m + 11m / 12);

        test("8'-0\" on one side of the line and 2.44 m nearer on the other: the feet and inches are read", Read(Line(100, 204, 300), Turned("8'-0\"", 97, 252), Turned("2.44 m", 101.5, 252)) == 8);
        test("2.44 m alone is read", Read(Line(100, 204, 300), Turned("2.44 m", 101.5, 252)) == decimal.Round(2.44m / .3048m, 6));

        // What the ends are called.
        foreach (var (text, kind) in new[]
        {
            ("T.O. CONCRETE SLAB", "Floor"), ("U/S GWB", "Ceiling"), ("U.S. TRUSS", "Structure"), ("U/S STEEL DECK", "Structure"), ("TRUSS BEARING", null), ("T/O JOISTS", "Structure"),
            ("T/O ROOF", null), ("T/O PARAPET", null), ("U/S BEAM", null), ("T/O WINDOW", null), ("U/S SOFFIT", null)
        }) test($"End word {text} is {kind ?? "no end of a room height"}", Dimensions.EndKind(text) == kind);

        // From a floor to an underside: the height below that structure, unless a floor lies between or the elevations say otherwise.
        (string Kind, string? Why) Deck(string deck, params PlacedText[] more) => Dimensions.Find(3, Line(100, 204, 300).ToList(), [Turned("8'-0\"", 98, 252), Flat("MAIN FLOOR 100'-0\"", 240, 300), Flat(deck, 240, 204), .. more]).Found.Select(f => (f.Kind, f.Note)).Single();
        var deck = Dimensions.Find(3, Line(100, 204, 300).ToList(), [Turned("8'-0\"", 98, 252), Flat("MAIN FLOOR", 240, 300), Flat("U/S DECK", 240, 204)]).Found;
        test("Floor to U/S DECK is a structure height above the floor", Dimensions.Notes(3, "S", deck).SingleOrDefault() is { Surface: "Structure AFF", Feet: 8 });
        test("With elevations that agree as well", Deck("U/S DECK 108'-0\"").Kind == DimensionKind.FloorToStructure);
        test("Not with elevations that disagree", Deck("U/S DECK 122'-0\"").Kind == DimensionKind.Unlabelled);
        test("Nor with an elevation of its own that is not 8 ft over a floor without one", Dimensions.Find(3, Line(100, 204, 300).ToList(), [Turned("8'-0\"", 98, 252), Flat("MAIN FLOOR", 240, 300), Flat("U/S DECK 22'-6\"", 240, 204)]).Found.Single() is { Kind: DimensionKind.Unlabelled, Note: "the elevations at its ends are 22.5 ft apart, not 8'-0\"" });
        test("Not past another floor", Deck("U/S DECK", Flat("SECOND FLOOR", 240, 250)) is { Kind: DimensionKind.Unlabelled, Why: "it runs past \"SECOND FLOOR\"" });

        // The markers at the ends of a dimension in metres, or one word at both ends.
        HeightNote Level(string name, decimal metres, double y) => new(3, "Level", metres / .3048m, name, "") { At = new(240, y), Datum = true, Level = name, Unit = Vertical.MetresOrFeet };
        string Storey(string text, string low, string high, params HeightNote[] marks) => Dimensions.Find(3, Line(100, 204, 300).ToList(), [Turned(text, 98, 252), Flat(low, 240, 300), Flat(high, 240, 204)], marks).Found.Single().Kind;
        test("11.08m beside LEVEL 1 11.07 and LEVEL 2 13.81 is an elevation, not the storey between them", Storey("11.08m", "LEVEL 1", "LEVEL 2", Level("LEVEL 1", 11.07m, 300), Level("LEVEL 2", 13.81m, 204)) == DimensionKind.Unlabelled);
        test("2.74m between them is the storey", Storey("2.74m", "LEVEL 1", "LEVEL 2", Level("LEVEL 1", 11.07m, 300), Level("LEVEL 2", 13.81m, 204)) == DimensionKind.FloorToFloor);
        test("16.3m beside LEVEL 1, read with it as one line, is its elevation too", Storey("16.3m", "LEVEL 1", "LEVEL 2", new HeightNote(3, "Level", 16.3m / .3048m, "LEVEL 1 16.3m", "") { At = new(240, 300), Level = "LEVEL 1" }, Level("LEVEL 2", 19.34m, 204)) == DimensionKind.Unlabelled);
        test("A dimension that differs a little from its levels is kept, half a foot more is not", Storey("9'-3\"", "LEVEL 1", "LEVEL 2", Level("LEVEL 1", 0, 300), Level("LEVEL 2", 9m * .3048m, 204)) == DimensionKind.FloorToFloor && Storey("9'-9\"", "LEVEL 1", "LEVEL 2", Level("LEVEL 1", 0, 300), Level("LEVEL 2", 9m * .3048m, 204)) == DimensionKind.Unlabelled);
        test("So is 9'-0\" where the markers turn out to be in feet", Storey("9'-0\"", "LEVEL 1", "LEVEL 2", Level("LEVEL 1", 11.07m, 300), Level("LEVEL 2", 20.07m, 204)) == DimensionKind.FloorToFloor);
        test("Between FLOOR and FLOOR nothing says that it is a storey", Storey("8'-0\"", "FLOOR", "FLOOR") == DimensionKind.Unlabelled && Storey("8'-0\"", "MAIN FLOOR", "UPPER FLOOR") == DimensionKind.FloorToFloor);

        // 0.2.3.6, unguarded until now.
        HeightNote roof = new(3, "Level", 8, "ROOF", "") { At = new(150, 204), Datum = true, Level = "ROOF" };
        PlacedText[] marked = [Turned("8'-0\"", 98, 252), Flat("MAIN FLOOR", 240, 300), Flat("ROOF", 150, 204), Flat("TOP PLATE", 240, 204)];
        test("ROOF nearer to the end than TOP PLATE is another line, but not where it is a level marker", Dimensions.Find(3, Line(100, 204, 300).ToList(), marked).Found.Single().Kind == DimensionKind.Unlabelled
            && Dimensions.Find(3, Line(100, 204, 300).ToList(), marked, [roof]).Found.Single().Kind == DimensionKind.FloorToPlate);
        PlacedText T(string text, double y, double h, double w = 2.7) => new(text, new(98, y), 2.7, w, h);
        PlacedText[] split = [T("3' -", 256.5, 4.7), T("6\"", 252, 2.4)];
        test("Separate characters of one size are one turned value; a larger figure in the column is not part of it", Dimensions.JoinTurned([.. split, T("1", 260.2, 1)]).Single().Text == "13'-6\"" && Dimensions.JoinTurned([.. split, T("1", 260.2, 1, 4)]).Count == 2);
    }

    public static void Run(Action<string, bool> test)
    {
        OtherForms(test);
        // Length lettering.
        test("Dimension text 8'-0\" is 8 ft", Dimensions.Length("8'-0\"") == 8);
        test("Dimension text 9'-1 1/2\" is 9.125 ft", Dimensions.Length("9'-1 1/2\"") == 9.125m);
        test("Dimension text 8'6 is 8.5 ft", Dimensions.Length("8'6") == 8.5m);
        test("Dimension text 2438 is 2438 mm", Dimensions.Length("2438") == decimal.Round(2438 / 304.8m, 6));
        test("Dimension text 2 743 is 2743 mm", Dimensions.Length("2 743") == decimal.Round(2743 / 304.8m, 6));
        test("Dimension text 12 (too small for mm, no foot mark) is not a length", Dimensions.Length("12") == null);
        test("Dimension text 8'-13\" is refused", Dimensions.Length("8'-13\"") == null);
        test("Dimension text A301 is not a length", Dimensions.Length("A301") == null);

        // Datum words, including OCR candidates.
        test("End word U/S CLG is a ceiling", Dimensions.EndKind("U/S CLG") == "Ceiling");
        test("End word IJ/S CEILING (OCR) is a ceiling", Dimensions.EndKind("IJ/S CEILING") == "Ceiling");
        test("End word TIO PLATE (OCR) is a plate", Dimensions.EndKind("TIO PLATE") == "Plate");
        test("End word T/O SLAB is a floor", Dimensions.EndKind("T/O SLAB") == "Floor");
        test("End word LEVEL 2 is a floor", Dimensions.EndKind("LEVEL 2 102.450") == "Floor");
        test("End word U/S JOIST is structure", Dimensions.EndKind("U/S JOIST") == "Structure");
        test("End word KITCHEN is not a datum", Dimensions.EndKind("KITCHEN") == null);

        // A section: floor at y=300, ceiling at y=204 (8 ft at 12 units per ft), plate at 192 (9 ft).
        double upf = 12;
        var strokes = Line(100, 300, 300 - 8 * upf, 300 - 9 * upf).ToList();
        strokes.AddRange([new Seg(new(100, 300), new(220, 300)), new Seg(new(100, 204), new(220, 204)), new Seg(new(100, 192), new(220, 192))]);
        var texts = new List<PlacedText>
        {
            Turned("8'-0\"", 98, 252), Turned("1'-0\"", 98, 198),
            Flat("T/O FIN. FLOOR", 240, 300), Flat("U/S CLG", 240, 204), Flat("T/O PLATE", 240, 192),
        };
        var (found, stages) = Dimensions.Find(3, strokes, texts);
        test("Section: two spans with text found on one chain", found.Count == 2 && found.Select(f => f.Chain).Distinct().Count() == 1 && stages.Ticks == 3);
        var clg = found.SingleOrDefault(f => f.Feet == 8);
        test("Section: 8'-0\" span is floor to ceiling", clg is { Kind: DimensionKind.FloorToCeiling, Terminators: "tick/tick" } && clg.Span == 96);
        test("Section: both spans imply 12 units per ft and agree", found.All(f => Math.Abs(f.UnitsPerFoot - 12) < 1e-9 && f.Scale == "Consistent"));
        test("Section: the 1'-0\" span runs ceiling to plate, not from the floor", found.Single(f => f.Feet == 1).Kind == DimensionKind.Unlabelled);
        var notes = Dimensions.Notes(3, "BUILDING SECTION", found).ToList();
        test("Section: one ceiling height note of 8 ft read by dimension line (Plate and Floor to floor for the other kinds)", notes.Count == 1 && notes[0] is { Surface: "Ceiling", Feet: 8, Method: Dimensions.Method, At: not null });
        test("Section: the note keeps what both ends are", notes[0].Line.Contains("FLOOR") && notes[0].Line.Contains("U/S CLG"));

        // 0.2.3.4: end labels that print elevations must differ by the dimension (8'-0" here).
        var single = Line(100, 300, 204).ToList();
        VerticalDimension One(params PlacedText[] labels) => Dimensions.Find(3, single, [Turned("8'-0\"", 98, 252), .. labels]).Found.Single();
        var agree = One(Flat("MAIN FLOOR 100'-0\"", 240, 300), Flat("T/O PLATE 108'-0\"", 240, 204));
        test("Labels 100'-0\" and 108'-0\" agree with 8'-0\": floor to plate", agree.Kind == DimensionKind.FloorToPlate && agree.TopLabel!.Contains("108"));
        var wrong = One(Flat("MAIN FLOOR 100'-0\"", 240, 300), Flat("T/O PLATE 115'-10\"", 240, 204));
        test("Labels 15'-10\" apart are not used for an 8'-0\" dimension", wrong.Kind == DimensionKind.Unlabelled && wrong.TopLabel == null && wrong.Note!.Contains("15.83 ft"));
        test("A dimension with disagreeing labels gives no height note", !Dimensions.Notes(3, "S", [wrong]).Any());
        var further = One(Flat("MAIN FLOOR 100'-0\"", 240, 300), Flat("T/O PLATE 115'-10\"", 200, 204), Flat("T/O PLATE 108'-0\"", 240, 204));
        test("The nearest label disagrees, the next one agrees: the agreeing pair is used", further.Kind == DimensionKind.FloorToPlate && further.TopLabel!.Contains("108"));
        var bare = One(Flat("MAIN FLOOR", 240, 300), Flat("T/O PLATE 115'-10\"", 240, 204));
        test("Only one label prints an elevation: labels kept as before", bare.Kind == DimensionKind.FloorToPlate);

        // 0.2.3.6: words lettered beside a dimension say what it measures.
        test("Control: 8'-0\" between a floor and a plate sets the plate", One(Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE", 240, 204)).Kind == DimensionKind.FloorToPlate);
        foreach (var said in new[] { "WINDOW HEIGHT TYP.", "WINDOW SILL HEIGHT", "DOOR HEAD", "R.O. OPENING", "GUARD HT", "HANDRAIL", "COUNTER HEIGHT", "PARAPET", "TILE", "MILLWORK", "R.O.", "KNEE WALL", "HALF WALL", "BULKHEAD", "GRAB BAR" })
            test($"8'-0\" lettered \"{said}\" is not a plate height although it ends at both labels",
                One(Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE", 240, 204), Turned(said, 101, 252)) is { Kind: DimensionKind.Unlabelled } purpose && purpose.Purpose == said && !Dimensions.Notes(3, "S", [purpose]).Any());
        test("\"14 RISERS\" counts the stair between two floors: still floor to floor", One(Flat("MAIN FLOOR", 240, 300), Flat("UPPER FLOOR", 240, 204), Turned("14 RISERS", 101, 252)).Kind == DimensionKind.FloorToFloor);
        test("\"CEILING HEIGHT\" beside it is no such word", One(Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE", 240, 204), Turned("CEILING HEIGHT", 101, 252)).Kind == DimensionKind.FloorToPlate);
        test("Window words farther along the line, or lettered level, belong to something else", One(Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE", 240, 204), Turned("WINDOW HEIGHT", 101, 215), Flat("WINDOW", 101, 252)).Kind == DimensionKind.FloorToPlate);
        // The value of a level lettered under its name counts like one in the same text.
        HeightNote Mark(string surface, decimal feet, double y) => new(3, surface, feet, "marker", "") { At = new(240, y), Datum = true };
        VerticalDimension Marked(decimal plate) => Dimensions.Find(3, single, [Turned("8'-0\"", 98, 252), Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE", 240, 204)], [Mark("Level", 0m, 300), Mark("Plate", plate, 204)]).Found.Single();
        test("Levels marked 8'-0\" apart prove an 8'-0\" plate", Marked(8m).Kind == DimensionKind.FloorToPlate);
        test("Levels marked 8'-1 1/8\" apart refuse it", Marked(8m + 1.125m / 12) is { Kind: DimensionKind.Unlabelled, TopLabel: null });
        test("BASEMENT names a floor where it is lettered as a level marker, and only there", new[] { true, false }.Select(marked => Dimensions.Find(3, single, [Turned("8'-0\"", 98, 252), Flat("BASEMENT", 240, 300), Flat("TOP PLATE", 240, 204)],
            marked ? [Mark("Level", 92m, 300) with { Level = "BASEMENT" }] : []).Found.Single().Kind).SequenceEqual([DimensionKind.FloorToPlate, DimensionKind.Unlabelled]));
        test("A plate height with a tolerance is approximate", Dimensions.Notes(3, "", Dimensions.Find(3, single, [Turned("8'-0\" +/-", 98, 252), Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE", 240, 204)]).Found).Single() is { Feet: 8m, Approximate: true });
        // Two values between the same two labels: at most one is right.
        List<Seg> rival = [.. single, .. Line(140, 300, 205.2)];
        PlacedText[] both = [Turned("8'-0\"", 98, 252), Turned("7'-6\"", 138, 252), Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE", 240, 204.6)];
        test("Control: each dimension alone would be read", Dimensions.Find(3, [.. Line(140, 300, 205.2)], both[1..]).Found.Single().Kind == DimensionKind.FloorToPlate);
        test("Two different values between the same two labels: neither is used", Dimensions.Find(3, rival, both).Found is { Count: 2 } two2 && two2.All(f => f.Kind == DimensionKind.Unlabelled));
        test("Unless the levels' own elevations prove one", Dimensions.Find(3, rival, both, [Mark("Level", 0m, 300), Mark("Plate", 8m, 204.6)]).Found.Where(f => f.Kind == DimensionKind.FloorToPlate).Select(f => f.Feet).SequenceEqual([8m]));
        test("The upper line of a plate's name (SECOND FLOOR TOP) is no floor", Dimensions.EndKind("SECOND FLOOR TOP") == null && Dimensions.EndKind("SECOND FLOOR") == "Floor");
        // The label nearest to the end names the line.
        test("A roof peak nearer to the end than a plate label is the line measured to", One(Flat("MAIN FLOOR", 240, 300), Flat("ROOF PEAK", 150, 204), Flat("TOP PLATE", 240, 204)).Kind == DimensionKind.Unlabelled);
        test("A sentence that mentions a plate names no line", One(Flat("MAIN FLOOR", 240, 300), Flat("TOP PLATE PROVIDED, WITH HOLD-DOWNS", 240, 204)).Kind == DimensionKind.Unlabelled);

        // Characters lettered as separate texts, turned: 13'-6 3/4" reads from the bottom up.
        PlacedText T(string text, double y, double h) => new(text, new(98, y), 2.7, 2.7, h);
        PlacedText[] apart = [T("1", 260, 1), T("3' -", 256.5, 4.7), T("6", 252, 1.8), T("3", 249, 1.7), T("/", 247.4, 1.1), T("4", 245.9, 1.8), T("\"", 244.2, .9)];
        test("A turned value in separate characters is read whole (13'-6 3/4\")", Dimensions.JoinTurned(apart).Single() is { Text: "13'-6 3/4\"" } whole && Dimensions.Length(whole.Text) == 13m + 6.75m / 12);
        test("A value whose inches are missing is refused, not read as whole feet", Dimensions.Length("3' -") == null && Dimensions.JoinTurned([apart[1]]).Single().Text == "3' -");
        test("Characters far away along the same line do not join it", Dimensions.JoinTurned([.. apart, T("1", 300, 1), T("2\"", 200, 3)]).Count == 3);
        test("Such a value sets its dimension line", Dimensions.Find(3, Line(100, 300, 137.25).ToList(), [.. apart, Flat("MAIN FLOOR", 240, 300)]).Found.SingleOrDefault()?.Feet == 13m + 6.75m / 12);
        test("Inches and fraction run together: 8'-111/2\" is 8'-11 1/2\", and 8'-11\" stays", Dimensions.Length("8'-111/2\"") == 8m + 11.5m / 12 && Dimensions.Length("1'-01/2\"") == 1m + .5m / 12 && Dimensions.Length("8'-11\"") == 8m + 11m / 12);
        test("A tolerance leaves the value: 10'-6\" +/-", Dimensions.Length("10'-6\" +/-") == 10.5m && Dimensions.Length("±2674") == decimal.Round(2674 / 304.8m, 6));

        // Room heights stacked storey over storey on a section (12 units to the foot): 9'-0" rooms, floors 1'-6" thick.
        List<VerticalDimension> Storeys(double thick, string lower = "MAIN FLOOR", params PlacedText[] more) => Dimensions.Find(3, [.. Line(100, 400, 292), .. Line(100, 292 - thick * 12, 184 - thick * 12)],
            [Turned("9'-0\"", 98, 346), Turned("9'-0\"", 98, 238 - thick * 12), Flat(lower, 180, 400), .. more]).Found;
        List<HeightNote> Stack(List<VerticalDimension> f) => Dimensions.Stacked(3, "BUILDING SECTION", f).ToList();
        test("Two 9'-0\" rooms with a floor's thickness between them are ceiling heights", Stack(Storeys(1.5)) is { Count: 2 } rooms && rooms.All(n => n is { Surface: "Ceiling", Feet: 9m }));
        test("With 2'-6\" between them (window heads) they are not", Stack(Storeys(2.5)).Count == 0);
        test("Nor with 9 inches, which ticks alone make up on small scales", Stack(Storeys(.75)).Count == 0);
        test("Nor when the storeys touch (floor to floor)", Stack(Storeys(0)).Count == 0);
        test("Nor without a named floor", Stack(Storeys(1.5, "KITCHEN")).Count == 0);
        test("Nor when one of them runs from floor to floor", Stack(Storeys(1, "MAIN FLOOR", Flat("UPPER FLOOR", 180, 292))).Count == 0);
        // Any stack, from the lowest room up: room height, floor over it, and how the value is lettered.
        List<HeightNote> Pile(string text, params (double Feet, double Gap)[] rooms)
        {
            var strokes = new List<Seg>(); var words = new List<PlacedText> { Flat("MAIN FLOOR", 180, 700) }; double y = 700;
            foreach (var (feet, gap) in rooms)
            {
                strokes.AddRange(Line(100, y, y - feet * 12)); words.Add(Turned(string.Format(CultureInfo.InvariantCulture, text, (int)feet), 98, y - feet * 6)); y -= (feet + gap) * 12;
            }
            return Stack(Dimensions.Find(3, strokes, words).Found);
        }
        test("Control: 9'-0\" and 8'-0\" stacked are two ceiling heights; with +/- both are approximate", Pile("{0}'-0\"", (9, 1.5), (8, 0)) is { Count: 2 } sure && sure.All(n => !n.Approximate) && Pile("{0}'-0\" +/-", (9, 1.5), (8, 0)) is { Count: 2 } about && about.All(n => n.Approximate));
        test("A 6'-0\" or a 15'-0\" dimension makes no stack", Pile("{0}'-0\"", (9, 1.5), (6, 0)).Count == 0 && Pile("{0}'-0\"", (9, 1.5), (15, 0)).Count == 0);
        test("Dimensions that touch another one are storeys, also under a gap", Pile("{0}'-0\"", (9, 1.5), (9, 0), (9, 0)).Count == 0);
        test("A dimension that ends at a named line is left to the label rules", Stack(Storeys(1.5, "MAIN FLOOR", Flat("ROOF TRUSS U/S STRUCTURE", 180, 166))).Count == 1);
        test("A dimension that is not to scale makes no stack", Dimensions.Stacked(3, "", Storeys(1.5).Select(f => f with { Scale = "Inconsistent" }).ToList()).Count() == 0);
        test("Nor a door height in the stack", Stack(Storeys(1.5, "MAIN FLOOR", Turned("DOOR HEAD", 101, 346))).Count == 0);

        // An overall dimension beside the chain must equal the parts.
        var withOverall = strokes.Concat(Line(110, 300, 192)).ToList();
        var (all, _) = Dimensions.Find(3, withOverall, [.. texts, Turned("9'-0\"", 108, 246)]);
        test("Chain parts 8'-0\" + 1'-0\" add up to the overall 9'-0\"", Dimensions.ChainChecks(all).Any(n => n.StartsWith("chain adds up")));
        var (bad, _) = Dimensions.Find(3, withOverall, [.. texts, Turned("9'-6\"", 108, 246)]);
        test("A 9'-6\" overall against 8'-0\" + 1'-0\" is reported, not corrected", Dimensions.ChainChecks(bad).Any(n => n.StartsWith("chain does not add up")) && bad.Any(f => f.Feet == 9.5m));
        test("The mismatching overall is marked inconsistent with the scale around it", bad.Single(f => f.Feet == 9.5m).Scale == "Inconsistent");
        test("An inconsistent dimension never becomes a height note", Dimensions.Notes(3, "S", bad.Select(f => f with { Kind = DimensionKind.FloorToCeiling })).All(n => n.Feet != 9.5m));

        // Arrowheads instead of ticks; metric lettering.
        var metric = Arrowed(400, 600, 600 - 2743 / 304.8 * upf).ToList();
        var (m, _) = Dimensions.Find(1, metric, [Turned("2743", 398, 580), Flat("FIN. FLOOR", 450, 600), Flat("U/S GWB", 450, 600 - 2743 / 304.8 * upf)]);
        test("Arrowed metric dimension found with its value", m.Count == 1 && m[0] is { Terminators: "arrow/arrow", Kind: DimensionKind.FloorToCeiling } && Math.Abs(m[0].Feet - 2743 / 304.8m) < .0001m);
        test("A lone dimension's scale is left unchecked, not assumed", m[0].Scale == "Unchecked");

        // Things that are not dimensions.
        var (none, d0) = Dimensions.Find(1, [new Seg(new(50, 50), new(50, 150)), new Seg(new(60, 50), new(60, 150))], [Turned("8'-0\"", 48, 100)]);
        test("A wall line with no terminators is not a dimension", none.Count == 0 && d0.Lines == 2 && d0.Spans == 0);
        var (far, _) = Dimensions.Find(1, Line(100, 300, 204).ToList(), [Turned("8'-0\"", 160, 252)]);
        test("Text far from the line is not its value", far.Count == 0);
        var (outside, _) = Dimensions.Find(1, Line(100, 300, 204).ToList(), [Turned("8'-0\"", 99, 330)]);
        test("Text beyond the span's ends is not its value", outside.Count == 0);
        var (word, _) = Dimensions.Find(1, Line(100, 300, 204).ToList(), [Turned("A301", 99, 252)]);
        test("A sheet number beside a span is not a value", word.Count == 0);
        var (two, _) = Dimensions.Find(1, Line(100, 300, 204).Concat(Line(104, 300, 204)).ToList(), [Turned("8'-0\"", 102, 252)]);
        test("One text is the value of one span only", two.Count == 1);
        var shuffled = strokes.AsEnumerable().Reverse().ToList();
        test("Same result in any stroke order", Dimensions.Find(3, shuffled, texts.AsEnumerable().Reverse().ToList()).Found.Select(f => (f.Feet, f.Kind, f.Scale)).Order().SequenceEqual(found.Select(f => (f.Feet, f.Kind, f.Scale)).Order()));
        // Two drawing regions at different scales are each consistent within themselves.
        var big = Line(700, 900, 900 - 8 * 24, 900 - 9 * 24).ToList();
        var (regions, _) = Dimensions.Find(3, [.. strokes, .. big], [.. texts, Turned("8'-0\"", 698, 804), Turned("1'-0\"", 698, 888 - 8 * 24 + 1)]);
        test("Two regions at 12 and 24 units per ft are calibrated separately", regions.Count(f => f.Scale == "Consistent") == 4);

        // OCR candidates (section 8): suggestions only; the raw text is kept.
        string[] Sug(string raw) => OcrCandidates.For(raw).Select(c => c.Suggested).ToArray();
        test("OCR candidate TIO PLATE -> T/O PLATE", Sug("TIO PLATE").Contains("T/O PLATE"));
        test("OCR candidate IJ/S CLG -> U/S CLG", Sug("IJ/S CLG").Contains("U/S CLG"));
        test("OCR candidate 124-0' -> 124'-0\"", Sug("124-0'").Contains("124'-0\""));
        test("OCR candidate 9-O -> 9'-0\"", Sug("9-O").Contains("9'-0\""));
        test("OCR candidate 8'6 -> 8'-6\"", Sug("8'6").Contains("8'-6\""));
        test("OCR candidate 3O50 -> 3050", Sug("3O50").Contains("3050"));
        test("OCR candidates keep the raw text", OcrCandidates.For("TIO PLATE").All(c => c.Raw == "TIO PLATE"));
        test("Clean text has no OCR candidates", Sug("8'-0\"").Length == 0 && Sug("T/O PLATE").Length == 0);
    }

    public static async Task Debug(string file, int p)
    {
        using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
        var (lines, _) = doc.Pieces(p);
        foreach (var l in lines) Console.WriteLine($"TXT\t{l.At.X:0.#}\t{l.At.Y:0.#}\t{l.Size:0.##}\t{l.W:0.#}x{l.H:0.#}\t{l.Text}\t{Dimensions.Length(l.Text)}");
        var (strokes, _) = doc.Strokes(p);
        foreach (var g in strokes.Where(s => s.Length > 2 && Math.Abs(s.Dx) <= .02 * s.Length).OrderBy(s => s.A.X).Take(4000)) Console.WriteLine($"V\t{g.A.X:0.##}\t{Math.Min(g.A.Y, g.B.Y):0.#}\t{Math.Max(g.A.Y, g.B.Y):0.#}");
        foreach (var g in strokes.Where(s => s.Length is > .25 and <= 4.5 && Math.Abs(s.Dx) > .02 * s.Length && Math.Abs(s.Dy) > .02 * s.Length).Take(4000)) Console.WriteLine($"S\t{g.A.X:0.##}\t{g.A.Y:0.##}\t{g.B.X:0.##}\t{g.B.Y:0.##}\t{g.Filled}");
    }

    // Dimension diagnostics per page of real drawings: one line per page with the stage counts,
    // then one line per dimension found. Tab separated.
    public static async Task Dump(IEnumerable<string> files)
    {
        Console.WriteLine("file\tpage\tsheet\tstrokes\tvertical\tticks\tarrows\tlines\tspans\twithtext\tconsistent\tinconsistent\tlabelled\ttruncated");
        foreach (var file in files)
        {
            using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
            for (int p = 1; p <= doc.Count; p++)
            {
                var (lines, text) = doc.Pieces(p);
                var (strokes, truncated) = doc.Strokes(p);
                var placed = lines.Select(l => new PlacedText(l.Text, l.At, l.Size, l.W, l.H)).ToList();
                var (found, d) = Dimensions.Find(p, strokes, placed);
                string sheet = Vertical.SheetType(text);
                Console.WriteLine($"{Path.GetFileName(file)}\t{p}\t{sheet}\t{d.Strokes}\t{d.Vertical}\t{d.Ticks}\t{d.Arrows}\t{d.Lines}\t{d.Spans}\t{d.WithText}\t{d.Consistent}\t{d.Inconsistent}\t{d.Labelled}\t{truncated}");
                foreach (var f in found)
                    Console.WriteLine($"DIM\t{Path.GetFileName(file)}\t{p}\t{f.Text}\t{f.Feet:0.###}\t{f.Kind}\t{f.Scale}\t{f.UnitsPerFoot:0.###}\t{f.Terminators}\t{f.BottomLabel}\t{f.TopLabel}\t{f.X:0.#}\t{f.Top:0.#}\t{f.Bottom:0.#}");
                foreach (var n in Dimensions.ChainChecks(found)) Console.WriteLine($"CHAIN\t{Path.GetFileName(file)}\t{p}\t{n}");
            }
        }
    }
}

public static class QualityChecks
{
    public static async Task Dump(IEnumerable<string> files)
    {
        foreach (var file in files)
        {
            try
            {
                using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
                for (int p = 1; p <= doc.Count; p++)
                {
                    var (_, text) = doc.Pieces(p);
                    int chars = text.Count(c => !char.IsWhiteSpace(c));
                    var q = PageQuality.Classify(text, chars < 40 ? doc.Strokes(p).Strokes.Count : 0, chars < 1500 ? doc.ImageCoverage(p) : 0);
                    Console.WriteLine($"{file}\t{p}\t{q.Kind}\t{q.Characters}\t{q.Unreadable:0.###}\t{q.DrawingWords}\t{q.Why}");
                }
            }
            catch (Exception e) { Console.WriteLine($"{file}\t0\tERROR\t{e.Message}"); }
        }
    }

    public static void Run(Action<string, bool> test)
    {
        var good = PageQuality.Classify("FLOOR PLAN - LEVEL 2\nBEDROOM 2\n9'-0\" CLG\nSCALE 1/4\" = 1'-0\"", 0);
        test("Page quality: a normal plan is a readable text layer", good is { Kind: PageQuality.Good, NeedsOcr: false });
        test("Page quality: no text and many strokes is outlined lettering, sent to OCR", PageQuality.Classify("", 12000) is { Kind: PageQuality.Outlined, NeedsOcr: true });
        test("Page quality: no text and few strokes is an image or blank, sent to OCR", PageQuality.Classify(" \n ", 10) is { Kind: PageQuality.Image, NeedsOcr: true });
        var pua = new string('\uE012', 200) + " FLOOR";
        test("Page quality: private-use characters make a corrupted layer", PageQuality.Classify(pua, 0) is { Kind: PageQuality.Corrupted, NeedsOcr: true });
        var shifted = string.Concat(Enumerable.Repeat("Iorru Sodq Ehgurrp Fhlolqj Zdoo ", 20));
        test("Page quality: scrambled font mapping (no drawing words) is corrupted", PageQuality.Classify(shifted, 0).Kind == PageQuality.Corrupted);
        test("Page quality: a schedule of numbers is not called corrupted", PageQuality.Classify(string.Concat(Enumerable.Repeat("101 2743 3050 102 2438 ", 40)), 0).Kind == PageQuality.Good);
        test("Page quality: a title block alone over heavy linework is sparse, sent to OCR", PageQuality.Classify("A2.1", 40000) is { Kind: PageQuality.Sparse, NeedsOcr: true });
        test("Page quality: a short note page with little linework is fine", PageQuality.Classify("NOTES", 100).Kind == PageQuality.Good);
        test("Page quality: a scan covered by an image with a typed title block is sent to OCR", PageQuality.Classify("A2.1 FLOOR PLAN PROJECT 2019", 0, .93) is { Kind: PageQuality.Overlay, NeedsOcr: true });
        test("Page quality: a vector sheet with a small logo image is fine", PageQuality.Classify("A2.1 FLOOR PLAN PROJECT 2019", 0, .02).Kind == PageQuality.Good);
        test("Page quality: a full text sheet over a background image is not sent to OCR", PageQuality.Classify(string.Concat(Enumerable.Repeat("FLOOR PLAN LEVEL 2 BEDROOM 9'-0\" CLG ", 60)), 0, .9).Kind == PageQuality.Good);
    }
}

public static class ReadingChecks
{
    public static void Run(Action<string, bool> test)
    {
        HeightNote N(int page, string surface, decimal feet, string line, double x = 10, double y = 10, string? unit = null) =>
            new(page, surface, feet, line, "FLOOR PLAN") { At = new Pt(x, y), Unit = unit };
        var notes = new List<HeightNote>
        {
            N(2, "Ceiling", 9, "9'-0\" CLG"),
            N(3, "Ceiling", 9, "9'-0\" CLG"),                 // same text, same spot, later sheet
            N(2, "Level", 32.8m, "T/O LEVEL 1 10 000", 50, 50),
            N(1, "Floor", 52.2m, "SPOT EL 52.2'", 70, 70),     // site sheet
            N(2, "Ceiling", 2, "2'-0\" CLG", 90, 90),          // impossible room height
            N(2, "Level", 85.7m, "EL 85.70", 20, 20, Vertical.MetresOrFeet),
            N(2, "Structure", 12, "T/O FOOTING 12'-0\"", 30, 30),
            N(2, "Wall", 8, "WALL HT 8'-0\"", 40, 40),
        };
        var c = Readings.Classify(notes, p => p == 1).Select(x => x.Class).ToArray();
        test("Readings: a ceiling note is applicable", c[0] == Readings.Applicable && c[7] == Readings.Applicable);
        test("Readings: the same note on a later sheet is a duplicate", c[1] == Readings.Duplicate);
        test("Readings: a level datum is contextual", c[2] == Readings.Contextual);
        test("Readings: a site spot elevation is unrelated", c[3] == Readings.Unrelated);
        test("Readings: a 2 ft ceiling is rejected", c[4] == Readings.Rejected);
        test("Readings: a plate at 69.75 ft is an elevation, kept as context", Readings.Classify([N(2, "Plate", 69.75m, "TOP PLATE 69.75'")], _ => false)[0].Class == Readings.Contextual);
        test("Readings: a floor elevation on a site sheet is kept", Readings.Classify([N(1, "Floor", 124.2m, "LOWER FLOOR ELEV: 124.2'")], p => p == 1)[0].Class == Readings.Contextual);
        test("Readings: slab on grade is not a ground grade off the site", Readings.Classify([N(2, "Floor", 0, "TOP OF SLAB ON GRADE")], _ => false)[0].Class != Readings.Unrelated);
        test("Readings: metres-or-feet is ambiguous", c[5] == Readings.Ambiguous);
        test("Readings: a footing value is unrelated", c[6] == Readings.Unrelated);
        test("Readings: every reading gets exactly one class", c.Length == notes.Count && c.All(Readings.Classes.Contains));
        test("Readings: only unrelated and rejected are left out", Readings.Classes.Where(Readings.Usable).Order().SequenceEqual(new[] { Readings.Applicable, Readings.Contextual, Readings.Duplicate, Readings.Ambiguous }.Order()));
        test("Readings: same classes in any order", Readings.Classify(notes.AsEnumerable().Reverse().ToList(), p => p == 1).Select(x => x.Class).Reverse().SequenceEqual(c));
        TextPiece T(string text, double size) => new(text, new(0, 0), size);
        test("Readings: a site page is found from its title", Readings.SitePage([T("SITE PLAN", 5), T("SCALE 1:200", 2)]));
        test("Readings: a sheet index naming the site plan does not make a site page", !Readings.SitePage([T("BUILDING SECTIONS", 5), T("A1.0 SITE PLAN", 1.5)]));
        test("Readings: a SEE SITE PLAN title note does not make a site page", !Readings.SitePage([T("SEE SITE PLAN", 5), T("FLOOR PLAN", 5)]));
    }
}

public static class ReferenceChecks
{
    // One line per page: own sheet number, then each reference with its target page.
    public static async Task Dump(IEnumerable<string> files)
    {
        foreach (var file in files)
        {
            using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
            var sheets = Enumerable.Range(1, doc.Count).Select(p => SheetReferences.Read(p, doc.Pieces(p).Lines)).ToList();
            foreach (var s in SheetReferences.Link(sheets))
                Console.WriteLine($"{Path.GetFileName(file)}\t{s.Page}\t{s.Number}\t{string.Join(" | ", s.References.Select(r => $"{r.Kind}:{r.Detail}/{r.Sheet}->{r.Target}"))}");
        }
    }

    public static void Run(Action<string, bool> test)
    {
        TextPiece T(string text, double x, double y, double size = 1.5) => new(text, new(x, y), size);
        var plan = SheetReferences.Read(1, [T("A101", 950, 680, 6), T("FLOOR PLAN", 500, 680, 5), T("1/A401", 200, 300), T("3", 400, 200), T("A-301", 400, 202.5), T("SEE A3.2 FOR STAIR", 600, 100), T("SECTION B-B", 300, 500), T("1/2\" GWB", 100, 100)]);
        var section = SheetReferences.Read(2, [T("A-301", 950, 680, 6), T("BUILDING SECTION", 500, 680, 5)]);
        var detail = SheetReferences.Read(3, [T("A401", 950, 680, 6)]);
        test("References: the page's own sheet number is its title-block number", plan.Number == "A101" && section.Number == "A-301");
        test("References: 1/A401 is detail 1 on A401", plan.References.Any(r => r is { Kind: "Detail", Detail: "1", Sheet: "A401" }));
        test("References: a bubble 3 over A-301 is detail 3 on A-301", plan.References.Any(r => r is { Kind: "Callout", Detail: "3", Sheet: "A-301" }));
        test("References: SEE A3.2 is read", plan.References.Any(r => r is { Kind: "See", Sheet: "A3.2" }));
        test("References: SECTION B-B is a section cut", plan.References.Any(r => r is { Kind: "Section cut", Detail: "B" }));
        test("References: a fraction such as 1/2\" GWB is not a reference", !plan.References.Any(r => r.Text.Contains("GWB")));
        var linked = SheetReferences.Link([plan, section, detail]);
        var p1 = linked[0].References;
        test("References: A-301 and A401 resolve to their pages", p1.Single(r => r.Kind == "Callout").Target == 2 && p1.Single(r => r.Kind == "Detail").Target == 3);
        test("References: a sheet not in the set has no target", p1.Single(r => r.Kind == "See").Target == null);
        test("References: A-301, A301 and A 301 are the same sheet", SheetReferences.Key("A-301") == SheetReferences.Key("A301") && SheetReferences.Key("A 301") == "A301" && SheetReferences.Key("A-03") == SheetReferences.Key("A3"));
        test("References: a page never refers to itself", SheetReferences.Link([SheetReferences.Read(1, [T("A101", 950, 680, 6), T("2/A101", 10, 10)])])[0].References.All(r => r.Target == null));
    }
}
