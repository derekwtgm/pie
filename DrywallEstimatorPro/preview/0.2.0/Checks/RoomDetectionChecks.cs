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
        Space Claimed(decimal area) => new(Corners(20, 20, 32, 30), area, []);
        bool Quiet(RoomCandidate? c, decimal area) => c != null && Near(Area(c.Corners), area, 1.5m) && c.Warning == null && c.Unconfirmed.Length == 0;
        // The other result is 107 (12% off) and 102 sq ft (18% off).
        var plain = Room();
        test("Find room with scale: two results 12% apart are the same room", Quiet(FindScaled(plain, At(26, 25), [Claimed(107)]), 120));
        test("Find room with scale: two results 18% apart are not", FindScaled(plain, At(26, 25), [Claimed(102)])?.Warning != null);
        // The scan is made to stop half way, where there is no wall. The walls settle it.
        var half = new Space(Corners(20, 20, 26.1, 30), 61, []);
        test("Find room with scale: a result the walls contradict raises no question about the other", Quiet(FindScaled(plain, At(24, 25), [half]), 120));
        // With two openings 38 of 44 ft is wall, 86%: not enough to settle it.
        test("Find room with scale: an outline with gaps is questioned when the other result differs", FindScaled(Room(1, 2), At(24, 25), [half])?.Warning != null);
        // With four openings 32 of 44 ft is wall, 73%.
        var gaps = Room(0, 1, 2, 3);
        test("Find room with scale: four openings are fine when the scan finds the same room", Quiet(FindScaled(gaps, At(26, 25), [Claimed(120)]), 120));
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
}
