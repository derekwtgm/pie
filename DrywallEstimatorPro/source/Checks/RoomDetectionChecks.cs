using Drywall;

// Room detection on drawn plans (0.2.3.4). Each sheet is drawn here pixel by pixel
// at 20 pixels per foot on a 2400 x 1680 page, close to the pixels per foot of a
// rendered 1/4" plan, so the pixel thresholds of Find room behave as on real
// sheets. Expected areas are worked by hand from the drawn inside faces.
static class RoomDetectionChecks
{
    const int W = 2400, H = 1680, Foot = 20;
    // Page units are thousandths of the page width: 20 px per foot is 8.333 units.
    static readonly Calibration Scale = new(new(0, 0), new(Foot * 1000.0 / W, 0), 1);

    static Raster Paper() => new(Enumerable.Repeat((byte)255, W * H * 4).ToArray(), W, H, (double)H / W);
    static Pt At(double xFeet, double yFeet) => new(xFeet * Foot * 1000.0 / W, yFeet * Foot * 1000.0 / W);

    // Fill the pixel rectangle covering [x0, x1) x [y0, y1) in feet with one grey level.
    static void Fill(Raster r, double x0, double y0, double x1, double y1, byte level = 0)
    {
        for (int y = (int)Math.Round(y0 * Foot); y < (int)Math.Round(y1 * Foot); y++)
        for (int x = (int)Math.Round(x0 * Foot); x < (int)Math.Round(x1 * Foot); x++)
        {
            int i = (y * W + x) * 4;
            r.Pixels[i] = r.Pixels[i + 1] = r.Pixels[i + 2] = level;
        }
    }
    // A horizontal or vertical line `px` pixels thick centred on the given feet coordinate.
    static void HLine(Raster r, double y, double x0, double x1, int px, byte level = 0)
    {
        int top = (int)Math.Round(y * Foot) - px / 2;
        for (int v = top; v < top + px; v++)
        for (int x = (int)Math.Round(x0 * Foot); x < (int)Math.Round(x1 * Foot); x++)
        { int i = (v * W + x) * 4; r.Pixels[i] = r.Pixels[i + 1] = r.Pixels[i + 2] = level; }
    }
    static void VLine(Raster r, double x, double y0, double y1, int px, byte level = 0)
    {
        int left = (int)Math.Round(x * Foot) - px / 2;
        for (int u = left; u < left + px; u++)
        for (int y = (int)Math.Round(y0 * Foot); y < (int)Math.Round(y1 * Foot); y++)
        { int i = (y * W + u) * 4; r.Pixels[i] = r.Pixels[i + 1] = r.Pixels[i + 2] = level; }
    }
    // A wall drawn as two face lines 0.5 ft apart. The inside face line is centred on
    // `face`; the outside face is drawn `outward` (+1 or -1) from it.
    static void HWall(Raster r, double face, int outward, double x0, double x1, int px)
    { HLine(r, face, x0, x1, px); HLine(r, face + .5 * outward, x0, x1, px); }
    static void VWall(Raster r, double face, int outward, double y0, double y1, int px)
    { VLine(r, face, y0, y1, px); VLine(r, face + .5 * outward, y0, y1, px); }

    static decimal Area(Pt[] corners) => Geometry.Measure(corners, true, Scale);
    // A refusal counts as a failed measurement, so the check reports instead of stopping the run.
    static Pt[]? Find(Raster r, Pt seed)
    {
        try { return RoomFinder.Find(r, seed).Corners; }
        catch (ArgumentException e) { Console.WriteLine("INFO  find room refused: " + e.Message); return null; }
    }
    static bool Near(decimal actual, decimal expected, decimal percent) => Math.Abs(actual / expected - 1) * 100 <= percent;

    public static void Run(Action<string, bool> test)
    {
        ScanDoubleLineWalls(test);
        ScanSingleThinLine(test);
        FindPastFurniture(test);
        FindGreyFilledWalls(test);
        ScanShortThinPair(test);
        ScanDimensionLineBesideStrokes(test);
        FindOnTintedPaper(test);
        FindHairlineWalls(test);
        FindClickOnHairline(test);
        FindStaysBehindWall(test);
        FindScaledSolidWalls(test);
        FindScaledCrossingWall(test);
        FindScaledSmallScalePlan(test);
        FindScaledLargeScalePlan(test);
        FindScaledCounters(test);
        FindScaledWarnings(test);
        FindScaledLargeRoom(test);
        ScanThinStubsAcrossOpening(test);
        FindScaledGreyLinesFromHairline(test);
        FindScaledWallAcrossFlat(test);
        FindScaledOpenings(test);
        FindScaledScanChoice(test);
        FindScaledTrust(test);
        FindScaledThickWalls(test);
        FindScaledThinPartitions(test);
        FindScaledCorners(test);
        ScanDoubts(test);
        FindScaledNooks(test);
        FindScaledSizes(test);
        FindScaledChoice(test);
        WallLimits(test);
        BathroomNames(test);
        DimensionLines(test);
        ColouredLines(test);
        Passages(test);
        TwoNames(test);
        ScanTakesOver(test);
        CutBathrooms(test);
        NamesAgainstOutlines(test);
        ScanKeepsMarks(test);
        OpenCorners(test);
    }

    // With the page calibration. `spaces` stands in for the scan of the page; null scans it.
    static RoomCandidate? FindScaled(Raster r, Pt seed, List<Space>? spaces = null)
    {
        try { return RoomFinder.Find(r, seed, Scale, spaces); }
        catch (ArgumentException e) { Console.WriteLine("INFO  calibrated find room refused: " + e.Message); return null; }
    }
    static void Box(Raster r, double x0, double y0, double x1, double y1, int px)
    {
        HWall(r, y0, -1, x0 - .5, x1 + .5, px); HWall(r, y1, 1, x0 - .5, x1 + .5, px);
        VWall(r, x0, -1, y0 - .5, y1 + .5, px); VWall(r, x1, 1, y0 - .5, y1 + .5, px);
    }
    static Pt[] Corners(double x0, double y0, double x1, double y1) => [At(x0, y0), At(x1, y0), At(x1, y1), At(x0, y1)];

    // Two rooms with thin (2 px) double-line walls share a partition with a
    // 3 ft doorway. Room A inside faces x 20..32, y 20..30: 12 x 10 = 120 sq ft.
    // Room B inside faces x 32.5..40.5, y 20..30: 8 x 10 = 80 sq ft. The 0.2.3.3
    // scan dropped every stroke thinner than three pixels, so it found neither.
    static void ScanDoubleLineWalls(Action<string, bool> test)
    {
        var r = Paper();
        HWall(r, 20, -1, 19.5, 41, 2);
        HWall(r, 30, 1, 19.5, 41, 2);
        VWall(r, 20, -1, 19.5, 30.5, 2);
        VWall(r, 40.5, 1, 19.5, 30.5, 2);
        // Shared partition faces at x 32 and 32.5, open between y 25 and 28.
        foreach (var (y0, y1) in new[] { (20.0, 25.0), (28.0, 30.0) })
        { VLine(r, 32, y0, y1, 2); VLine(r, 32.5, y0, y1, 2); }
        var rooms = BuildingScan.Detect(r, Scale);
        Space? Hit(Pt p) => rooms.Where(s => s.Contains(p)).OrderBy(s => s.Area).FirstOrDefault();
        var a = Hit(At(26, 25));
        var b = Hit(At(36.5, 25));
        Console.WriteLine($"INFO  thin double-line rooms: A {a?.Area:0.00} (120), B {b?.Area:0.00} (80)");
        test("Scan: thin double-line room keeps its 120 sq ft through a doorway", a != null && Near(a.Area, 120, 3) && !a.Contains(At(36.5, 25)));
        test("Scan: neighbour behind the doorway measures 80 sq ft on its own", b != null && Near(b.Area, 80, 3) && !b.Contains(At(26, 25)));
    }

    // One 2 px single line across a 12 x 10 ft room 2 ft below its top wall (a
    // shelf or counter edge) is not a wall: the room stays 120 sq ft, not 100.
    // This guards the double-line rule above against keeping every thin line.
    static void ScanSingleThinLine(Action<string, bool> test)
    {
        var r = Paper();
        HWall(r, 20, -1, 19.5, 32.5, 3);
        HWall(r, 30, 1, 19.5, 32.5, 3);
        VWall(r, 20, -1, 19.5, 30.5, 3);
        VWall(r, 32, 1, 19.5, 30.5, 3);
        HLine(r, 22, 20, 32, 2);
        var room = BuildingScan.Detect(r, Scale).Where(s => s.Contains(At(26, 26))).OrderBy(s => s.Area).FirstOrDefault();
        Console.WriteLine($"INFO  single thin line room: {room?.Area:0.00} (120)");
        test("Scan: a single thin line inside a room does not split it", room != null && Near(room.Area, 120, 3) && room.Contains(At(26, 21)));
    }

    // A 14 x 12 ft bedroom (inside faces x 20..34, y 20..32) with 3 px double-line
    // walls holds a bed outline, a nightstand, a desk block, a dimension string
    // across the room and a label. A 3 ft doorway in the right wall opens into an
    // 8 ft wide neighbour. Find room from an empty spot, and from inside the bed
    // outline, must return 14 x 12 = 168 sq ft. The 0.2.3.3 finder stopped at the
    // first ink each ray met.
    static void FindPastFurniture(Action<string, bool> test)
    {
        var r = Paper();
        HWall(r, 20, -1, 19.5, 43, 3);
        HWall(r, 32, 1, 19.5, 43, 3);
        VWall(r, 20, -1, 19.5, 32.5, 3);
        VWall(r, 42.5, 1, 19.5, 32.5, 3);
        foreach (var (y0, y1) in new[] { (20.0, 24.0), (27.0, 32.0) })
        { VLine(r, 34, y0, y1, 3); VLine(r, 34.5, y0, y1, 3); }
        // Bed 5 x 6.5 ft against the top wall, 1 px outline with a pillow line.
        HLine(r, 26.5, 23, 28, 1); VLine(r, 23, 20, 26.5, 1); VLine(r, 28, 20, 26.5, 1); HLine(r, 21.5, 23, 28, 1);
        // Nightstand and a solid desk block.
        HLine(r, 21.5, 21, 22.5, 1); VLine(r, 22.5, 20, 21.5, 1);
        Fill(r, 30, 29.5, 33.5, 31.8, 60);
        // Dimension string wall to wall with ticks, and a room label.
        HLine(r, 29, 20, 34, 1);
        foreach (double tick in new[] { 20.0, 34.0 }) VLine(r, tick, 28.8, 29.2, 2);
        for (int i = 0; i < 7; i++) Fill(r, 25 + i * .45, 28.2, 25.25 + i * .45, 28.7, 0);
        var empty = Find(r, At(31, 24));
        var bed = Find(r, At(25.5, 24));
        decimal? a = empty == null ? null : Area(empty), b = bed == null ? null : Area(bed);
        Console.WriteLine($"INFO  furnished room: empty click {a:0.00}, bed click {b:0.00} (168)");
        test("Find room: furniture, dimension string and label inside do not stop the outline", a is decimal x && Near(x, 168, 1.5m));
        test("Find room: a click inside a light bed outline still measures the room", b is decimal y && Near(y, 168, 1.5m));
        test("Find room: the outline stays out of the neighbour behind the doorway", empty != null && empty.All(p => p.X < At(34.6, 0).X));
    }

    // Walls drawn as grey fill between two 2 px black outlines (inside faces
    // x 20..30, y 20..29). The area is to the inside outline: 10 x 9 = 90 sq ft,
    // not the 10.5 x 9.5 = 99.75 sq ft of the fill centre lines.
    static void FindGreyFilledWalls(Action<string, bool> test)
    {
        var r = Paper();
        Fill(r, 19.5, 19.5, 30.5, 20, 190); Fill(r, 19.5, 29, 30.5, 29.5, 190);
        Fill(r, 19.5, 19.5, 20, 29.5, 190); Fill(r, 30, 19.5, 30.5, 29.5, 190);
        HWall(r, 20, -1, 19.5, 30.5, 2); HWall(r, 29, 1, 19.5, 30.5, 2);
        VWall(r, 20, -1, 19.5, 29.5, 2); VWall(r, 30, 1, 19.5, 29.5, 2);
        var found = Find(r, At(24, 24));
        decimal? area = found == null ? null : Area(found);
        Console.WriteLine($"INFO  grey filled walls: {area:0.00} (90)");
        test("Find room: grey filled walls are measured to their inside face", area is decimal a && Near(a, 90, 1.5m));
    }

