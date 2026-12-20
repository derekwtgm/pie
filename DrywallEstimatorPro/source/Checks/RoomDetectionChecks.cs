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
    }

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
}
