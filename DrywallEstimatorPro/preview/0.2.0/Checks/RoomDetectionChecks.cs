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
        // The scan is made to claim the left half, 6 x 10 = 60 sq ft.
        var half = new Space(Corners(20, 20, 26.1, 30), 61, []);
        var split = FindScaled(plain, At(24, 25), [half]);
        Console.WriteLine($"INFO  disagreement: {split?.Warning}");
        test("Find room with scale: disagreement with the scan is stated with both areas",
            split?.Warning is string w && w.Contains("61 sq ft") && (w.Contains("120 sq ft") || w.Contains("121 sq ft")) && Near(Area(split.Corners), 120, 1.5m));
        // An L-shaped room: 22 x 16 ft less an 8.5 x 6.2 ft corner, 352 - 52.7 =
        // 299.3 sq ft. A thin roof edge closes the missing corner, so Find room
        // alone gives the full rectangle, 352. The scan follows the walls and is shown.
        var ell = Paper();
        HWall(ell, 20, -1, 19.5, 34, 3); VWall(ell, 33.5, 1, 20, 25.7, 3); HWall(ell, 26.2, -1, 34, 42.5, 3);
        VWall(ell, 42, 1, 25.7, 36.5, 3); HWall(ell, 36, 1, 19.5, 42.5, 3); VWall(ell, 20, -1, 19.5, 36.5, 3);
        HLine(ell, 20, 34, 42, 1); VLine(ell, 42, 20, 26, 1);
        var bent = FindScaled(ell, At(27, 30));
        Console.WriteLine($"INFO  L-shaped room: {(bent == null ? null : Area(bent.Corners)):0.00} (299.30), {bent?.Warning}");
        test("Find room with scale: the scan's outline is shown where a rectangle cuts across a corner", bent != null && Near(Area(bent.Corners), 299.3m, 2) && bent.Warning != null);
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
        var both = FindScaled(partly, At(26, 28), [new Space(Corners(20, 20, 30, 34), 140, [])]);
        test("Find room with scale: a disagreement does not hide a wall inside the outline", both?.Warning is string w && w.Contains("disagree") && w.Contains("runs inside"));
    }
}