    // A 1.5 ft long pair of 2 px lines (a fixture) stands in the middle of a
    // 12 x 8 ft room, 3.25 ft from the walls above and below. Kept as a wall it
    // would be joined to both walls as if across doorways and halve the room.
    // 12 x 8 = 96 sq ft.
    static void ScanShortThinPair(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 32, 28, 3);
        VLine(r, 26, 23.25, 24.75, 2); VLine(r, 26.5, 23.25, 24.75, 2);
        var room = BuildingScan.Detect(r, Scale).Where(s => s.Contains(At(23, 24))).OrderBy(s => s.Area).FirstOrDefault();
        Console.WriteLine($"INFO  short thin pair: {room?.Area:0.00} (96)");
        test("Scan: a thin double line shorter than 2 ft does not divide a room", room != null && Near(room.Area, 96, 3) && room.Contains(At(30, 24)));
    }

    // A 2 px dimension line runs from wall to wall across a 12 x 8 ft room and
    // passes 1.5 ft strokes 0.35, 0.6 and 0.85 ft away in turn. Something is
    // beside it all the way, but never one second face: 96 sq ft, not two rooms.
    static void ScanDimensionLineBesideStrokes(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 32, 28, 3);
        VLine(r, 26, 20, 28, 2);
        double[] away = [.35, .6, .85];
        for (int i = 0; i < 5; i++) VLine(r, 26 + away[i % 3], 20.25 + i * 1.5, 21.75 + i * 1.5, 2);
        var room = BuildingScan.Detect(r, Scale).Where(s => s.Contains(At(23, 24))).OrderBy(s => s.Area).FirstOrDefault();
        Console.WriteLine($"INFO  dimension line beside short strokes: {room?.Area:0.00} (96)");
        test("Scan: a dimension line passing short strokes is not a double-line wall", room != null && Near(room.Area, 96, 3) && room.Contains(At(30, 24)));
    }

    // The page is tinted to grey level 200. Against white that tint is ink
    // (165 of 765, over the 20% limit) and the room is one solid block. Against
    // the paper at the click only the walls are ink: 12 x 10 = 120 sq ft.
    static void FindOnTintedPaper(Action<string, bool> test)
    {
        var r = Paper();
        Fill(r, 0, 0, W / Foot, H / Foot, 200);
        Box(r, 20, 20, 32, 30, 3);
        var found = Find(r, At(26, 25));
        test("Find room: a tinted room is measured against its own paper colour", found != null && Near(Area(found), 120, 1.5m));
        // A click on a 1 px dimension line in the same room still takes the tint as paper.
        HLine(r, 25, 20, 32, 1);
        var scaled = FindScaled(r, At(26, 25), []);
        test("Find room with scale: walls are looked up against the paper colour too", scaled != null && Near(Area(scaled.Corners), 120, 1.5m) && scaled.Warning == null);
    }

    // Every wall is a pair of 1 px lines, lighter than the 1.5 px of a heavy
    // line, so only the light-line pass can close the room: 12 x 10 = 120 sq ft.
    static void FindHairlineWalls(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 32, 30, 1);
        var found = Find(r, At(26, 25));
        test("Find room: walls drawn as hairlines are used when there are no heavy lines", found != null && Near(Area(found), 120, 1.5m));
    }

    // The click lands on a 1 px dimension line. It moves to the clear pixel
    // beside it: 12 x 10 = 120 sq ft. A click inside a solid block is still refused.
    static void FindClickOnHairline(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 32, 30, 3);
        HLine(r, 25, 20, 32, 1);
        Fill(r, 27, 26, 29, 28);
        var found = Find(r, At(26, 25));
        test("Find room: a click on a hairline moves off it", found != null && Near(Area(found), 120, 1.5m));
        test("Find room: a click in the middle of a solid block is refused", Find(r, At(28, 27)) == null);
    }

    // Room A is 10 x 10 ft with a single 3 px line along its top at y 20.
    // Beyond the double wall on its right is room B, 14 ft wide. A second line
    // pair at y 16 covers B and 4 ft of A. Around A alone every side has ink but
    // the top is a single line (cost 1). Around both rooms the top can be the
    // pair at y 16, which costs less unless passing the wall between the rooms
    // counts. A is 10 x 10 = 100 sq ft; both together are 24.5 x 14 = 343.
    static void FindStaysBehindWall(Action<string, bool> test)
    {
        var r = Paper();
        HLine(r, 20, 20, 30, 3);
        HWall(r, 30, 1, 19.5, 45, 3);
        VWall(r, 20, -1, 15.5, 30.5, 3);
        VWall(r, 30, 1, 20, 30, 3);
        VWall(r, 44.5, 1, 15.5, 30.5, 3);
        HWall(r, 16, -1, 26, 45, 3);
        var found = Find(r, At(27, 25));
        Console.WriteLine($"INFO  room behind a wall: {(found == null ? null : Area(found)):0.00} (100)");
        test("Find room: a wall line is not passed over to reach a better outline", found != null && Near(Area(found), 100, 1.5m));
    }

    // Solid black walls half a foot thick around 12 x 10 ft. With the scale the
    // inside edge of the fill is used, 120 sq ft; the wall centres give 12.5 x 10.5 = 131.25.
    static void FindScaledSolidWalls(Action<string, bool> test)
    {
        var r = Paper();
        Fill(r, 19.5, 19.5, 32.5, 20); Fill(r, 19.5, 30, 32.5, 30.5);
        Fill(r, 19.5, 19.5, 20, 30.5); Fill(r, 32, 19.5, 32.5, 30.5);
        var found = FindScaled(r, At(26, 25));
        Console.WriteLine($"INFO  calibrated, solid walls: {(found == null ? null : Area(found.Corners)):0.00} (120)");
        test("Find room with scale: solid walls are measured to their inside edge", found != null && Near(Area(found.Corners), 120, 1.5m) && found.Warning == null);
    }

    // Rooms A (x 20..30) and B (x 30.5..44.5), both y 20..30, with a door in
    // the wall between them. A's bottom wall is missing for 5 of its 10 ft, so
    // no rectangle around A alone has ink along 60% of every side, but one
    // around A and B has: 24.5 x 10 = 245 sq ft. With the scale the wall across
    // it rules it out. Without a scan to fall back on the answer is a refusal;
    // with one it is A, 100 sq ft, and a warning.
    static void FindScaledCrossingWall(Action<string, bool> test)
    {
        var r = Paper();
        HWall(r, 20, -1, 19.5, 45, 3);
        HWall(r, 30, 1, 19.5, 22, 3); HWall(r, 30, 1, 27, 45, 3);
        VWall(r, 20, -1, 19.5, 30.5, 3);
        VWall(r, 44.5, 1, 19.5, 30.5, 3);
        VWall(r, 30, 1, 20, 24, 3); VWall(r, 30, 1, 27, 30, 3);
        var free = Find(r, At(25, 25));
        var alone = FindScaled(r, At(25, 25), []);
        var both = FindScaled(r, At(25, 25));
        Console.WriteLine($"INFO  wall across the outline: no scale {(free == null ? null : Area(free)):0.00}, scale {(both == null ? null : Area(both.Corners)):0.00} (100), {both?.Warning}");
        test("Find room with scale: an outline with a wall across it is refused", alone == null);
        test("Find room with scale: the scanned room is offered instead, with a warning", both != null && Near(Area(both.Corners), 100, 3) && both.Warning != null);
    }

    // Three 12 x 4.5 ft rooms in a row at a third of the scale, 6.67 px per foot,
    // with hairline walls 0.6 ft apart: 12 x 4.5 = 54 sq ft. Rays spaced for a
    // 1/4" plan would be 1.2 ft apart here, and too few of the 25 would fall inside the room.
    static void FindScaledSmallScalePlan(Action<string, bool> test)
    {
        const double third = 1 / 3.0;
        var r = Paper();
        foreach (double y in new[] { 39.4, 40, 44.5, 45.1 }) HLine(r, y * third, 19.4 * third, 58 * third, 1);
        foreach (double x in new[] { 19.4, 20, 32, 32.6, 44.6, 45.2, 57.2, 57.8 }) VLine(r, x * third, 39.4 * third, 45.1 * third, 1);
        var found = FindAt(r, 3, 26, 42.2);
        Console.WriteLine($"INFO  small scale room: {found:0.00} (54)");
        test("Find room with scale: a room on a small-scale plan keeps to its own walls", found is decimal a && Near(a, 54, 5));
    }
    // Area found on a page drawn at `feet` feet per helper foot, clicked at a point in real feet.
    static decimal? FindAt(Raster r, decimal feet, double x, double y)
    {
        var scale = new Calibration(new(0, 0), new(Foot * 1000.0 / W, 0), feet);
        try { return Geometry.Measure(RoomFinder.Find(r, At(x / (double)feet, y / (double)feet), scale, []).Corners, true, scale); }
        catch (ArgumentException e) { Console.WriteLine("INFO  calibrated find room refused: " + e.Message); return null; }
    }

    // At 60 px per foot the faces of a 0.45 ft wall are 27 px apart, further
    // than any wall on a 1/4" plan. The room is 21 x 10 ft (x 5..26, y 12..22).
    // Its top wall stops 4.45 ft short of the right side; beyond is a 5 ft deep
    // space closed by another wall. Known as a wall, the top one stops the
    // outline: 210 sq ft. Taken for two loose lines it is passed over: 315.
    static void FindScaledLargeScalePlan(Action<string, bool> test)
    {
        var r = Paper();
        void H(double y, double x0, double x1) => HLine(r, y * 3, x0 * 3, x1 * 3, 3);
        void V(double x, double y0, double y1) => VLine(r, x * 3, y0 * 3, y1 * 3, 3);
        H(6.55, 4.55, 26.45); H(7, 4.55, 26.45); H(22, 4.55, 26.45); H(22.45, 4.55, 26.45);
        V(4.55, 6.55, 22.45); V(5, 6.55, 22.45); V(26, 6.55, 22.45);
        V(26.45, 6.55, 8); V(26.45, 9.2, 22.45); // the outer face stops for 1.2 ft beside the space beyond
        H(11.55, 5, 21.55); H(12, 5, 21.55);
        var found = FindAt(r, 1 / 3m, 12, 17);
        Console.WriteLine($"INFO  large scale room: {found:0.00} (210)");
        test("Find room with scale: a wall on a large-scale plan is known by its thickness in feet", found is decimal a && Near(a, 210, 2));
    }

    // A 20 x 16 ft room (320 sq ft) with a counter front drawn from wall to wall
    // 3 ft off the top wall and an 8 ft long back rail half a foot behind it.
    // At the click the two look like a wall, along the whole side they are not:
    // the outline must reach the real wall, not stop at 20 x 13 = 260. With such
    // counters on three sides every one of them has to be passed over.
    static void FindScaledCounters(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 40, 36, 3);
        HLine(r, 23, 20, 40, 3); HLine(r, 22.5, 26, 34, 3);
        var one = FindScaled(r, At(30, 29), []);
        VLine(r, 23, 20, 36, 3); VLine(r, 22.5, 25, 33, 3);
        VLine(r, 37, 20, 36, 3); VLine(r, 37.5, 25, 33, 3);
        var three = FindScaled(r, At(30, 29), []);
        Console.WriteLine($"INFO  counters: one side {(one == null ? null : Area(one.Corners)):0.00}, three sides {(three == null ? null : Area(three.Corners)):0.00} (320)");
        test("Find room with scale: a line that is wall-like only near the click is not a side", one != null && Near(Area(one.Corners), 320, 1.5m));
        test("Find room with scale: counters on three sides are passed over", three != null && Near(Area(three.Corners), 320, 1.5m));
    }

    // Three doubtful outlines and the plain room beside them. All are 12 x 10 ft
    // or, for the wall inside, 20 x 14 ft.
    static void FindScaledWarnings(Action<string, bool> test)
    {
        var plain = Paper();
        Box(plain, 20, 20, 32, 30, 3);
        var clean = FindScaled(plain, At(26, 25));
        test("Find room with scale: a plain room has no warning", clean != null && Near(Area(clean.Corners), 120, 1.5m) && clean.Warning == null && clean.Unconfirmed.Length == 0);
        // A wall stub 5 ft long half way along a 24.5 x 10 ft space, open below it.
        // The scan is made to stop there, 12 x 10 = 120 sq ft, and Find room goes
        // on to the end, 245. Either can be meant, so both are stated.
        var split = FindScaled(Stub(), At(24, 25), [new Space(Corners(20, 20, 32, 30), 120, [])]);
        Console.WriteLine($"INFO  disagreement: {split?.Warning}");
        test("Find room with scale: disagreement with the scan is stated with both areas",
            split?.Warning is string w && w.Contains("120 sq ft") && (w.Contains("245 sq ft") || w.Contains("246 sq ft")));
        // Part of a 24 x 16 ft room is taken by an 8 x 6 ft shaft half way along the
        // top, whose far side is drawn as a thin line: 384 - 9 x 6.5 = 325.5 sq ft.
        // Find room alone gives the full rectangle. The scan follows the walls and is shown.
        var u = Paper();
        Box(u, 20, 20, 44, 36, 3);
        Fill(u, 28.2, 19.3, 35.8, 20.2, 255);
        HLine(u, 20, 28, 36, 1);
        VWall(u, 27.5, 1, 20, 26.5, 3); VWall(u, 36.5, -1, 20, 26.5, 3); HWall(u, 26.5, -1, 27.5, 36.5, 3);
        var bent = FindScaled(u, At(30, 31));
        Console.WriteLine($"INFO  room around a shaft: {(bent == null ? null : Area(bent.Corners)):0.00} (325.50), {bent?.Warning}");
        test("Find room with scale: the scan's outline is shown where a rectangle takes in a shaft", bent != null && Near(Area(bent.Corners), 325.5m, 2));
        // Right side a single line, not a wall: edge 1 of top, right, bottom, left.
        var open = Paper();
        HWall(open, 20, -1, 19.5, 32, 3); HWall(open, 30, 1, 19.5, 32, 3);
        VWall(open, 20, -1, 19.5, 30.5, 3); VLine(open, 32, 20, 30, 3);
        var weak = FindScaled(open, At(26, 25), []);
        test("Find room with scale: a side that is not a wall is flagged", weak != null && Near(Area(weak.Corners), 120, 1.5m) && weak.Unconfirmed is [1] && weak.Warning != null);
        var scanned = FindScaled(open, At(26, 25));
        test("Find room with scale: the side is still flagged when the page is scanned", scanned != null && Near(Area(scanned.Corners), 120, 1.5m) && scanned.Unconfirmed.Contains(1) && scanned.Warning != null);
        // A 6 ft wall reaches into a 20 x 14 ft room from the top.
        var partly = Paper();
        Box(partly, 20, 20, 40, 34, 3);
        VLine(partly, 33, 20, 26, 3); VLine(partly, 33.5, 20, 26, 3);
        var inside = FindScaled(partly, At(26, 28), []);
        Console.WriteLine($"INFO  wall inside: {inside?.Warning}");
        test("Find room with scale: a long wall inside the outline is reported", inside != null && Near(Area(inside.Corners), 280, 1.5m) && inside.Warning != null);
    }

    // A 24.5 x 10 ft space, inside faces x 20..44.5, y 20..30, with a 5 ft wall down from the top at x 32.
    static Raster Stub()
    {
        var r = Paper();
        Box(r, 20, 20, 44.5, 30, 3);
        VWall(r, 32, 1, 20, 25, 3);
        return r;
    }

    // Size alone is no reason to doubt an outline: a 100 x 70 ft warehouse is
    // 7,000 sq ft and has no warning.
    static void FindScaledLargeRoom(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 10, 7, 110, 77, 3);
        var found = FindScaled(r, At(50, 40));
        test("Find room with scale: a 7,000 sq ft warehouse is found without a warning", found != null && Near(Area(found.Corners), 7000, 1) && found.Warning == null);
    }

    // Two thin 1.5 ft stubs of double line stand at the top and bottom of a
    // 12 x 8 ft room with 5 ft open between them. The scan closes that gap in
    // both lines; only 3 of 8 ft are drawn, so it is one room: 96 sq ft.
    static void ScanThinStubsAcrossOpening(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 32, 28, 3);
        foreach (double x in new[] { 26, 26.5 }) { VLine(r, x, 20, 21.5, 2); VLine(r, x, 26.5, 28, 2); }
        var room = BuildingScan.Detect(r, Scale).Where(s => s.Contains(At(23, 24))).OrderBy(s => s.Area).FirstOrDefault();
        Console.WriteLine($"INFO  thin stubs either side of an opening: {room?.Area:0.00} (96)");
        test("Scan: thin double lines are walls only where they are drawn, not across a closed gap", room != null && Near(room.Area, 96, 3) && room.Contains(At(30, 24)));
    }

    // Walls in mid grey (level 160) on white, clicked on a black hairline. The
    // paper is read beside the click; read under it the walls would be too faint
    // to count and the room would be refused. 12 x 10 = 120 sq ft.
    static void FindScaledGreyLinesFromHairline(Action<string, bool> test)
    {
        var r = Paper();
        foreach (double y in new[] { 19.5, 20, 30, 30.5 }) HLine(r, y, 19.5, 32.5, 3, 160);
        foreach (double x in new[] { 19.5, 20, 32, 32.5 }) VLine(r, x, 19.5, 30.5, 3, 160);
        HLine(r, 25, 21, 31, 1);
        var found = FindScaled(r, At(26, 25), []);
        test("Find room with scale: the paper colour is read beside a hairline click", found != null && Near(Area(found.Corners), 120, 2) && found.Warning == null);
    }

    // The crossing-wall page turned on its side: a wall running left to right
    // rules an outline out as well as one running up and down.
    static void FindScaledWallAcrossFlat(Action<string, bool> test)
    {
        var r = Paper();
        VWall(r, 20, -1, 19.5, 45, 3);
        VWall(r, 30, 1, 19.5, 22, 3); VWall(r, 30, 1, 27, 45, 3);
        HWall(r, 20, -1, 19.5, 30.5, 3);
        HWall(r, 44.5, 1, 19.5, 30.5, 3);
        HWall(r, 30, 1, 20, 24, 3); HWall(r, 30, 1, 27, 30, 3);
        test("Find room with scale: a wall across the outline from left to right is refused too", Find(r, At(25, 25)) != null && FindScaled(r, At(25, 25), []) == null);
    }

    // A 24 x 10 ft room with 2 ft wall stubs either side of a 6 ft opening is
    // one space of 240 sq ft. So is the same room with a row of 1 ft piers 4 ft
    // apart: under a third of that line is wall.
    static void FindScaledOpenings(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 44, 30, 3);
        VWall(r, 31.5, 1, 20, 22, 3); VWall(r, 31.5, 1, 28, 30, 3);
        var open = FindScaled(r, At(26, 25), []);
        test("Find room with scale: wall stubs beside a 6 ft opening do not divide a room", open != null && Near(Area(open.Corners), 240, 1.5m));
        var p = Paper();
        Box(p, 20, 20, 44, 40, 3);
        for (double x = 21; x < 44; x += 5) HWall(p, 26, 1, x, x + 1.1, 3);
        var piers = FindScaled(p, At(32, 33), []);
        test("Find room with scale: a row of piers does not divide a room", piers != null && Near(Area(piers.Corners), 480, 1.5m));
    }

    // Where scanned rooms overlap the smallest one around the click is compared.
    // Below five pixels per foot the page is refused. A long wall inside a shown
    // outline is still named when the two results disagree.
    static void FindScaledScanChoice(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 32, 30, 3);
        var own = new Space(Corners(20, 20, 32, 30), 120, []);
        var around = new Space(Corners(18, 18, 60, 60), 1764, []);
        var found = FindScaled(r, At(26, 25), [around, own]);
        test("Find room with scale: the smallest scanned room around the click is compared", found != null && found.Warning == null && Near(Area(found.Corners), 120, 1.5m));
        bool refused = false;
        try { RoomFinder.Find(r, At(26, 25), Scale with { Feet = 4.1m }, []); }
        catch (ArgumentException e) { refused = e.Message.Contains("calibration"); }
        test("Find room with scale: under 5 pixels per foot asks for the calibration to be checked", refused);
        var partly = Paper();
        Box(partly, 20, 20, 40, 34, 3);
        VLine(partly, 33, 20, 26, 3); VLine(partly, 33.5, 20, 26, 3);
        var both = FindScaled(partly, At(26, 28), [new Space(Corners(26, 20, 40, 34), 196, [])]);
        test("Find room with scale: a disagreement does not hide a wall inside the outline", both?.Warning is string w && w.Contains("disagree") && w.Contains("runs inside"));
    }

    // When an outline is taken without a question.
    static void FindScaledTrust(Action<string, bool> test)
    {
        // 12 x 10 ft = 120 sq ft with openings of 3 ft in some of its sides.
        static Raster Room(params int[] doors)
        {
            var r = Paper();
            Box(r, 20, 20, 32, 30, 3);
            if (doors.Contains(0)) Fill(r, 24, 19.3, 27, 20.2, 255);
            if (doors.Contains(1)) Fill(r, 31.8, 24, 32.7, 27, 255);
            if (doors.Contains(2)) Fill(r, 24, 29.8, 27, 30.7, 255);
            if (doors.Contains(3)) Fill(r, 19.3, 24, 20.2, 27, 255);
            return r;
        }
        Space Claimed(double feet) => new(Corners(20, 20, 20 + feet, 30), (decimal)feet * 10, []);
        bool Quiet(RoomCandidate? c, decimal area) => c != null && Near(Area(c.Corners), area, 1.5m) && c.Warning == null && c.Unconfirmed.Length == 0;
        var plain = Room();
        // The scan's outline stops short of the right wall, at 107 (12% off) and 102 sq ft (18% off).
        // With two openings Find room's own outline is not clear enough to settle it.
        test("Find room with scale: two results 12% apart are the same room", Quiet(FindScaled(Room(1, 2), At(24, 25), [Claimed(10.7)]), 120));
        test("Find room with scale: two results 18% apart are not", FindScaled(Room(1, 2), At(24, 25), [Claimed(10.2)])?.Warning?.Contains("disagree") == true);
        // The scan is made to stop half way, where there is no wall. The walls settle it.
        var half = new Space(Corners(20, 20, 26.1, 30), 61, []);
        test("Find room with scale: a result the walls contradict raises no question about the other", Quiet(FindScaled(plain, At(24, 25), [half]), 120));
        // With two openings 38 of 44 ft is wall, 86%: not enough to settle it.
        test("Find room with scale: an outline with gaps is questioned when the other result differs", FindScaled(Room(1, 2), At(24, 25), [half])?.Warning != null);
        // With four openings 32 of 44 ft is wall, 73%.
        var gaps = Room(0, 1, 2, 3);
        test("Find room with scale: four openings are fine when the scan finds the same room", Quiet(FindScaled(gaps, At(26, 25), [Claimed(12)]), 120));
        test("Find room with scale: four openings are questioned when the scan finds nothing", FindScaled(gaps, At(26, 25), [])?.Warning != null);

        // An 8 x 8 ft room with a 3 ft opening in every side is a wall for only 20 of 32 ft.
        var small = Paper();
        Box(small, 20, 20, 28, 28, 3);
        Fill(small, 22.5, 19, 25.5, 29, 255); Fill(small, 19, 22.5, 29, 25.5, 255);
        test("Find room with scale: an outline mostly made of openings is questioned", FindScaled(small, At(24, 24), [new Space(Corners(20, 20, 28, 28), 64, [])])?.Warning != null);
        // The scan has joined two 12 x 14 ft rooms over a 3 ft door between 2 and 9 ft of wall. Find room has not.
        var pairOf = Paper();
        Box(pairOf, 20, 20, 44.5, 34, 3);
        VWall(pairOf, 32, 1, 20, 22, 3); VWall(pairOf, 32, 1, 25, 34, 3);
        test("Find room with scale: a scan with a wall inside gives way to the room on one side of it",
            Quiet(FindScaled(pairOf, At(25, 27), [new Space(Corners(20, 20, 44.5, 34), 343, [])]), 168));

        // Two spaces 16 x 12 ft side by side, 4 ft of wall at the top and 3.5 ft at the
        // bottom between them. The scan stops there with 92% of its outline on walls,
        // Find room does not with 100%. The scan has seen the whole room: 192 sq ft.
        var wide = Paper();
        Box(wide, 20, 20, 52.5, 32, 3);
        VWall(wide, 36, 1, 20, 24, 3); VWall(wide, 36, 1, 28.5, 32, 3);
        var near = FindScaled(wide, At(28, 26), [new Space(Corners(20, 20, 36, 32), 192, [])]);
        Console.WriteLine($"INFO  scan with slightly fewer walls: {(near == null ? null : Area(near.Corners)):0.00} (192)");
        test("Find room with scale: the scan is preferred when nearly as much of it is on walls", near != null && Near(Area(near.Corners), 192, 1.5m) && near.Warning != null);

        // Walls 5 ft long inside a room stand beside tubs and showers.
        test("Find room with scale: a 5 ft wall inside the outline is no reason to doubt it", Quiet(FindScaled(Stub(), At(24, 25), []), 245));

        // The right side of a 12 x 14 ft room: a 3 ft door and 11 ft of which 3.5 (32%), then 6 (55%) have no wall.
        static Raster Side(double open)
        {
            var r = Paper();
            Box(r, 20, 20, 32, 34, 3);
            Fill(r, 31.8, 21, 32.7, 24, 255);
            for (int i = 0; i < 2; i++) Fill(r, 32.2, 26 + i * 4, 32.7, 26 + i * 4 + open / 2, 255);
            return r;
        }
        test("Find room with scale: a side two thirds on a wall beside its door is not flagged", Quiet(FindScaled(Side(3.5), At(26, 27), []), 168));
        test("Find room with scale: a side less than half on a wall beside its door is flagged", FindScaled(Side(6), At(26, 27), [])?.Unconfirmed is [1]);
        // One opening of 6 ft in a side of 10 ft is too wide for a door.
        var bay = Paper();
        Box(bay, 20, 20, 32, 30, 3);
        Fill(bay, 32.2, 22, 32.7, 28, 255);
        test("Find room with scale: an opening twice as wide as a door is flagged", FindScaled(bay, At(26, 25), [])?.Unconfirmed is [1]);
        // The same side drawn as two rows of 0.7 ft dashes, a beam overhead.
        var dashed = Paper();
        HWall(dashed, 20, -1, 19.5, 32, 3); HWall(dashed, 30, 1, 19.5, 32, 3); VWall(dashed, 20, -1, 19.5, 30.5, 3);
        for (double y = 20; y < 30; y++) VWall(dashed, 32, 1, y, y + .7, 3);
        test("Find room with scale: dashed lines are not a wall", FindScaled(dashed, At(26, 25), [])?.Unconfirmed is [1]);
    }

    // Walls 1.1 ft thick drawn as two lines around 12 x 10 ft.
    static void FindScaledThickWalls(Action<string, bool> test)
    {
        var r = Paper();
        foreach (double y in new[] { 18.9, 20, 30, 31.1 }) HLine(r, y, 18.9, 33.1, 3);
        foreach (double x in new[] { 18.9, 20, 32, 33.1 }) VLine(r, x, 18.9, 31.1, 3);
        var found = FindScaled(r, At(26, 25), []);
        Console.WriteLine($"INFO  walls 1.1 ft thick: {(found == null ? null : Area(found.Corners)):0.00} (120), {found?.Warning}");
        test("Find room with scale: double-line walls over a foot thick are walls", found != null && Near(Area(found.Corners), 120, 1.5m) && found.Warning == null);
        // One side is the first tread of a stair, its lines 1 ft apart, instead of a wall.
        var stair = Paper();
        HWall(stair, 20, -1, 19.5, 38, 3); HWall(stair, 30, 1, 19.5, 38, 3); VWall(stair, 20, -1, 19.5, 30.5, 3);
        for (int i = 0; i < 6; i++) VLine(stair, 32 + i, 20, 30, 3);
        var beside = FindScaled(stair, At(26, 25), []);
        Console.WriteLine($"INFO  room beside a stair: {(beside == null ? null : Area(beside.Corners)):0.00} (120), {beside?.Warning}");
        test("Find room with scale: stair treads are not a thick wall", beside?.Unconfirmed is [1]);
        // Nor are cabinets a foot deep and 2.2 ft long standing in a row.
        var row = Paper();
        HWall(row, 20, -1, 19.5, 38, 3); HWall(row, 30, 1, 19.5, 38, 3); VWall(row, 20, -1, 19.5, 30.5, 3);
        for (double y = 20; y < 29; y += 2.6) { VLine(row, 32, y, y + 2.2, 3); VLine(row, 33.1, y, y + 2.2, 3); }
        test("Find room with scale: a row of foot-deep cabinets is not a thick wall", FindScaled(row, At(26, 25), [])?.Unconfirmed is [1]);
        // The front of a shelf is not the other face of the wall 1 ft behind it, which
        // is a thin one and stands behind half the shelf only.
        var shelf = Paper();
        HWall(shelf, 20, -1, 19.5, 33.5, 3); HWall(shelf, 30, 1, 19.5, 33.5, 3); VWall(shelf, 20, -1, 19.5, 30.5, 3);
        VLine(shelf, 32, 20, 30, 3); VWall(shelf, 33, 1, 20, 25, 3);
        test("Find room with scale: a shelf front beside a wall is not a wall", FindScaled(shelf, At(26, 25), [])?.Unconfirmed is [1]);
        // A bench or shelf 1 ft deep and 8 ft long stands in a 20 x 14 ft room.
        var bench = Paper();
        Box(bench, 20, 20, 40, 34, 3);
        HLine(bench, 30, 26, 34, 3); HLine(bench, 31, 26, 34, 3); VLine(bench, 26, 30, 31, 3); VLine(bench, 34, 30, 31, 3);
        var furnished = FindScaled(bench, At(30, 25), []);
        test("Find room with scale: a foot-deep bench is not a wall inside the room", furnished != null && Near(Area(furnished.Corners), 280, 1.5m) && furnished.Warning == null);
    }

    // Rooms of 12 and 11.8 x 10 ft with a 3 ft door in the partition between them,
    // which is one heavy line 0.2 ft thick, or a fill 0.4 ft thick in pale grey (level 225).
    static void FindScaledThinPartitions(Action<string, bool> test)
    {
        static Raster Rooms(bool pale)
        {
            var r = Paper();
            Box(r, 20, 20, 44, 30, 3);
            foreach (var (y0, y1) in new[] { (20.1, 21.0), (24.0, 29.9) })
                if (pale) Fill(r, 32, y0, 32.4, y1, 225); else VLine(r, 32.1, y0, y1, 4);
            return r;
        }
        var heavy = FindScaled(Rooms(false), At(26, 25), []);
        Console.WriteLine($"INFO  heavy line partition: {(heavy == null ? null : Area(heavy.Corners)):0.00} (120)");
        test("Find room with scale: a partition drawn as one heavy line is not passed over", heavy != null && Near(Area(heavy.Corners), 120, 2.5m));
        // Lines and fills this pale are not ink, so the outline takes in both rooms, but not silently.
        var pale = FindScaled(Rooms(true), At(26, 25), []);
        test("Find room with scale: a partition drawn as a pale fill is reported", pale?.Warning?.Contains("runs inside") == true);
        // A pale rug 3 ft wide across the same space is shading.
        var rug = Paper();
        Box(rug, 20, 20, 44, 30, 3);
        Fill(rug, 31, 20.1, 34, 29.9, 225);
        var one = FindScaled(rug, At(26, 25), []);
        test("Find room with scale: pale shading wider than a wall does not divide a room", one != null && Near(Area(one.Corners), 240, 1.5m) && one.Warning == null);
    }

    // A 22 x 16 ft rectangle less a corner. Its outer lines are closed by a thin roof edge.
    static void FindScaledCorners(Action<string, bool> test)
    {
        // 8.5 x 6.2 ft missing: 352 - 52.7 = 299.3 sq ft.
        var ell = Paper();
        HWall(ell, 20, -1, 19.5, 34, 3); VWall(ell, 33.5, 1, 20, 25.7, 3); HWall(ell, 26.2, -1, 34, 42.5, 3);
        VWall(ell, 42, 1, 25.7, 36.5, 3); HWall(ell, 36, 1, 19.5, 42.5, 3); VWall(ell, 20, -1, 19.5, 36.5, 3);
        HLine(ell, 20, 34, 42, 1); VLine(ell, 42, 20, 26, 1);
        var bent = FindScaled(ell, At(27, 30), []);
        Console.WriteLine($"INFO  L-shaped room: {(bent == null ? null : Area(bent.Corners)):0.00} (299.30), {bent?.Corners.Length} corners, {bent?.Warning}");
        test("Find room with scale: an L-shaped room is not measured as its full rectangle", bent != null && bent.Corners.Length == 6 && Near(Area(bent.Corners), 299.3m, 1) && bent.Warning == null);
        // Closets 5.5 x 3 ft outside in all four corners, each with a 2.5 ft door: 352 - 4 x 16.5 = 286 sq ft.
        var four = Paper();
        Box(four, 20, 20, 42, 36, 3);
        foreach (var (x, sx) in new[] { (20.0, 1), (42.0, -1) })
        foreach (var (y, sy) in new[] { (20.0, 1), (36.0, -1) })
        {
            VWall(four, x + sx * 5.5, -sx, Math.Min(y, y + sy * 3), Math.Max(y, y + sy * 3), 3);
            HWall(four, y + sy * 3, -sy, Math.Min(x, x + sx * 5.5), Math.Max(x, x + sx * 5.5), 3);
            Fill(four, Math.Min(x + sx * 1.5, x + sx * 4), Math.Min(y + sy * 2.3, y + sy * 3.2), Math.Max(x + sx * 1.5, x + sx * 4), Math.Max(y + sy * 2.3, y + sy * 3.2), 255);
        }
        var cross = FindScaled(four, At(31, 28), []);
        Console.WriteLine($"INFO  closets in four corners: {(cross == null ? null : Area(cross.Corners)):0.00} (286), {cross?.Corners.Length} corners");
        test("Find room with scale: closets are left out in every corner", cross != null && cross.Corners.Length == 12 && Near(Area(cross.Corners), 286, 2));
        test("Find room with scale: a corner of 16.5 sq ft with a door is a closet and not asked about as a tub", cross != null && cross.Warning == null);
        // The closet fronts are 5.5 ft with a 2.5 ft door: a line along 55% of them.
        test("Find room with scale: the ink stated for every edge counts the closet doors", cross?.Support is > 45 and < 65);
        // A 4 x 3 ft shower with a 0.35 ft curb is drawn like a walled-off corner of a 9 x 9 ft
        // bathroom. It may be either, so what is left out is stated, here and in the scan review.
        var curb = Paper();
        Box(curb, 20, 20, 29, 29, 3);
        VLine(curb, 24, 20, 23, 3); HLine(curb, 23, 20, 24, 3); VLine(curb, 23.65, 20, 22.65, 3); HLine(curb, 22.65, 20, 23.65, 3);
        var washed = FindScaled(curb, At(27, 27));
        Console.WriteLine($"INFO  shower with a curb: {(washed == null ? null : Area(washed.Corners)):0.00} (81), {washed?.Warning}");
        test("Find room with scale: a corner the size of a shower is not left out silently", washed != null && (Near(Area(washed.Corners), 81, 2) || washed.Warning != null));
        var scanned = BuildingScan.Detect(curb, Scale).Where(s => s.Contains(At(27, 27))).ToList();
        test("Scan review: a corner the size of a shower is not left out silently", scanned.Count == 1 && RoomFinder.Doubts(curb, Scale, scanned)[0]?.Contains("tub or shower") == true);
        // Alcoves in the corner of the same 22 x 16 ft room stay part of it: one 9 x 5 ft with a
        // 6.5 ft opening, wider than a door, and one 9 x 7 ft with a 4 ft opening in both walls.
        var wide = Paper();
        Box(wide, 20, 20, 42, 36, 3);
        VWall(wide, 29, -1, 20, 25, 3); HWall(wide, 25, -1, 20, 22.5, 3);
        var alcove = FindScaled(wide, At(35, 31), []);
        test("Find room with scale: an alcove open wider than a door stays part of the room", alcove?.Corners.Length == 4 && Near(Area(alcove.Corners), 352, 2));
        var through = Paper();
        Box(through, 20, 20, 42, 36, 3);
        VWall(through, 29, -1, 20, 21.5, 3); VWall(through, 29, -1, 25.5, 27, 3); HWall(through, 27, -1, 20, 22.5, 3); HWall(through, 27, -1, 26.5, 29, 3);
        var both = FindScaled(through, At(35, 31), []);
        test("Find room with scale: an alcove open on both sides stays part of the room", both?.Corners.Length == 4 && Near(Area(both.Corners), 352, 2));
        // A shower 3 x 3 ft in the corner of an 8 x 8 ft bathroom is part of it: 64 sq ft.
        var bath = Paper();
        Box(bath, 20, 20, 28, 28, 3);
        VWall(bath, 23, -1, 20, 23, 3); HWall(bath, 23, -1, 20, 23, 3);
        var whole = FindScaled(bath, At(25.5, 25.5), []);
        test("Find room with scale: a shower stays part of the bathroom", whole != null && whole.Corners.Length == 4 && Near(Area(whole.Corners), 64, 2));
    }

    // The scan review marks the rooms to be checked before they are saved.
    static void ScanDoubts(Action<string, bool> test)
    {
        static string? Doubt(Raster r, params Space[] rooms) => RoomFinder.Doubts(r, Scale, [.. rooms])[0];
        // A sound 12 x 10 ft room and, in the same scan, one that takes in two rooms either side of a 7 ft wall and a door.
        var r = Paper();
        Box(r, 20, 20, 32, 30, 3);
        Box(r, 50, 20, 74.5, 30, 3);
        VWall(r, 62, 1, 20, 27, 3);
        var both = RoomFinder.Doubts(r, Scale, [new(Corners(20, 20, 32, 30), 120, []), new(Corners(50, 20, 74.5, 30), 245, [])]);
        Console.WriteLine($"INFO  scan doubts: {both[0] ?? "none"} | {both[1]}");
        test("Scan review: a room on its walls is not doubted", both[0] == null);
        test("Scan review: a room with a long wall inside is doubted and the reason says so", both[1]?.Contains("wall about 7 ft") == true);
        // The same for a shape that is not a rectangle: the 7 ft wall stands inside an L.
        var ell = Paper();
        HWall(ell, 20, -1, 19.5, 40.5, 3); VWall(ell, 20, -1, 19.5, 40.5, 3); VWall(ell, 40, 1, 20, 30, 3);
        HWall(ell, 30, 1, 30, 40, 3); VWall(ell, 30, 1, 30, 40, 3); HWall(ell, 40, 1, 19.5, 30.5, 3);
        Pt[] shape = [At(20, 20), At(40, 20), At(40, 30), At(30, 30), At(30, 40), At(20, 40)];
        test("Scan review: a sound L-shaped room is not doubted", Doubt(ell, new Space(shape, 300, [])) == null);
        VWall(ell, 30, 1, 20, 27, 3);
        test("Scan review: a long wall inside an L-shaped room is seen", Doubt(ell, new Space(shape, 300, []))?.Contains("runs inside") == true);
        // 10 x 10 ft: 3 + 1.6 ft of one side and 2 ft of each other are open, so Find room
        // has too little to go on there. The scan is then all there is, 73% on walls.
        var alone = Paper();
        Box(alone, 20, 20, 30, 30, 3);
        Fill(alone, 21, 19, 24, 21, 255); Fill(alone, 26, 19, 27.6, 21, 255); Fill(alone, 24, 29, 26, 31, 255);
        Fill(alone, 19, 24, 21, 26, 255); Fill(alone, 29, 24, 31, 26, 255);
        var single = Doubt(alone, new Space(Corners(20, 20, 30, 30), 100, []));
        Console.WriteLine($"INFO  scan with no answer from Find room: {single}");
        test("Scan review: a room with gaps that Find room cannot confirm is doubted", single?.Contains("no clear outline") == true);
        // The scan stops half way across the sound room.
        test("Scan review: a side with no wall is a reason for doubt", Doubt(r, new Space(Corners(20, 20, 26.1, 30), 61, []))?.Contains("1 of its 4 sides") == true);
        // An 8 x 8 ft room with a 3 ft opening in every side, 63% on walls.
        var small = Paper();
        Box(small, 20, 20, 28, 28, 3);
        Fill(small, 22.5, 19, 25.5, 29, 255); Fill(small, 19, 22.5, 29, 25.5, 255);
        test("Scan review: a room mostly made of openings is doubted", Doubt(small, new Space(Corners(20, 20, 28, 28), 64, []))?.Contains("much of its outline") == true);
        // Both outlines of the stub page lie on walls, so only Find room's answer speaks against the scan.
        var differs = Doubt(Stub(), new Space(Corners(20, 20, 32, 30), 120, []));
        Console.WriteLine($"INFO  scan doubted by Find room: {differs}");
        test("Scan review: a different answer from Find room is a reason for doubt", differs?.Contains("instead of 120") == true);
        // A scan can be stopped.
        using var stop = new CancellationTokenSource(); stop.Cancel();
        bool stopped = false;
        try { RoomFinder.Doubts(r, Scale, [new(Corners(20, 20, 32, 30), 120, [])], stop.Token); } catch (OperationCanceledException) { stopped = true; }
        test("Scan review: Esc stops the check of the rooms", stopped);
    }

    // Words as they are printed on a page, in feet.
    static List<TextPiece> Words(params (string Text, double X, double Y)[] words) => [.. words.Select(w => new TextPiece(w.Text, At(w.X, w.Y), 5))];
    static RoomCandidate? FindNamed(Raster r, Pt seed, List<Space>? spaces, params (string Text, double X, double Y)[] words)
    {
        try { return RoomFinder.Find(r, seed, Scale, spaces, Words(words)); }
        catch (ArgumentException) { return null; }
    }
    static bool Sure(RoomCandidate? c, decimal area) => c != null && Near(Area(c.Corners), area, 2) && c.Warning == null && c.Unconfirmed.Length == 0;

    // What stands against the walls of a room belongs to it, whether it is drawn like a wall or not.
    static void FindScaledNooks(Action<string, bool> test)
    {
        // A 5.8 x 9 ft bathroom with a tub across its far end, 2.6 ft deep: 52.2 sq ft.
        // The rim of the tub is two heavy lines from wall to wall, like a thin partition.
        static Raster Bath(double broken)
        {
            var r = Paper();
            Box(r, 20, 20, 25.8, 29, 3);
            HLine(r, 26.4, 20, 25.8, 3); HLine(r, 26.75, 20, 25.8, 3);
            // Where a real wall meets the side walls their faces stop.
            if (broken > 0) { Fill(r, 19.9, 26.46, 20.1, 26.69, 255); Fill(r, 25.7, 26.46, 25.9, 26.69, 255); }
            return r;
        }
        var tub = FindScaled(Bath(0), At(23, 23), []);
        Console.WriteLine($"INFO  bathroom with a tub: {(tub == null ? null : Area(tub.Corners)):0.00} (52.2), {tub?.Warning}");
        test("Find room with scale: a tub from wall to wall is part of the bathroom and its rim is no wall inside", Sure(tub, 52.2m));
        var walled = FindScaled(Bath(1), At(23, 23), []);
        Console.WriteLine($"INFO  the same with a wall: {(walled == null ? null : Area(walled.Corners)):0.00} (37.1), {walled?.Warning}");
        test("Find room with scale: a wall whose faces join the side walls is not taken for the rim of a tub", walled != null && Near(Area(walled.Corners), 37.1m, 2));

        // Walls drawn solid have no faces to break. A partition as dark as they are is still a wall.
        var solid = Paper();
        Fill(solid, 19.5, 19.5, 26.3, 20); Fill(solid, 19.5, 29, 26.3, 29.5); Fill(solid, 19.5, 19.5, 20, 29.5); Fill(solid, 25.8, 19.5, 26.3, 29.5);
        Fill(solid, 20, 26.4, 25.8, 26.75);
        var dark = FindScaled(solid, At(23, 23), []);
        Console.WriteLine($"INFO  solid walls: {(dark == null ? null : Area(dark.Corners)):0.00} (37.1), {dark?.Warning}");
        test("Find room with scale: a solid partition between solid walls is not taken for the rim of a tub", dark != null && Near(Area(dark.Corners), 37.1m, 2));

        // A 12 x 9 ft room with a counter along its whole back wall, 2.4 ft deep or 27 to 29 sq ft. A closet with
        // sliding doors is drawn the same, so without a name the strip is asked about: 79.2 of 108 sq ft.
        var counter = Paper();
        Box(counter, 20, 20, 32, 29, 3);
        HLine(counter, 26.6, 20, 32, 3); HLine(counter, 26.95, 20, 32, 3);
        var unnamed = FindScaled(counter, At(25, 23), []);
        Console.WriteLine($"INFO  strip without a name: {(unnamed == null ? null : Area(unnamed.Corners)):0.00} (79.2), {unnamed?.Warning}");
        test("Find room with scale: a strip that may be a closet or a counter is left out and its size is stated", unnamed != null && Near(Area(unnamed.Corners), 79.2m, 2) && unnamed.Warning?.Contains("strip of about 27 sq ft") == true);
        test("Find room with scale: the strip is part of a room with a bathroom name", Sure(FindNamed(counter, At(25, 23), [], ("WASHROOM", 25, 24)), 108));
        var bedroom = FindNamed(counter, At(25, 23), [], ("BEDROOM 2", 25, 24));
        test("Find room with scale: the strip is no part of a bedroom and is not asked about", Sure(bedroom, 79.2m));
        // Longer lines of text are notes, and a name outside the room is another room's.
        test("Find room with scale: a note or a name outside the room does not name it", FindNamed(counter, At(25, 23), [], ("SEE BATH ELEVATIONS ON SHEET A501", 25, 24), ("BATH", 40, 24))?.Warning?.Contains("strip of about") == true);

        // A tub 5 x 2.6 ft in a niche beside the corner of a 9 x 7 ft room, 63 + 13 = 76 sq ft. A closet can
        // stand in such a niche too, so only the name of the room settles it.
        var niche = Paper();
        HWall(niche, 20, -1, 19.5, 29.5, 3); VWall(niche, 20, -1, 19.5, 30.1, 3); VWall(niche, 29, 1, 19.5, 27.5, 3);
        HWall(niche, 27, 1, 25, 29.5, 3); VWall(niche, 25, 1, 27, 30.1, 3); HWall(niche, 29.6, 1, 19.5, 25.5, 3);
        HLine(niche, 27, 20, 25, 3); HLine(niche, 27.35, 20, 25, 3);
        var (alcove, washroom) = (FindScaled(niche, At(26, 23), []), FindNamed(niche, At(26, 23), [], ("ENSUITE", 25, 23)));
        Console.WriteLine($"INFO  tub in a niche: {(alcove == null ? null : Area(alcove.Corners)):0.00} (63), {alcove?.Warning} | {(washroom == null ? null : Area(washroom.Corners)):0.00} (76), {washroom?.Warning}");
        test("Find room with scale: a niche with a tub is part of a room named as a bathroom and is asked about elsewhere",
            alcove != null && Near(Area(alcove.Corners), 63, 2) && alcove.Warning?.Contains("strip of about") == true && Sure(washroom, 76));

        // Floor boards 0.7 ft wide are drawn with lines as far apart as the faces of a wall.
        var tiles = Paper();
        Box(tiles, 20, 20, 32, 29.8, 3);
        for (double y = 20.7; y < 29.5; y += .7) HLine(tiles, y, 20, 32, 1);
        var tiled = FindScaled(tiles, At(26, 25.2), []);
        Console.WriteLine($"INFO  floor of boards: {(tiled == null ? null : Area(tiled.Corners)):0.00} (117.6), {tiled?.Warning}");
        test("Find room with scale: the lines of a floor of boards are no walls", Sure(tiled, 119.4m));

        // A 14 x 12 ft bedroom with a closet 6 x 2.3 ft in a corner. Its end wall stands on the
        // wall of the room and a short piece holds the other side of the 5 ft door: 168 - 6.5 x 2.8 = 149.8 sq ft.
        var closet = Paper();
        Box(closet, 20, 20, 34, 32, 3);
        VLine(closet, 26, 20, 22.8, 3); VLine(closet, 26.5, 20, 22.8, 3); HLine(closet, 22.8, 26, 26.56, 3);
        HLine(closet, 22.3, 20, 20.6, 3); HLine(closet, 22.8, 20, 20.6, 3); VLine(closet, 20.6, 22.3, 22.86, 3);
        var room = FindScaled(closet, At(28, 27), []);
        Console.WriteLine($"INFO  bedroom with a closet: {(room == null ? null : Area(room.Corners)):0.00} (149.8), {room?.Corners.Length} corners, {room?.Warning}");
        test("Find room with scale: a closet behind a wide door is left out", room?.Corners.Length == 6 && Near(Area(room.Corners), 149.8m, 1.5m));
        // Of the closet's front 0.6 of 6.5 ft is wall, and nothing larger is claimed.
        test("Find room with scale: the ink stated for the outline does not count a closet door", room?.Support < 30);
        var taken = Doubt(closet, null, new Space(Corners(20, 20, 34, 32), 168, []));
        Console.WriteLine($"INFO  scan with a closet: {taken}");
        test("Scan review: a closet inside the outline is named with its size", taken?.Contains("19 sq ft of it may be a closet") == true);
        var short1 = Doubt(Bath(0), null, new Space(Corners(20, 20, 25.8, 26.4), 37.1m, []));
        Console.WriteLine($"INFO  scan that stops at a tub: {short1}");
        test("Scan review: a tub left outside the outline is named with its size", short1?.Contains("strip of about 15 sq ft") == true);
        var front = new Space(Corners(20, 20, 32, 26.6), 79.2m, []);
        var (silent, named) = (Doubt(counter, null, front), Doubt(counter, Words(("LAUNDRY", 25, 24)), front));
        Console.WriteLine($"INFO  scan that stops at a counter: {silent ?? "none"} | {named}");
        test("Scan review: the words on the page are used", silent == null && named?.Contains("strip of about 28 sq ft") == true);
    }
    static string? Doubt(Raster r, List<TextPiece>? words, Space room) => RoomFinder.Doubts(r, Scale, [room], words: words)[0];

    // A floor tile, a duct or a tub is not a room.
    static void FindScaledSizes(Action<string, bool> test)
    {
        static Raster Room(double width, double depth)
        {
            var r = Paper();
            Box(r, 20, 20, 20 + width, 20 + depth, 3);
            return r;
        }
        RoomCandidate? Of(double width, double depth) => FindScaled(Room(width, depth), At(20 + width / 2, 20 + depth / 2), []);
        test("Find room with scale: a duct of 1.8 x 1.8 ft is not a room", Of(1.8, 1.8) == null);
        test("Find room with scale: a chase 1.3 ft wide is not a room", Of(1.3, 8) == null);
        // A linen closet is asked about, a powder room 3 x 6 ft is not.
        var linen = Of(1.8, 3);
        test("Find room with scale: an outline of 5 sq ft is asked about", linen != null && Near(Area(linen.Corners), 5.4m, 5) && linen.Warning?.Contains("only 5 sq ft") == true);
        test("Find room with scale: an outline of 14 sq ft is asked about", Of(3.5, 4)?.Warning?.Contains("only 14 sq ft") == true);
        test("Find room with scale: a powder room of 18 sq ft is not", Sure(Of(3, 6), 18));
        // An outline that crosses itself cannot be measured, but it must not stop the review of the others.
        bool crossed = false;
        try { crossed = Doubt(Room(12, 10), null, new Space([At(20, 20), At(32, 30), At(32, 20), At(20, 30)], 60, [])) != null; } catch (ArgumentException) { }
        test("Scan review: an outline that crosses itself is doubted and does not stop the review", crossed);
        // A passage half a foot wide around a corner has no point well inside it.
        Pt[] sliver = [At(20, 20), At(32, 20), At(32, 20.5), At(20.5, 20.5), At(20.5, 32), At(20, 32)];
        test("Scan review: an outline too thin to check is doubted", Doubt(Room(12, 12), null, new Space(sliver, 12, [])) == "it is too thin to check");
        test("Scan review: a room of 12 sq ft is asked about", Doubt(Room(3, 4), null, new Space(Corners(20, 20, 23, 24), 12, []))?.Contains("only 12 sq ft") == true);
    }

    // Which outline is shown when there are several, and when that is asked about.
    static void FindScaledChoice(Action<string, bool> test)
    {
        // A 12 x 10 ft room in an old building: three walls in heavy lines, the right one in
        // pale grey lines, and thin floor boards nearer to the click than that wall.
        var old = Paper();
        HWall(old, 20, -1, 19.5, 32.5, 3); HWall(old, 30, 1, 19.5, 32.5, 3); VWall(old, 20, -1, 19.5, 30.5, 3);
        VLine(old, 32, 20, 30, 2, 200); VLine(old, 32.5, 20, 30, 2, 200);
        for (double x = 26.6; x < 31.3; x += .45) VLine(old, x, 20, 30, 1);
        var pale = FindScaled(old, At(24, 25), []);
        Console.WriteLine($"INFO  room with a pale wall: {(pale == null ? null : Area(pale.Corners)):0.00} (120), {pale?.Warning}");
        test("Find room with scale: a pale wall is found behind the thin lines of a floor", Sure(pale, 120));
        // With two doors 38 of 44 ft is wall. That is too little when the heavy lines alone give no such room.
        Fill(old, 19.3, 24, 20.2, 27, 255); Fill(old, 21, 29.8, 24, 30.7, 255);
        var either = FindScaled(old, At(24, 25), []);
        Console.WriteLine($"INFO  the same with two doors: {(either == null ? null : Area(either.Corners)):0.00} (120), {either?.Warning}");
        test("Find room with scale: an outline with two doors that needs pale lines and that the scan does not find is asked about", either != null && Near(Area(either.Corners), 120, 1.5m) && either.Warning?.Contains("parts of this outline do not follow walls") == true);

        // Two rooms with a door between them, 24.5 x 14 ft together. The scan runs them together, so it does
        // not speak against the left one although a door leaves only 86% of that on walls.
        var joined = Paper();
        Box(joined, 20, 20, 44.5, 34, 3);
        VWall(joined, 32, 1, 20, 29.5, 3); VWall(joined, 32, 1, 32.5, 34, 3);
        Fill(joined, 24, 19.3, 27, 20.2, 255); Fill(joined, 24, 33.8, 27, 34.7, 255);
        var left = FindScaled(joined, At(25, 27), [new Space(Corners(20, 20, 44.5, 34), 343, [])]);
        Console.WriteLine($"INFO  room beside another in one scan outline: {(left == null ? null : Area(left.Corners)):0.00} (168), {left?.Warning}");
        test("Find room with scale: a scan outline that runs two rooms together raises no question", Sure(left, 168));

        // Find room stops at a heavy line with a gap in it, 11.7 x 10 = 117 sq ft, which is no wall. The scan
        // goes on to the wall 1.3 ft behind it, 13 x 10 = 130: the same room, with all of it on walls.
        var better = Paper();
        Box(better, 20, 20, 33, 30, 3);
        VLine(better, 31.7, 20, 23.5, 4); VLine(better, 31.7, 26.5, 30, 4);
        var early = FindScaled(better, At(25, 25), []);
        var swapped = FindScaled(better, At(25, 25), [new Space(Corners(20, 20, 33, 30), 130, [])]);
        Console.WriteLine($"INFO  the scan has the better side: {(early == null ? null : Area(early.Corners)):0.00} (117) without it, {(swapped == null ? null : Area(swapped.Corners)):0.00} (130), {swapped?.Warning}");
        test("Find room with scale: the scan's outline is taken where only that one follows the walls", early != null && Near(Area(early.Corners), 117, 2) && early.Unconfirmed.Length > 0 && Sure(swapped, 130));

        // A passage 4 x 20 ft with two doors at its far end, 42 of 48 ft on walls. Find room stops at a line with
        // a gap across it, 4 x 16 ft with 36 of 40 ft on walls. That is too close to pass over one of them silently.
        var passage = Paper();
        Box(passage, 20, 20, 24, 40, 3);
        HLine(passage, 36, 20, 21.4, 4); HLine(passage, 36, 22.6, 24, 4);
        Fill(passage, 19.3, 36.5, 20.2, 39.5, 255); Fill(passage, 23.8, 36.5, 24.7, 39.5, 255);
        var tight = FindScaled(passage, At(22, 28), [new Space(Corners(20, 20, 24, 40), 80, [])]);
        Console.WriteLine($"INFO  passage with a line across: {(tight == null ? null : Area(tight.Corners)):0.00} (80), {tight?.Warning}");
        test("Find room with scale: a scan outline that is only a little better is shown with both sizes", tight != null && Near(Area(tight.Corners), 80, 2) && tight.Warning?.Contains("80 sq ft (shown) and 64 sq ft") == true);

        // A click on a shower 3.5 x 3.5 ft in an 8 x 8 ft bathroom with two doors. The walls of the
        // shower have no gap, and still the bathroom is what is shown, with both sizes.
        var shower = Paper();
        Box(shower, 20, 20, 28, 28, 3);
        VWall(shower, 23.5, 1, 20, 24, 3); HWall(shower, 23.5, 1, 20, 24, 3);
        Fill(shower, 27.8, 24.5, 28.7, 27.5, 255); Fill(shower, 24.7, 27.8, 27.7, 28.7, 255);
        var bathroom = FindScaled(shower, At(21.7, 21.7), [new Space(Corners(20, 20, 28, 28), 64, [])]);
        Console.WriteLine($"INFO  a click on a shower: {(bathroom == null ? null : Area(bathroom.Corners)):0.00} (64), {bathroom?.Warning}");
        test("Find room with scale: a shower is not shown in place of the bathroom the scan finds", bathroom != null && Near(Area(bathroom.Corners), 64, 2) && bathroom.Warning?.Contains("64 sq ft (shown) and 12 sq ft") == true);

        // The scan alone, all of it on walls, is shown without a question.
        var scanned = Paper();
        Pt[] shape = [At(20, 20), At(26, 20), At(26, 24), At(31, 24), At(31, 34), At(24, 34), At(24, 29), At(20, 29)];
        HWall(scanned, 20, -1, 19.5, 26.5, 3); VWall(scanned, 26, 1, 19.5, 24, 3); HWall(scanned, 24, -1, 26, 31.5, 3); VWall(scanned, 31, 1, 23.5, 34.5, 3);
        HWall(scanned, 34, 1, 23.5, 31.5, 3); VWall(scanned, 24, -1, 29, 34.5, 3); HWall(scanned, 29, 1, 19.5, 24, 3); VWall(scanned, 20, -1, 19.5, 29.5, 3);
        var only = FindScaled(scanned, At(25, 26.5), [new Space(shape, 0, [])]);
        Console.WriteLine($"INFO  a room only the scan finds: {(only == null ? null : Area(only.Corners)):0.00} (114), {only?.Corners.Length} corners, {only?.Warning}");
        test("Find room with scale: a room only the scan finds is shown without a question when it is on walls", FindScaled(scanned, At(25, 26.5), []) == null && Sure(only, 114));
    }

    // Limits that keep a wall from being seen where there is none.
    static void WallLimits(Action<string, bool> test)
    {
        // A corridor 3 ft wide with nothing at its end. The end is no wider than a door, and still it is no wall.
        var open = Paper();
        HWall(open, 20, -1, 19.5, 23.5, 3); VWall(open, 20, -1, 19.5, 32, 3); VWall(open, 23, 1, 19.5, 32, 3);
        test("Scan review: a side with no wall at all is doubted however short it is", Doubt(open, null, new Space(Corners(20, 20, 23, 32), 36, []))?.Contains("1 of its 4 sides") == true);
        // Lettering in the middle of the scanned part: the next point clear of it is tried.
        var lettered = Stub();
        Fill(lettered, 25.5, 24.5, 26.5, 25.5);
        test("Scan review: lettering in the middle of a room does not stop the comparison", Doubt(lettered, null, new Space(Corners(20, 20, 32, 30), 120, []))?.Contains("instead of 120") == true);
        // A chase 1.5 ft deep along part of one wall of a 14 x 12 ft room is too shallow for a closet.
        var chase = Paper();
        Box(chase, 20, 20, 34, 32, 3);
        HWall(chase, 21.5, -1, 20, 28, 3); VWall(chase, 28, -1, 20, 21.5, 3);
        var shallow = FindScaled(chase, At(27, 27), []);
        Console.WriteLine($"INFO  shallow chase: {(shallow == null ? null : Area(shallow.Corners)):0.00} (168), {shallow?.Warning}");
        test("Find room with scale: a corner less than 2 ft deep is not left out as a closet", shallow?.Corners.Length == 4 && Near(Area(shallow.Corners), 168, 2));
        // Two lines 2 ft apart, a counter beyond the room, are not the faces of a wall.
        var far = Paper();
        HWall(far, 20, -1, 19.5, 34.5, 3); HWall(far, 30, 1, 19.5, 34.5, 3); VWall(far, 20, -1, 19.5, 30.5, 3);
        VLine(far, 32, 20, 30, 3); VLine(far, 34, 20, 30, 3);
        test("Find room with scale: two lines 2 ft apart are no wall", FindScaled(far, At(26, 25), [])?.Unconfirmed.Length > 0);
    }

    // The board chosen for bathrooms reaches every kind of them.
    static void BathroomNames(Action<string, bool> test)
    {
        foreach (string name in new[] { "BATH", "BATHROOM 2", "MASTER BATH", "ENSUITE", "WASHROOM", "WASH ROOM", "POWDER ROOM", "POWDER", "PDWR", "WC", "W.C.", "TOILET", "SHOWER", "BEDROOM 2 / BATH",
            "BATH1", "BATH RM", "WC-1", "WC2", "EN SUITE", "ENS.", "WATER CLOSET", "W/R", "LAV", "PWD RM" })
            test($"Bathroom board: {name} is a bathroom", RoomWords.Bathroom(name));
        foreach (string name in new[] { "BEDROOM", "LAUNDRY", "Area 3", "KITCHEN", "CLOSET", "5/8 WR GWB", "PR DOORS", "BATHURST ST" })
            test($"Bathroom board: {name} is not", !RoomWords.Bathroom(name));
        // The same names read from a drawing, one room for each, and a page whose words are used by Find room.
        string[] printed = ["WASHROOM", "POWDER ROOM", "WC", "TOILET", "SHOWER", "ENSUITE", "BEDROOM 2"];
        string text = "BT /F1 10 Tf " + string.Join(" ", printed.Select((n, i) => $"1 0 0 1 100 {700 - 100 * i} Tm ({n}) Tj")) + " ET";
        string[] objects = ["<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 1000 800] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {text.Length} >>\nstream\n{text}\nendstream", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"];
        var file = new System.Text.StringBuilder("%PDF-1.4\n");
        var starts = new List<int>();
        for (int i = 0; i < objects.Length; i++) { starts.Add(file.Length); file.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
        int xref = file.Length;
        file.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n" + string.Concat(starts.Select(o => $"{o:D10} 00000 n \n")) + $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        using var plan = Task.Run(() => Blueprint.Open(s => s.Write(System.Text.Encoding.ASCII.GetBytes(file.ToString())))).GetAwaiter().GetResult();
        // Page units are points here: the page is 1000 wide and its top is at 800.
        var rooms = printed.Select((_, i) => { double y = 100 + 100 * i; return new Space([new(90, y - 30), new(200, y - 30), new(200, y + 30), new(90, y + 30)], 100, []); }).ToList();
        var labels = plan.RoomLabels(1, rooms, .8);
        Console.WriteLine($"INFO  names read: {string.Join(" | ", labels)}");
        test("Bathroom board: every kind of bathroom printed on a drawing gives the room its name", labels.SequenceEqual(printed));
        test("Bathroom board: it reaches all of them and not the bedroom", labels.Count(RoomWords.Bathroom) == 6);
        test("Room words are read from the page, and none where there is no such page", rooms.Count(r => RoomWords.Bathroom(RoomWords.Of(plan, 1), r.Corners)) == 6 && RoomWords.Of(plan, 9) == null && RoomWords.Of(null, 1) == null);
        test("Bathroom board: a name printed in the room counts where the label has none", RoomWords.Bathroom(Words(("PWDR RM", 22, 22)), Corners(20, 20, 25, 26)) && !RoomWords.Bathroom(Words(("PWDR RM", 32, 22)), Corners(20, 20, 25, 26)));
    }

    // A dimension line drawn on the picture and as it stands in the drawing file: a thin line with
    // ticks at both ends and a size over it. Turned upright it is read the same way.
    static PlanInk Sized(Raster r, bool level, double at, double from, double to, string size, bool halves = false, bool boxed = false, double noted = .5)
    {
        Pt P(double along, double across) => level ? At(along, across) : At(across, along);
        if (level) HLine(r, at, from, to, 2); else VLine(r, at, from, to, 2);
        var strokes = new List<Seg> { new(P(from, at), P(to, at)) };
        foreach (double end in new[] { from, to })
        {
            Pt a = P(end - .2, at - .2), b = P(end + .2, at + .2);
            if (halves) strokes.AddRange([new(P(end, at), a), new(P(end, at), b)]); else strokes.Add(new(a, b));
        }
        double middle = (from + to) / 2, over = at - noted;
        // The white box behind the size, as high as the ticks reach.
        if (boxed) strokes.AddRange([new(P(middle - 1, at - .2), P(middle + 1, at - .2)), new(P(middle - 1, at - .8), P(middle + 1, at - .8))]);
        double wide = At(1.6, 0).X, high = At(.4, 0).X;
        return new(strokes, [new(size, P(middle, over), high) { W = level ? wide : high, H = level ? high : wide }]);
    }
    static RoomCandidate? FindInk(Raster r, Pt seed, PlanInk? ink)
    {
        try { return RoomFinder.Find(r, seed, Scale, [], null, ink); }
        catch (ArgumentException) { return null; }
    }

    // A dimension line 9 inches in front of a wall looks like the second face of it.
    static void DimensionLines(Action<string, bool> test)
    {
        // A 14 x 10 ft room; the line leaves 14 x 9.25 = 129.5 sq ft.
        (RoomCandidate? With, RoomCandidate? Without) Try(bool level, string size, bool halves = false, bool boxed = false)
        {
            var r = Paper();
            if (level) Box(r, 20, 20, 34, 30, 3); else Box(r, 20, 20, 30, 34, 3);
            var ink = Sized(r, level, 20.75, 20, 34, size, halves, boxed);
            var seed = level ? At(27, 26) : At(26, 27);
            return (FindInk(r, seed, ink), FindInk(r, seed, null));
        }
        var (true_, plain) = Try(true, "14'-0\"");
        Console.WriteLine($"INFO  dimension line before a wall: {(true_ == null ? null : Area(true_.Corners)):0.00} (140), {(plain == null ? null : Area(plain.Corners)):0.00} without the lines of the file, {true_?.Warning}");
        test("Find room: a dimension line in front of a wall is not taken for the wall", Sure(true_, 140) && plain != null && Near(Area(plain.Corners), 129.5m, 2));
        test("Find room: an upright dimension line is not taken for a wall", Sure(Try(false, "14'-0\"").With, 140));
        test("Find room: a dimension line with ticks drawn as two halves is known too", Sure(Try(true, "14'-0\"", halves: true).With, 140));
        test("Find room: the box around a size is not taken for its dimension line", Sure(Try(true, "14'-0\"", boxed: true).With, 140));
        // A line that does not measure what the number beside it says may be a wall, a shelf or a counter.
        var other = Try(true, "11'-0\"").With;
        test("Find room: a line that is not as long as the size beside it stays", other != null && Near(Area(other.Corners), 129.5m, 2));

        // The scan of the page leaves the same lines out.
        var sheet = Paper(); Box(sheet, 20, 20, 34, 30, 3);
        var lines = Sized(sheet, true, 20.75, 20, 34, "14'-0\"");
        var (clear, crossedOut) = (ScanRooms.Detect(sheet, Scale, ink: lines), ScanRooms.Detect(sheet, Scale)); Tell("a dimension line in a scan", clear); Tell("the same without the lines of the file", crossedOut);
        test("Scan building: a dimension line in front of a wall is not taken for the wall", clear.Rooms is [{ Area: > 138 and < 142 }] && clear.Doubts[0] == null && crossedOut.Rooms is not [{ Area: > 138 and < 142 }]);

        // The wall that a dimension line crosses is not cut through.
        var crossed = Paper();
        Box(crossed, 20, 20, 32, 30, 3); Box(crossed, 32.5, 20, 40.5, 30, 3);
        var across = Sized(crossed, true, 24, 20, 40.5, "20'-6\"");
        test("Find room: a wall stays whole where a dimension line crosses it", Sure(FindInk(crossed, At(26, 27), across), 120));

        // Nor is a wall drawn as one thick line where a dimension line lies on it.
        var laid = Paper();
        Box(laid, 20, 20, 32.3, 30, 3); Box(laid, 20, 30.3, 32.3, 40, 3);
        Fill(laid, 20, 30, 32.3, 30.3); Fill(laid, 19.4, 30.6, 32.9, 30.9, 255); Fill(laid, 20, 29.4, 32.3, 29.9, 255); Fill(laid, 20, 30.32, 32.3, 30.9, 255);
        var on = Sized(laid, true, 30.15, 20, 32.3, "12'-3 5/8\"");
        var beside = FindInk(laid, At(26, 25), on);
        Console.WriteLine($"INFO  dimension line on a solid wall: {(beside == null ? null : Area(beside.Corners)):0.00} (123)");
        test("Find room: a solid wall stays where a dimension line lies on it", beside != null && Near(Area(beside.Corners), 123, 2));

        // One side of this 12 x 10 ft room is open to a hall 19 ft long. Its size is printed on a line across the opening.
        var open = Paper();
        HWall(open, 20, -1, 19.5, 32.5, 3); VWall(open, 20, -1, 19.5, 49.5, 3); VWall(open, 32, 1, 19.5, 30, 3);
        VWall(open, 40, 1, 30, 49.5, 3); HWall(open, 49, 1, 19.5, 40.5, 3); HWall(open, 30, -1, 32, 40.5, 3);
        var line = Sized(open, true, 30, 20, 32, "12'-0\"");
        var kept = FindInk(open, At(26, 25), line);
        Console.WriteLine($"INFO  dimension line across an opening: {(kept == null ? null : Area(kept.Corners)):0.00} (120), {kept?.Warning}");
        test("Find room: where nothing clear is left without a dimension line the outline with it is weighed too", kept != null && Near(Area(kept.Corners), 120, 3) && kept.Unconfirmed.Length > 0);

        // The same from a drawing file, and nothing where there is no such page.
        string text = "20 700 m 160 700 l S 18 698 m 22 702 l S 158 698 m 162 702 l S BT /F1 5 Tf 1 0 0 1 80 703 Tm (14'-0\") Tj ET";
        string[] objects = ["<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 1000 800] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {text.Length} >>\nstream\n{text}\nendstream", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"];
        var file = new System.Text.StringBuilder("%PDF-1.4\n");
        var starts = new List<int>();
        for (int i = 0; i < objects.Length; i++) { starts.Add(file.Length); file.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
        int xref = file.Length;
        file.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n" + string.Concat(starts.Select(o => $"{o:D10} 00000 n \n")) + $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        using var plan = Task.Run(() => Blueprint.Open(s => s.Write(System.Text.Encoding.ASCII.GetBytes(file.ToString())))).GetAwaiter().GetResult();
        test("Dimension lines are read from a page at its scale, once, and none where there is no such page",
            PlanInk.Of(plan, 1)?.DimensionLines(10).Count == 1 && PlanInk.Of(plan, 1)?.DimensionLines(12).Count == 0
            && ReferenceEquals(PlanInk.Of(plan, 1), PlanInk.Of(plan, 1)) && PlanInk.Of(plan, 9) == null && PlanInk.Of(null, 1) == null);
    }

    static void Tint(Raster r, double x0, double y0, double x1, double y1, (byte R, byte G, byte B) colour)
    {
        for (int y = (int)Math.Round(y0 * Foot); y < (int)Math.Round(y1 * Foot); y++)
        for (int x = (int)Math.Round(x0 * Foot); x < (int)Math.Round(x1 * Foot); x++)
        { int i = (y * W + x) * 4; (r.Pixels[i], r.Pixels[i + 1], r.Pixels[i + 2]) = (colour.B, colour.G, colour.R); }
    }
    // Everything drawn so far in black gets another colour.
    static void Recolour(Raster r, double x0, double y0, double x1, double y1, (byte R, byte G, byte B) colour)
    {
        for (int y = (int)(y0 * Foot); y < (int)(y1 * Foot); y++)
        for (int x = (int)(x0 * Foot); x < (int)(x1 * Foot); x++)
        { int i = (y * W + x) * 4; if (r.Pixels[i] < 255) (r.Pixels[i], r.Pixels[i + 1], r.Pixels[i + 2]) = (colour.B, colour.G, colour.R); }
    }

    // Pipes and notes marked in colour over a plan are no walls. Coloured walls are.
    static void ColouredLines(Action<string, bool> test)
    {
        // A 14 x 10 ft room with two pipes marked over it, 9 inches in front of the top and the right wall.
        (byte, byte, byte) purple = (130, 20, 200), red = (220, 30, 30), blue = (0, 0, 220);
        static Raster Piped((byte, byte, byte) pipe)
        {
            var r = Paper();
            Box(r, 20, 20, 34, 30, 3);
            Tint(r, 16, 20.7, 33.35, 20.85, pipe); Tint(r, 33.2, 20.7, 33.35, 36, pipe);
            return r;
        }
        var piped = FindScaled(Piped(purple), At(26, 26), []);
        var black = FindScaled(Piped((0, 0, 0)), At(26, 26), []);
        Console.WriteLine($"INFO  pipes marked in purple: {(piped == null ? null : Area(piped.Corners)):0.00} (140), in black {(black == null ? null : Area(black.Corners)):0.00}");
        test("Find room: coloured lines marked over a black plan are not taken for walls", Sure(piped, 140) && !Sure(black, 140));

        var marked = ScanRooms.Detect(Piped(purple), Scale); Tell("pipes marked in purple in a scan", marked);
        test("Scan building: coloured lines marked over a black plan are not taken for walls", marked.Rooms is [{ Area: > 138 and < 142 }] && marked.Doubts[0] == null);

        // A new room in red beside three black ones: its walls are walls, whatever colour they have.
        var mixed = Paper();
        Box(mixed, 20, 20, 34, 30, 3);
        Recolour(mixed, 19, 19, 35, 31, red);
        Box(mixed, 40, 20, 60, 30, 3); Box(mixed, 40, 35, 60, 50, 3); Box(mixed, 20, 35, 34, 50, 3);
        test("Find room: coloured walls beside black ones stay walls", Sure(FindScaled(mixed, At(26, 26), []), 140));

        // A plan drawn all in blue, with walls and many single lines.
        var drawn = Paper();
        Box(drawn, 20, 20, 34, 30, 3);
        for (int i = 0; i < 30; i++) HLine(drawn, 45 + i, 20, 60, 2);
        Recolour(drawn, 0, 0, 119, 83, blue);
        test("Find room: a plan drawn all in one colour keeps its walls", Sure(FindScaled(drawn, At(26, 26), []), 140));

        // A thick double border and a legend in the same purple stand outside the plan.
        var framed = Piped(purple);
        foreach (double y in new[] { 78.0, 78.5, 79, 79.5, 80, 80.5 }) Tint(framed, 5, y, 115, y + .15, purple);
        test("Find room: a coloured border around the sheet does not make walls of coloured lines", Sure(FindScaled(framed, At(26, 26), []), 140));
    }

    // A bedroom that runs on beside a closet to its door.
    static void Passages(Action<string, bool> test)
    {
        // 14 x 10 ft with a passage 3.5 ft wide and 4 ft deep at the lower right: 140 + 14 = 154 sq ft.
        // Closet: what stands beside the passage. The door is in the wall at the end of it.
        static Raster Bedroom(bool stub = false, bool doors = false, bool passing = false, bool side = false, bool step = false, bool divided = false, bool wide = false, bool open = false)
        {
            var r = Paper();
            HWall(r, 20, -1, 19.5, 34.5, 3); VWall(r, 20, -1, 19.5, 34.5, 3); VWall(r, 34, 1, 19.5, 34.5, 3);
            HWall(r, 30, 1, 20, 30.5, 3); VWall(r, 30.5, -1, 30, 34, 3); HWall(r, 34, 1, 19.5, wide ? 30.75 : 31, 3);
            HWall(r, 34, 1, wide ? 33.8 : 33.6, 34.5, 3);
            if (stub) { HWall(r, 30, 1, 33.4, 34, 3); }
            if (doors) { HLine(r, 30.2, 30.5, 33.5, 2); }
            if (passing) HLine(r, 30, 16, 60, 2);
            if (open) Fill(r, 33.8, 30.6, 34.7, 33.8, 255);
            // A step in the floor across the passage, and a wall in the closet beside it.
            if (step) HLine(r, 32, 30.5, 34, 2);
            if (divided) HWall(r, 32, 1, 20, 30, 3);
            // A bathroom door in the side of the passage.
            if (side) Fill(r, 29.9, 30.8, 30.6, 32.7, 255);
            return r;
        }
        var whole = FindScaled(Bedroom(), At(26, 25), []);
        Console.WriteLine($"INFO  passage to the door: {(whole == null ? null : Area(whole.Corners)):0.00} (154), {whole?.Corners.Length} corners, {whole?.Warning}");
        test("Find room with scale: the passage from a bedroom to its door is part of the room", whole?.Corners.Length == 6 && Sure(whole, 154));
        foreach (var (turn, seed, area) in new[] { (1, At(94, 25), 154m), (2, At(94, 59), 154m) })
            test($"Find room with scale: the passage is found on every side ({turn})", FindScaled(Turned(Bedroom(), turn), seed, []) is { Corners.Length: 6 } t && Sure(t, area));
        var frame = FindScaled(Bedroom(stub: true), At(26, 25), []);
        test("Find room with scale: an opening with the stub of a door frame is a door to another room", frame != null && Near(Area(frame.Corners), 140, 2));
        var shut = FindScaled(Bedroom(doors: true), At(26, 25), []);
        test("Find room with scale: behind doors drawn across the opening is a closet and no passage", shut != null && Near(Area(shut.Corners), 140, 2));
        test("Find room with scale: a grid line that runs on past the room does not close the passage", FindScaled(Bedroom(passing: true), At(26, 25), []) is { Corners.Length: 6 } grid && Near(Area(grid.Corners), 154, 2));
        test("Find room with scale: the passage ends at a wall and not at a line across its floor", FindScaled(Bedroom(step: true), At(26, 25), []) is { Corners.Length: 6 } floor && Near(Area(floor.Corners), 154, 2));
        test("Find room with scale: a wall inside the closet beside it does not end the passage", FindScaled(Bedroom(divided: true), At(26, 25), []) is { Corners.Length: 6 } shelf && Near(Area(shelf.Corners), 154, 2));
        test("Find room with scale: a hall open to the side is no passage of the room", FindScaled(Bedroom(open: true), At(26, 25), []) is { } hall && Near(Area(hall.Corners), 140, 2));
        test("Find room with scale: the end of a passage that is nearly all door is not flagged", Sure(FindScaled(Bedroom(wide: true), At(26, 25), []), 154));
        test("Find room with scale: a bathroom may open off the passage", FindScaled(Bedroom(side: true), At(26, 25), []) is { Corners.Length: 6 } off && Near(Area(off.Corners), 154, 2));
        // The same with 14 ft to the end, which is a hall.
        var deep = Paper();
        HWall(deep, 20, -1, 19.5, 34.5, 3); VWall(deep, 20, -1, 19.5, 30.5, 3); VWall(deep, 34, 1, 19.5, 44.5, 3); HWall(deep, 30, 1, 20, 30.5, 3);
        VWall(deep, 30.5, -1, 30, 44, 3); HWall(deep, 44, 1, 25, 31, 3); HWall(deep, 44, 1, 33.6, 34.5, 3);
        test("Find room with scale: an opening to a hall 14 ft long is not followed", FindScaled(deep, At(26, 25), []) is { } hallway && Near(Area(hallway.Corners), 140, 2));
        var bath = FindNamed(Bedroom(side: true), At(26, 25), [], ("BATH", 25, 27));
        test("Find room with scale: nothing opens off a bathroom that way", bath != null && Near(Area(bath.Corners), 140, 2));
    }
    // Mirrored left to right, and for 2 also top to bottom.
    static Raster Turned(Raster r, int how)
    {
        var t = Paper();
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            Array.Copy(r.Pixels, 4 * (y * W + x), t.Pixels, 4 * ((how == 2 ? H - 1 - y : y) * W + W - 1 - x), 4);
        return t;
    }

    // Two rooms joined through doorways show no long wall inside, but their names do.
    static void TwoNames(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 36, 30, 3);
        test("Find room: the names of a bedroom and a bathroom inside one outline are reported",
            FindNamed(r, At(26, 26), [], ("BEDROOM #3", 24, 23), ("ENSUITE #3", 33, 23))?.Warning == "\"ENSUITE #3\" and \"BEDROOM #3\" are both printed inside this outline. It may cover more than one room.");
        test("Find room: a bathroom named beside the outline is not", FindNamed(r, At(26, 26), [], ("BEDROOM #3", 24, 23), ("ENSUITE #3", 40, 23)) is { Warning: null });
        test("Find room: a note about a bathroom in a bedroom names no second room", FindNamed(r, At(26, 26), [], ("BEDROOM #3", 24, 23), ("SEE BATH DETAIL", 33, 23)) is { Warning: null });
        test("Find room: one name for both is not two rooms", FindNamed(r, At(26, 26), [], ("BEDROOM / BATH", 24, 23), ("STORAGE", 33, 23)) is { Warning: null });
    }

    // Scan building with the outlines of Find room where those are clear.
    static PageScan Scanned(Raster r, params (string Name, double X, double Y)[] names) =>
        ScanRooms.Detect(r, Scale, names.Select(n => new TextPiece(n.Name, At(n.X, n.Y), 8) { W = 20, H = 8 }).ToList());
    static void Tell(string what, PageScan scan)
    {
        Console.WriteLine($"INFO  {what}: scan alone {string.Join(", ", scan.Scanned.Select(s => $"{s.Area:0}"))}; missed {string.Join(", ", scan.Missed.Select(m => m.Text))}");
        for (int i = 0; i < scan.Rooms.Count; i++) Console.WriteLine($"INFO      {scan.Rooms[i].Area:0.0} | {scan.Notes[i]} | {scan.Doubts[i]} | {scan.Loose[i]} | gaps {string.Join(" ", scan.Rooms[i].Gaps.Select(g => $"{g.Edge}:{g.Width}"))}");
    }
    static void ScanTakesOver(Action<string, bool> test)
    {
        // The scan does not see grey walls, so it runs a 16 x 14 = 224 and a 14 x 14 = 196 sq ft room together.
        // The larger one has a door 3 ft wide in its lower wall.
        const byte grey = 150;
        static void Grey(Raster r, double x0, double y0, double x1, double y1)
        {
            for (double d = 0; d <= .5; d += .5)
            {
                HLine(r, y0 - d, x0 - .5, x1 + .5, 3, grey); HLine(r, y1 + d, x0 - .5, x1 + .5, 3, grey);
                VLine(r, x0 - d, y0 - .5, y1 + .5, 3, grey); VLine(r, x1 + d, y0 - .5, y1 + .5, 3, grey);
            }
        }
        static Raster Pair()
        {
            var r = Paper();
            Box(r, 20, 20, 50.5, 34, 3); Fill(r, 24, 33.8, 27, 34.8, 255);
            foreach (double x in new[] { 36, 36.5 }) VLine(r, x, 20.2, 33.8, 3, grey);
            return r;
        }
        var pair = Scanned(Pair()); Tell("two rooms run together by the scan", pair);
        test("Scan building: rooms the scan runs together get the outlines of Find room", pair.Scanned.Count == 1 && pair.Rooms.Count == 2
            && Near(pair.Rooms[0].Area, 224, 1) && Near(pair.Rooms[1].Area, 196, 1) && pair.Doubts.All(d => d == null) && pair.Loose.All(l => !l));
        test("Scan building: a room taken over says so with the area it had", pair.Notes.All(n => n == "Outline from Find room. Scan building has 427 sq ft here."));
        test("Scan building: an outline from Find room has its door, and no opening in a wall the scan does not see",
            pair.Rooms.Count == 2 && pair.Rooms[0].Gaps is [{ Edge: 2, Width: >= 2.7m and <= 3.3m }] && pair.Rooms[1].Gaps.Length == 0);

        // Beside that door the wall is grey for 7 ft. For the scan all 10 ft are open.
        var beside = Pair(); Fill(beside, 24, 33.8, 34, 34.8, 255);
        foreach (double y in new[] { 34, 34.5 }) HLine(beside, y, 27, 34, 3, grey);
        var door = Scanned(beside); Tell("a door beside a wall the scan does not see", door);
        test("Scan building: a door stays at its place when the wall beside it is taken out of the opening", door.Rooms.Count == 2
            && door.Rooms[0].Gaps is [{ Edge: 2, Offset: >= 8.5m and <= 9.3m, Width: >= 2.7m and <= 3.3m }]);

        // Of the 427 sq ft the scan has, a grey closet takes 1.5 x 14 ft and its wall .5 x 14 ft more. That is less than the two may differ.
        var closet = Paper();
        Box(closet, 20, 20, 50.5, 34, 3);
        foreach (double x in new[] { 48.5, 49 }) VLine(closet, x, 20.2, 33.8, 3, grey);
        var close = Scanned(closet); Tell("nearly the same size", close);
        test("Scan building: Find room is also taken where the two are nearly the same", close.Rooms.Count == 1 && Near(close.Rooms[0].Area, 399, 1) && close.Notes[0] == "Outline from Find room. Scan building has 427 sq ft here.");

        // Furniture closes off the smaller room, so only the larger one is clear.
        var third = Pair();
        foreach (double x in new[] { 39.0, 42, 45 }) Fill(third, x, 20.5, x + .2, 33.5);
        var rest = Scanned(third); Tell("the rest of a room", rest);
        test("Scan building: what is left of a replaced outline is mentioned", rest.Notes.Any(n => n == "Outline from Find room. Scan building has 266 sq ft here. About 42 sq ft of that is in no outline now."));

        // A 16 x 14 ft room the scan sees and a 14 x 14 = 196 sq ft room in grey it does not.
        static Raster Extra(bool open = false)
        {
            var r = Paper();
            Box(r, 20, 20, 36, 34, 3); Grey(r, 60, 20, 74, 34);
            if (open) Fill(r, 73.8, 20.2, 74.8, 33.8, 255);
            return r;
        }
        var named = Scanned(Extra(), ("OFFICE", 66, 26)); Tell("a room the scan misses", named);
        test("Scan building: a room it has no outline for is added", named.Scanned.Count == 1 && named.Rooms.Count == 2 && Near(named.Rooms[1].Area, 196, 1)
            && named.Notes[1] == "Added by Find room. Check that it is on the floor plan and not in a section." && named.Loose[1] && named.Missed.Length == 0);
        test("Scan building: a room it has right keeps its outline without a word", named.Rooms.Count == 2 && named.Rooms[0].Corners.SequenceEqual(named.Scanned[0].Corners) && named.Notes[0] == null && named.Doubts[0] == null);
        var unnamed = Scanned(Extra());
        test("Scan building: an added room is left for the user to decide", unnamed.Loose is [false, true] && unnamed.Doubts[1] == null
            && unnamed.Notes[1] == "Added by Find room. No room name was recognised in it, so check that it is a room and not a balcony, a roof or a detail.");
        test("Scan building: a deck is not added as a room", Scanned(Extra(), ("DECK", 66, 26)).Rooms.Count == 1);
        var missed = Scanned(Extra(open: true), ("OFFICE", 66, 26), ("OFFICE", 100, 60), ("SEE OFFICE", 68, 31), ("OFFICE LIGHTS AND SPRINKLERS", 68, 22), ("CL", 63, 23)); Tell("a room open to one side", missed);
        test("Scan building: a named room without an outline is reported, a name in a schedule or a note is not", missed.Rooms.Count == 1 && missed.Missed is [{ Text: "OFFICE", At.X: < 600 }]);

        // A washroom 2.9 ft wide falls between the points where walls on four sides are looked for. Its name finds it, once for two names.
        var narrow = Paper();
        Box(narrow, 20, 20, 36, 34, 3); Box(narrow, 60, 20, 62.9, 27, 3);
        var small = Scanned(narrow, ("WC", 61.4, 22), ("POWDER", 61.4, 25)); Tell("a narrow washroom with two names", small);
        test("Scan building: a room name leads to its room, and two names to one outline", Scanned(narrow).Rooms.Count == 1 && small.Rooms.Count == 2 && Near(small.Rooms[1].Area, 20.3m, 3));

        // Nothing divides these 427 sq ft but the names in them.
        var whole = Paper();
        Box(whole, 20, 20, 50.5, 34, 3);
        test("Scan building: one room is one room", Scanned(whole, ("KITCHEN", 24, 24), ("KITCHEN", 27, 26)) is { Rooms.Count: 1, Doubts: [null] });
        test("Scan building: a bathroom and a kitchen in one outline are always marked", Scanned(whole, ("BATH", 24, 24), ("KITCHEN", 44, 24)).Doubts is
            ["\"BATH\" and \"KITCHEN\" are both printed inside it, so it may be more than one room"]);
        test("Scan building: two bedrooms in one outline are always marked", Scanned(whole, ("BEDROOM 1", 24, 24), ("BEDROOM 2", 44, 24)).Doubts is
            ["\"BEDROOM 1\" and \"BEDROOM 2\" are both printed inside it, so it may be more than one room"]);

        // A line across the room, for the scan a wall and for Find room none. One of the two is wrong.
        var lined = Paper();
        Box(lined, 20, 20, 50.5, 34, 3); VLine(lined, 38, 20.2, 33.8, 3);
        var halves = Scanned(lined); Tell("two rooms for the scan and one for Find room", halves);
        test("Scan building: an outline that takes in two of the scan is always marked", halves.Scanned.Count == 2 && halves.Rooms.Count == 1 && Near(halves.Rooms[0].Area, 427, 1)
            && halves.Doubts[0] is string split && System.Text.RegularExpressions.Regex.IsMatch(split, "^Scan building has 2 outlines here, of 2[45][0-9] and 17[0-9] sq ft, so it may be more than one room$"));

        // A room that stands free inside a scanned one: the scan has both, and the smaller one must not vanish without a word.
        var island = Paper();
        Box(island, 20, 20, 60, 44, 3); Box(island, 38, 30, 44, 34, 3);
        foreach (double y in new[] { 29.2, 33.8 }) Fill(island, 39.8, y, 42.2, y + 1, 255);
        var over = Scanned(island, ("STORAGE", 41, 32)); Tell("a room inside a room", over);
        test("Scan building: a scanned room that Find room takes in with another is mentioned", over.Rooms.Count == 1 && over.Scanned.Count == 2 && over.Missed.Length == 0
            && over.Doubts[0] is string both && both.StartsWith("Scan building has 2 outlines here, of 960 and "));

        // Outlines made up for the rule itself: across the lower wall, all inside, a sliver along the wall and beside it.
        static Space Made(double x0, double y0, double x1, double y1) => new([At(x0, y0), At(x1, y0), At(x1, y1), At(x0, y1)], (decimal)((x1 - x0) * (y1 - y0)), []);
        var made = Made(20, 20, 50, 40);
        const string Across = "Find room gives another outline that runs across it or lies inside it";
        test("Scan building: a scanned outline that Find room has another one across or inside is marked",
            ScanRooms.Crossed(made, [Made(30, 38, 38, 46)], Scale) == Across && ScanRooms.Crossed(made, [Made(70, 20, 80, 30), Made(30, 25, 35, 30)], Scale) == Across);
        test("Scan building: outlines that only touch are not marked", ScanRooms.Crossed(made, [Made(30, 39.5, 38, 47), Made(50.5, 20, 60, 40)], Scale) == null);

        // A corner cut off at 45 degrees, which Find room can only square off.
        var cut = Paper();
        Box(cut, 20, 20, 40, 34, 3);
        for (double d = 0; d <= .5; d += .5) for (double t = 0; t < 5; t += .02) { double x = 35 + t + d * .7, y = 20 + t - d * .7; Fill(cut, x - .08, y - .08, x + .08, y + .08); }
        var slanted = ScanRooms.Detect(cut, Scale, diagonals: true); Tell("a slanted wall", slanted);
        test("Scan building: a scanned room with a slanted wall keeps it", slanted.Rooms is [{ Corners.Length: 5, Area: > 263 and < 270 }] && slanted.Notes[0] == null);

        // Two short walls from both sides. Clicks beside them stop there, others see the whole room.
        var stubs = Paper();
        Box(stubs, 20, 20, 50.5, 34, 3);
        foreach (double x in new[] { 30.0, 30.5 }) { VLine(stubs, x, 20.2, 25.2, 3, grey); VLine(stubs, x, 28.8, 33.8, 3, grey); }
        var warned = Scanned(stubs); Tell("short walls inside", warned);
        test("Scan building: an outline Find room has a warning for is not taken", warned.Rooms.Count == 1 && Near(warned.Rooms[0].Area, 427, 1) && warned.Doubts[0] != null);

        // Dots like the ones of a floor pattern stand wherever a second click would go, so only one click gives an outline.
        var dotted = Extra();
        for (int u = 1; u < 10; u++) for (int v = 1; v < 10; v++) Fill(dotted, 60 + 1.4 * u - .15, 20 + 1.4 * v - .15, 60 + 1.4 * u + .15, 20 + 1.4 * v + .15);
        var once = Scanned(dotted, ("OFFICE", 65, 25)); Tell("one click only", once);
        test("Scan building: an outline that no other click in the room confirms is not taken", once.Rooms.Count == 1 && once.Missed.Length == 1);

        // A sheet 120 x 84 ft with its frame, a dark edge from scanning and a 16 x 14 ft room. The title block is a column
        // from x = 100 or a strip from y = 70, with a small gap in its line and boxes the size of rooms.
        static Raster Sheet(double column = 0, double strip = 0, double from = 3, double to = 81)
        {
            var r = Paper();
            Fill(r, 119.8, 0, 120, 84);
            foreach (double x in new[] { 3.0, 117 }) VLine(r, x, 3, 81, 3);
            foreach (double y in new[] { 3.0, 81 }) HLine(r, y, 3, 117, 3);
            Box(r, 20, 20, 36, 34, 3);
            if (column > 0) { VLine(r, column, from, to, 3); Fill(r, column - 1, 60, column + 1, 60.1, 255); foreach (double y in new[] { 20.0, 34, 52 }) HLine(r, y, column, 117, 3); }
            if (strip > 0) { HLine(r, strip, 3, 117, 3); foreach (double x in new[] { 20.0, 40, 58 }) VLine(r, x, strip, 81, 3); }
            return r;
        }
        // Without the outlines between the frame and the dark edge.
        static (Space Room, string? Doubt, string? Note)[] Framed(PageScan s) => [.. s.Rooms.Zip(s.Doubts, s.Notes).Where(r => r.First.Corners.Any(c => c.X < At(116, 0).X))];
        static bool Marked(PageScan s, Func<Pt, bool> beside, int boxes) => Framed(s) is var all && all.Length == boxes + 1
            && all.All(r => r.Room.Corners.All(beside) ? r.Doubt == ScanRooms.Beside && r.Note == null : Near(r.Room.Area, 224, 1) && r.Doubt == null);
        var titled = Scanned(Sheet(column: 100)); Tell("a title block at the right", titled);
        test("Scan building: boxes of a title block at the right are marked, a room of the plan is not", Marked(titled, c => c.X >= At(99.8, 0).X, 4));
        var below = Scanned(Sheet(strip: 70)); Tell("a title block below", below);
        test("Scan building: boxes of a title block below are marked", Marked(below, c => c.Y >= At(0, 69.8).Y, 4));
        // The scan does not see grey lines.
        var pale = Sheet(column: 100); Fill(pale, 100.2, 4, 116.8, 80.8, 255); Grey(pale, 102, 40, 115, 54);
        test("Scan building: nothing is added in a title block", Scanned(pale, ("OFFICE", 108, 46)) is { Rooms: var kept } && !kept.Any(r => Near(r.Area, 182, 3)));
        // A wall that is not as long as the frame, a line as long as the frame further left, and no line at all.
        static bool Unmarked(PageScan s, decimal area) => Framed(s) is var all && all.All(r => r.Doubt != ScanRooms.Beside) && all.Any(r => Near(r.Room.Area, area, 2));
        var walled = Scanned(Sheet(column: 100, from: 12, to: 78)); Tell("a long wall", walled);
        test("Scan building: a room behind a long wall is not in the title block", Unmarked(walled, 238));
        var middle = Scanned(Sheet(column: 84)); Tell("a line further left", middle);
        test("Scan building: a line in the middle of the sheet begins no title block", Unmarked(middle, 462));
        var plain = Sheet(); Box(plain, 95, 20, 110, 34, 3);
        test("Scan building: a room near the edge of a sheet is no title block", Unmarked(Scanned(plain), 210));
        var bare = Paper(); Box(bare, 92, 20, 104, 50, 3); Box(bare, 104.5, 20, 115, 50, 3);
        test("Scan building: a sheet without a frame has no title block", Unmarked(Scanned(bare), 315) && Unmarked(Scanned(bare), 360));

        // Two lines of the grid as long as each other, the lower one in the last quarter of the sheet, and dimension lines across it.
        var grid = Paper(); HLine(grid, 10, 3, 117, 1); HLine(grid, 66, 3, 117, 1); Box(grid, 20, 68, 36, 80, 3);
        for (int x = 50; x < 115; x += 5) VLine(grid, x, 56, 76, 1);
        var gridded = Scanned(grid); Tell("a room behind a line of the grid", gridded);
        test("Scan building: a line of the grid that other lines cross begins no title block", Unmarked(gridded, 192));

        string All(PageScan s) => string.Join("|", s.Rooms.Select((r, i) => $"{string.Join(" ", r.Corners.Select(c => $"{c.X},{c.Y}"))} {s.Notes[i]} {s.Doubts[i]}"));
        string first = All(Scanned(third));
        test("Scan building: the result is the same every time", Enumerable.Range(0, 5).All(_ => All(Scanned(third)) == first));
        // Esc during the clicks, reported by the first of them.
        using var stop = new CancellationTokenSource();
        bool stopped = false; string told = "";
        try { ScanRooms.Detect(third, Scale, token: stop.Token, progress: new Told(t => { told = t; stop.Cancel(); })); }
        catch (OperationCanceledException) { stopped = true; }
        test("Scan building: says how far it is and stops when cancelled", stopped && System.Text.RegularExpressions.Regex.IsMatch(told, "^[1-9] of [1-9]$"));
        string refused = "";
        try { ScanRooms.Detect(third, Scale, progress: new Told(_ => throw new ArgumentException("no room"))); }
        catch (Exception e) { refused = e.Message; }
        test("Scan building: what goes wrong in one room is told in its own words", refused == "no room");
    }
    sealed class Told(Action<string> say) : IProgress<string> { public void Report(string value) => say(value); }

    // Bathrooms that end at a shower or a line across the room instead of the wall.
    static void CutBathrooms(Action<string, bool> test)
    {
        // Side walls 12 or 18 ft long and 6 ft apart, across them a short piece of wall with the glass and the curb of a shower beside it, and the back wall 3.5 ft behind.
        static Raster Shower(double top = 20, bool broken = false, double deep = 4)
        {
            var r = Paper();
            Box(r, 20, top, 26, 28 + deep, 3);
            HWall(r, 28, 1, 20, 22, 3); HLine(r, 28, 22, 26, 3); Fill(r, 22.2, 28.1, 25.8, 28.25, 205); HLine(r, 28.3, 22.2, 25.8, 1);
            // The walls of a closet or another room break the faces of the walls they meet.
            if (broken) foreach (double x in new[] { 20.0, 26 }) Fill(r, x - .1, 28.1, x + .1, 28.45, 255);
            return r;
        }
        const string Strip = "A strip of about 23 sq ft beside one side is left out. If it is a tub or shower, a counter or shelves of this room, trace the room instead.";
        var room = FindScaled(Shower(), At(23, 24), []);
        test("Find room: a shower behind glass and a short wall is asked about in a small room", room != null && Near(Area(room.Corners), 48, 2) && room.Warning == Strip);
        test("Find room: also where the room is named as a bathroom", FindNamed(Shower(16), At(23, 24), [], ("BATH", 23, 25))?.Warning == Strip);
        test("Find room: in a room as large as a bedroom the same is a closet", FindScaled(Shower(16), At(23, 24), []) is { Warning: null } large && Near(Area(large.Corners), 72, 2));
        test("Find room: a wall that breaks the walls it meets is not taken for a shower", FindScaled(Shower(broken: true), At(23, 24), []) is { Warning: null });
        test("Find room: a space behind a wall too shallow for a tub is not taken for one", FindNamed(Shower(deep: 1.8), At(23, 24), [], ("BATH", 23, 25)) is { Warning: null });
        var open = Shower(); Fill(open, 23.4, 27.8, 24.4, 28.8, 255);
        test("Find room: nor one with an opening in its front", FindNamed(open, At(23, 24), [], ("BATH", 23, 25)) is { Warning: null } entry && Near(Area(entry.Corners), 48, 2));
        // Filled walls run on into each other, so nothing breaks their faces.
        var filled = Paper();
        foreach (double x in new[] { 19.5, 26 }) Fill(filled, x, 19.5, x + .5, 32.5);
        foreach (double y in new[] { 19.5, 28, 32 }) Fill(filled, 19.5, y, 26.5, y + .5);
        test("Find room: a filled wall is not taken for the front of a shower", FindNamed(filled, At(23, 24), [], ("BATH", 23, 25)) is { Warning: null } solid && Near(Area(solid.Corners), 48, 2));

        // A beam drawn as two lines runs across the room and through both walls, 2.4 ft before the lower wall. Most of that wall is an opening, so the scan is not sure of its outline.
        var beam = Paper();
        Box(beam, 20, 20, 27.5, 27, 3); Fill(beam, 20.5, 26.9, 25, 27.7, 255);
        HLine(beam, 24.6, 10, 40, 3); HLine(beam, 25.2, 10, 40, 3);
        List<Space> scan = [new(Corners(20, 20, 27.5, 27), 52.5m, [])];
        var bath = FindNamed(beam, At(23, 22), scan, ("BATH", 24, 23));
        test("Find room: another outline with room for a tub is mentioned in a bathroom", bath != null && Near(Area(bath.Corners), 34.5m, 2) && bath.Warning is string more
            && more.StartsWith("Scan building has 18 sq ft more for this bathroom. If a tub, a shower or another part of the room is left out here, trace the room instead."));
        var longer = Paper();
        Box(longer, 20, 20, 27.5, 32, 3); Fill(longer, 20.5, 31.9, 25, 32.7, 255);
        HLine(longer, 24.6, 10, 40, 3); HLine(longer, 25.2, 10, 40, 3);
        test("Find room: a scanned outline larger by another room is not", FindNamed(longer, At(23, 22), [new(Corners(20, 20, 27.5, 32), 90, [])], ("BATH", 24, 23)) is { Warning: null });
        test("Find room: and not in other rooms", FindNamed(beam, At(23, 22), scan, ("OFFICE", 24, 23)) is { Warning: null });
    }

    // Room names that cannot be right for an outline.
    static void NamesAgainstOutlines(Action<string, bool> test)
    {
        var r = Paper();
        Box(r, 20, 20, 36, 30, 3);
        Space space = new(Corners(20, 20, 36, 30), 160, []);
        string? Click(params (string, double, double)[] words) => FindNamed(r, At(26, 26), [], words)?.Warning;
        test("Find room: a closet named in the outline of a bedroom is reported", Click(("BEDROOM 3", 24, 23), ("W.I.C.", 33, 23))
            == "\"W.I.C.\" and \"BEDROOM 3\" are both printed inside this outline. If the closet has walls of its own, trace the two separately.");
        test("Find room: a closet beside it, a centre line or a note about a closet is not", Click(("BEDROOM 3", 24, 23), ("W.I.C.", 40, 23)) == null
            && Click(("BEDROOM 3", 24, 23), ("CL 2", 33, 23)) == null && Click(("BEDROOM 3", 24, 23), ("CLOSET ROD", 33, 23)) == null);
        test("Scan review: a closet named in the outline of a bedroom is reported", Doubt(r, Words(("BEDROOM 3", 24, 23), ("W.I.C.", 33, 23)), space)
            == "\"W.I.C.\" and \"BEDROOM 3\" are both printed inside it, so it may take in a closet with walls of its own");

        test("Find room: a closet of 160 sq ft is reported", Click(("CLOSET", 24, 23))
            == "\"CLOSET\" is printed inside this outline, but 160 sq ft is far more than such a room usually has. Check every edge against the plan.");
        test("Scan review: a closet of 160 sq ft is reported", Doubt(r, Words(("CLOSET", 24, 23)), space) == "\"CLOSET\" is printed inside it, but 160 sq ft is far more than such a room usually has");
        test("Find room: a storage room of 160 sq ft is not", Click(("STORAGE", 24, 23)) == null);
        // The largest size without a word and what is over it, for each kind of small room.
        foreach (var (name, limit) in new[] { ("CLOSET", 100), ("LINEN CLO", 100), ("WALK-IN CLOSET", 150), ("W.I.C.", 150), ("POWDER ROOM", 60), ("PANTRY", 120), ("ENSUITE", 250), ("BATH 2", 250),
            ("MEN'S WASHROOM", 500), ("ADA TOILET", 500), ("WATER CLOSET", 500), ("ELEV", 120), ("ELEVATOR 2", 120) })
            test($"Room names: the size a {name} may have", RoomWords.TooLarge(Words((name, 24, 23)), space.Corners, limit) == null && RoomWords.TooLarge(Words((name, 24, 23)), space.Corners, limit + 1) == name);
        test("Room names: a name of a larger room beside it, an elevator lobby or a centre line sets no limit", RoomWords.TooLarge(Words(("CLOSET", 24, 23), ("STORAGE", 33, 23)), space.Corners, 900) == null
            && RoomWords.TooLarge(Words(("ELEVATOR LOBBY", 24, 23)), space.Corners, 900) == null && RoomWords.TooLarge(Words(("CL 2", 24, 23)), space.Corners, 900) == null);
        test("Room names: a floor level, coat hooks or powder coated metal is no small room", new[] { "ELEV. 100'-0\"", "ELEV 9'", "ELEV 101.5", "COAT HOOKS", "W.I. RAILING", "POWDER COATED" }
            .All(n => RoomWords.TooLarge(Words((n, 24, 23)), space.Corners, 900) == null) && RoomWords.TooLarge(Words(("ELEV. NO. 2", 24, 23)), space.Corners, 121) != null
            && RoomWords.WithCloset(Words(("CLASSROOM", 24, 23), ("COAT HOOKS", 33, 23)), space.Corners) == null && RoomWords.WithCloset(Words(("HALL", 24, 23), ("COAT CLOSET", 33, 23)), space.Corners) != null);
        test("Room names: a walk-in cooler, a walk-in clinic, a linen store and a coat check may be larger than a closet", new[] { "WALK-IN COOLER", "WALK-IN FREEZER", "WALK-IN CLINIC", "CLEAN LINEN", "SOILED LINEN 114", "LINEN STORAGE", "COAT ROOM", "COAT CHECK" }
            .All(n => RoomWords.TooLarge(Words((n, 24, 23)), space.Corners, 900) == null && RoomWords.WithCloset(Words(("KITCHEN", 24, 23), (n, 33, 23)), space.Corners) == null)
            && RoomWords.TooLarge(Words(("WALK-IN CLOSET", 24, 23)), space.Corners, 900) != null && RoomWords.WithCloset(Words(("BEDROOM", 24, 23), ("LINEN CLOSET", 33, 23)), space.Corners) != null);
        test("Room names: a size from a centre line is no room name", !RoomWords.Title("CL 1'-11\"") && RoomWords.Title("CL 2"));
        test("Room names: of two small rooms the larger limit counts", RoomWords.TooLarge(Words(("CLOSET", 24, 23), ("BATH", 33, 23)), space.Corners, 240) == null
            && RoomWords.TooLarge(Words(("BATH", 24, 23), ("CLOSET", 33, 23)), space.Corners, 240) == null);
        test("Room names: one name for two rooms, or a water closet, names no closet in another room", RoomWords.TooLarge(Words(("BEDROOM / BATH", 24, 23)), space.Corners, 900) == null
            && RoomWords.WithCloset(Words(("BEDROOM", 24, 23), ("HALL / CLOSET", 33, 23)), space.Corners) == null && RoomWords.WithCloset(Words(("BEDROOM", 24, 23), ("WATER CLOSET", 33, 23)), space.Corners) == null);

        // Lettering 4 ft wide and 1 ft high.
        static List<TextPiece> Wide(params (string Text, double X, double Y)[] words) => [.. words.Select(w => new TextPiece(w.Text, At(w.X, w.Y), 8) { W = At(4, 0).X, H = At(1, 0).X })];
        string? Side(params (string, double, double)[] words) => RoomFinder.Find(r, At(26, 26), Scale, [], Wide(words)).Warning;
        test("Find room: a side that runs through the room name is reported", Side(("WC", 36.5, 23))
            == "One side of this outline runs through the room name \"WC\", so a part of the room may be left out. Check that side or trace the room.");
        test("Find room: a name printed close to a wall, or another room's when this one has its own, is not", Side(("WC", 37.8, 23)) == null && Side(("WC", 34.2, 23)) == null && Side(("WC", 36.5, 23), ("OFFICE", 26, 23)) == null);
        test("Scan review: a side that runs through the room name is reported", Doubt(r, Wide(("WC", 36.5, 23)), space) == "one side runs through the room name \"WC\", so a part of the room may be left out");
    }

    // What a scan must not lose when it takes outlines from Find room.
    static void ScanKeepsMarks(Action<string, bool> test)
    {
        const byte grey = 150;
        // The scan has 266 sq ft up to furniture 2.8 ft into the next room. A grey wall ends the outline of Find room 42 sq ft earlier.
        static Raster Two(bool second)
        {
            var r = Paper();
            Box(r, 20, 20, 50.5, 34, 3);
            foreach (double x in new[] { 36.0, 36.5 }) VLine(r, x, 20.2, 33.8, 3, grey);
            if (second) return r;
            foreach (double x in new[] { 39.0, 42, 45 }) Fill(r, x, 20.5, x + .2, 33.5);
            return r;
        }
        var one = Scanned(Two(false)); Tell("one room of a scanned outline", one);
        int at = Array.FindIndex(one.Notes, n => n?.Contains("in no outline now") == true);
        test("Scan building: an outline that leaves out a part of the scanned one is marked", at >= 0
            && one.Doubts[at] == "about 42 sq ft of the outline of Scan building is in no outline now, so a part of this room may be missing");
        test("Scan building: a missing part comes first, also where the names speak against the outline too", Scanned(Two(false), ("BEDROOM", 28, 25), ("W.I.C.", 28, 30)).Doubts.OfType<string>().Any(d =>
            d.StartsWith("about 42 sq ft of the outline of Scan building is in no outline now, so a part of this room may be missing. Find room is not sure of it: \"W.I.C.\" and \"BEDROOM\" are both")));
        test("Scan building: two rooms that fill the scanned outline are not marked", Scanned(Two(true)) is { Rooms.Count: 2 } two && two.Doubts.All(d => d == null));
        // Names or an open corner are a reason to look, not to go back to the outline of the scan that runs two rooms together.
        var hinted = Scanned(Two(true), ("BEDROOM", 28, 25), ("W.I.C.", 28, 30)); Tell("a closet named in a bedroom", hinted);
        test("Scan building: an outline that only the names speak against is taken and marked", hinted.Rooms.Count == 2 && Near(hinted.Rooms[0].Area, 224, 1)
            && hinted.Doubts[0] == "Find room is not sure of it: \"W.I.C.\" and \"BEDROOM\" are both printed inside this outline. If the closet has walls of its own, trace the two separately" && hinted.Doubts[1] == null);

        // A third room behind the second one, filled with furniture. The scan has all three as one.
        var three = Paper();
        Box(three, 20, 20, 48, 34, 3);
        foreach (double x in new[] { 27.0, 27.5, 34, 34.5 }) VLine(three, x, 20.2, 33.8, 3, grey);
        foreach (double x in new[] { 37.0, 40, 43 }) Fill(three, x, 20.5, x + .2, 33.5);
        var part = Scanned(three); Tell("two of three rooms of a scanned outline", part);
        test("Scan building: nor two rooms of a scanned outline with a third one left", part.Notes.Select((n, i) => (n, Doubt: part.Doubts[i])).Where(r => r.n?.Contains("in no outline now") == true).ToArray() is { Length: 2 } both && both.All(r => r.Doubt == null));

        // A room the scan does not see, with one line instead of a wall on its right side.
        static Raster Line()
        {
            var r = Paper();
            Box(r, 20, 20, 36, 34, 3); Box(r, 60, 20, 74, 34, 3);
            foreach (var (x0, y0, x1, y1) in new[] { (59.0, 19.0, 75.0, 35.0) })
                for (int i = 0; i < r.Pixels.Length; i++)
                {
                    int x = i / 4 % W, y = i / 4 / W;
                    if (i % 4 < 3 && x > x0 * Foot && x < x1 * Foot && y > y0 * Foot && y < y1 * Foot && r.Pixels[i] < 128) r.Pixels[i] = grey;
                }
            Fill(r, 74.2, 18.5, 75, 35.5, 255);
            return r;
        }
        var warned = Scanned(Line(), ("OFFICE", 66, 26)); Tell("a named room Find room warns about", warned);
        test("Scan building: a named room without an outline is shown with the warning of Find room, for the user to decide", warned.Scanned.Count == 1 && warned.Rooms.Count == 2 && Near(warned.Rooms[1].Area, 196, 1)
            && warned.Doubts[1] is string why && why.StartsWith("Find room is not sure of it: 1 of its 4 sides does not follow a wall") && !why.Contains("orange") && !why.EndsWith('.')
            && warned.Notes[1] == "Added by Find room. Check that it is on the floor plan and not in a section." && warned.Loose[1] && warned.Missed.Length == 0);
        // Walls on all four sides and one 7 ft long inside, so it is looked at without a name too.
        static Raster Inner()
        {
            var r = Paper();
            Box(r, 20, 20, 36, 34, 3);
            for (double d = 0; d <= .5; d += .5)
            {
                HLine(r, 20 - d, 59.5, 78.5, 3, grey); HLine(r, 34 + d, 59.5, 78.5, 3, grey); VLine(r, 60 - d, 19.5, 34.5, 3, grey); VLine(r, 78 + d, 19.5, 34.5, 3, grey);
                VLine(r, 73 + d, 22, 29, 3, grey);
            }
            return r;
        }
        var inner = Scanned(Inner(), ("OFFICE", 66, 26)); Tell("a wall inside", inner);
        test("Scan building: without a name one that Find room warns about is left out", inner.Rooms.Count == 2 && inner.Doubts.Any(d => d?.Contains("runs inside") == true) && Scanned(Inner()).Rooms.Count == 1);
        test("Scan building: a deck Find room warns about is left out", Scanned(Line(), ("DECK", 66, 26)).Rooms.Count == 1);
        test("Scan building: two names in it add it once", Scanned(Line(), ("OFFICE", 66, 23), ("OFFICE", 66, 31)).Rooms.Count == 2);
    }

    // The left wall stops short of the lower corner while the lower wall runs on, but no wall closes a passage there.
    static void OpenCorners(Action<string, bool> test)
    {
        static Raster Room(double open, bool stub = false, bool line = false)
        {
            var r = Paper();
            HWall(r, 20, -1, 19.5, 36.5, 3); HWall(r, 32, 1, 12, 36.5, 3); VWall(r, 36, 1, 19.5, 32.5, 3); VWall(r, 20, -1, 19.5, 32 - open, 3);
            if (stub) VWall(r, 20, -1, 31.4, 32, 3);
            if (line) VLine(r, 20, 32 - open, 32, 1);
            return r;
        }
        static bool Only(RoomCandidate? c, string? warning) => c != null && Near(Area(c.Corners), 192, 2) && c.Warning == warning;
        test("Find room: a side open for 4 ft at a corner is reported", Only(FindScaled(Room(4), At(28, 25), []), "No wall was found along about 4 ft of one side, beside a corner. If the room goes on there, trace the room instead."));
        test("Find room: an opening as wide as a door is not", Only(FindScaled(Room(2.6), At(28, 25), []), null));
        test("Find room: nor a wide door with a stub at the corner that holds its frame", Only(FindScaled(Room(4, stub: true), At(28, 25), []), null));
        test("Find room: nor one with a line across it", Only(FindScaled(Room(4, line: true), At(28, 25), []), null));
        // A sill or a step just outside most of the opening.
        var sill = Room(4); Fill(sill, 19.65, 28, 19.7, 31.4);
        test("Find room: nor one with a line just outside most of it", Only(FindScaled(sill, At(28, 25), []), null));
        Space space = new(Corners(20, 20, 36, 32), 192, []);
        test("Scan review: a side open for 4 ft at a corner is reported", Doubt(Room(4), null, space) == "no wall was found along about 4 ft of one side, beside a corner, so the room may go on there"
            && Doubt(Room(4, stub: true), null, space) == null);
        // A door 3.4 ft wide beside a corner that points into the room. The wall does not run on there.
        var el = Paper();
        HWall(el, 20, -1, 19.5, 36.5, 3); VWall(el, 36, 1, 19.5, 38.5, 3); HWall(el, 38, 1, 27.5, 36.5, 3); VWall(el, 20, -1, 19.5, 27.5, 3); HWall(el, 27, 1, 19.5, 28, 3); VWall(el, 28, -1, 30.4, 38.5, 3);
        test("Scan review: a door beside a corner that points into the room is not", Doubt(el, null, new([At(20, 20), At(36, 20), At(36, 38), At(28, 38), At(28, 27), At(20, 27)], 200, [])) == null);
    }
}
