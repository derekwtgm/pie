using System.Globalization;
using System.Text;
using Drywall;

// Writes the geometry validation table and the engine takeoff checks (worked example and upgraded
// databases) from the engine itself. The real-drawing takeoff table (Complete-Takeoff-Validation.csv)
// comes from Checks --takeoff against measured reference rooms.
// Every reference value is worked out by hand in the comment beside it; "actual" is what the
// engine returns now. A row fails if they differ by more than the stated tolerance.
static class ReleaseCsv
{
    static string F(decimal x) => x.ToString("0.######", CultureInfo.InvariantCulture);
    static string Q(string x) => "\"" + x.Replace("\"", "\"\"") + "\"";
    public static async Task Write(string folder, string fixtureDb)
    {
        Directory.CreateDirectory(folder);
        Calibration scale = new(new(0, 0), new(100, 0), 10); // 100 page units = 10 ft
        var rows = new List<(string Example, string Quantity, string Unit, decimal Reference, decimal Actual, decimal Tolerance)>();
        var wall = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 14, 1, []);
        // 10 ft x 14 ft = 140; above 10 ft: 10 x 4 = 40.
        rows.Add(("High work H1: 10 ft wall, 14 ft high", "whole face", "sf", 140, wall.Quantify(scale).Net, 0));
        rows.Add(("High work H1: 10 ft wall, 14 ft high", "area above 10 ft", "sf", 40, HighWork.WallAbove(wall, scale, 10), 0));
        // Window 4 x 3, sill 8: head 11, 1 ft above the line -> 4 sf deducted above; whole face 140 - 12 = 128.
        var win = wall with { Openings = [new Opening(4, 3, 1) { Sill = 8 }] };
        rows.Add(("High work H2: H1 with window 4x3 at 8 ft sill", "whole face", "sf", 128, win.Quantify(scale).Net, 0));
        rows.Add(("High work H2: H1 with window 4x3 at 8 ft sill", "area above 10 ft", "sf", 36, HighWork.WallAbove(win, scale, 10), 0));
        // Round head 4 wide, 12 high, springing at 10: half disc pi x 2^2 / 2 = 6.2832 above the line.
        var arch = wall with { Openings = [new Opening(4, 12, 1) { Shape = OpeningShape.RoundHead }] };
        rows.Add(("High work H3: H1 with 4 ft round head springing at 10 ft", "area above 10 ft", "sf", 33.7168m, HighWork.WallAbove(arch, scale, 10), .0001m));
        // Profile 8-14-8 over two 10 ft segments: each triangle above 10 ft is 10 x (4^2 / (2 x 6)) = 13.3333.
        var gable = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0), new(200, 0)], 14, 1, []) { Tops = [8, 14, 8] };
        rows.Add(("High work H4: 20 ft profiled wall 8-14-8", "whole face", "sf", 220, gable.Quantify(scale).Net, 0));
        rows.Add(("High work H4: 20 ft profiled wall 8-14-8", "area above 10 ft", "sf", 26.6667m, HighWork.WallAbove(gable, scale, 10), .0001m));
        // Gable face on an 8 ft eave, 4 ft high: top at 12, 2 ft above 10 -> 20 sf.
        var onEave = wall with { Height = 4, CeilingLevel = 8 };
        rows.Add(("High work H5: 4 ft gable face on 8 ft eave", "area above 10 ft", "sf", 20, HighWork.WallAbove(onEave, scale, 10), 0));
        // Surface split of the worked example: walls 331 + ceiling 120 = 451.
        var worked = Documents.Sample(true).Calculate();
        rows.Add(("Worked example surface split", "walls", "sf", 331, worked.Surfaces.Where(x => x.Kind == SurfaceKind.Walls).Sum(x => x.Area), 0));
        rows.Add(("Worked example surface split", "flat ceilings", "sf", 120, worked.Surfaces.Where(x => x.Kind == SurfaceKind.Flat).Sum(x => x.Area), 0));
        rows.Add(("Worked example surface split", "sum of types = installed", "sf", 451, worked.Surfaces.Sum(x => x.Area), 0));
        // Metric datum difference: 103.050 - 100.000 m = 3.050 m = 10.0066 ft.
        var slab = Vertical.Read(1, "T/O SLAB 100.000").Single() with { At = new Pt(100, 500) };
        var top = Vertical.Read(1, "T/O WALL 103.050").Single() with { At = new Pt(100, 300) };
        rows.Add(("Metric datum T/O SLAB 100.000 to T/O WALL 103.050", "difference", "ft", 10.0066m, Math.Round(Datums.Difference(slab, top) ?? -1, 4), .0001m));
        // 9'-1 1/8" = 9.09375 ft exactly.
        rows.Add(("Fraction T.O. PLATE 9'-1 1/8\"", "height", "ft", 9.09375m, Vertical.Read(1, "T.O. PLATE 9'-1 1/8\"").Single().Feet, 0));

        // 3D model reconciliation (0.2.3.3): area drawn from the model's own faces, plus deducted parts that
        // cannot be drawn, against the estimate. Tolerance 0.1% of the reference.
        var sample = Documents.Sample(true);
        decimal drawn3d = (decimal)sample.Traces.Select(t => t.Page).Distinct().Select(pg => SceneBuilder.Build(sample, pg)).Sum(sc => sc.Rendered + (double)sc.NotDrawn);
        rows.Add(("3D model of the worked example", "drawn + undrawn area", "sf", 451, Math.Round(drawn3d, 4), .451m));
        // 12 x 10 room, 8 ft walls: 2 x (12 + 10) x 8 = 352.
        Pt[] box = [new(0, 0), new(120, 0), new(120, 100), new(0, 100), new(0, 0)];
        var room = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, false, box, 8, 1, [])], scale);
        rows.Add(("3D model: 12 x 10 ft room, 8 ft walls", "drawn wall area", "sf", 352, Math.Round((decimal)room.Rendered, 4), .352m));
        rows.Add(("3D model: 12 x 10 ft room, 8 ft walls", "triangle mesh area", "sf", 352, Math.Round((decimal)room.Faces.Sum(fc => Mesh.Area(Mesh.Triangles(fc))), 4), .352m));
        // Door 3 x 7 and window 4 x 3 cut from a 10 x 8 wall: 80 - 21 - 12 = 47.
        var cutWall = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 8, 1,
            [new Opening(3, 7, 1) { Segment = 0, Offset = 2 }, new Opening(4, 3, 1) { Segment = 0, Offset = 6, Sill = 3 }])], scale);
        rows.Add(("3D model: 10 x 8 ft wall with door 3x7 and window 4x3", "drawn area", "sf", 47, Math.Round((decimal)cutWall.Rendered, 4), .047m));
        rows.Add(("3D model: 10 x 8 ft wall with door 3x7 and window 4x3", "triangle mesh area", "sf", 47, Math.Round((decimal)Mesh.Area(Mesh.Triangles(cutWall.Faces[0])), 4), .047m));
        // Ceiling 12 x 10 sloped 6/12: plan 120 x sqrt(1 + 0.25) = 134.1641 (estimate's own sloped area).
        var slopedTrace = new Trace(Guid.NewGuid(), 1, true, [new(0, 0), new(120, 0), new(120, 100), new(0, 100)], 0, 1, []) { CeilingLevel = 8, RisePer12 = 6 };
        var sloped = SceneBuilder.Build([slopedTrace], scale);
        rows.Add(("3D model: 12 x 10 ft ceiling sloped 6/12", "drawn plane area", "sf", 134.1641m, Math.Round((decimal)sloped.Rendered, 4), .1342m));
        // Curved wall: half circle of radius 10 ft, 8 ft high: pi x 10 x 8 = 251.3274.
        var arcWall = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, false, [new(0, 100), new(200, 100)], 8, 1, []) { ArcThrough = new(100, 0) }], scale);
        rows.Add(("3D model: half-circle curved wall, radius 10 ft, 8 ft high", "drawn area", "sf", 251.3274m, Math.Round((decimal)arcWall.Rendered, 4), .2513m));
        var geo = new StringBuilder("example,quantity,unit,reference,actual,tolerance,result\n");
        foreach (var r in rows)
            geo.AppendLine($"{Q(r.Example)},{r.Quantity},{r.Unit},{F(r.Reference)},{F(r.Actual)},{F(r.Tolerance)},{(Math.Abs(r.Actual - r.Reference) <= r.Tolerance ? "pass" : "FAIL")}");
        File.WriteAllText(Path.Combine(folder, "Geometry-Validation-Results.csv"), geo.ToString());

        // Complete takeoffs: the worked example and the three 0.2.0 projects after the database upgrade.
        var take = new StringBuilder("project,source,quantity,reference,actual,result\n");
        void Row(string project, string source, string q, decimal reference, decimal? actual) =>
            take.AppendLine($"{Q(project)},{Q(source)},{q},{F(reference)},{(actual is decimal a ? F(a) : "")},{(actual == reference ? "pass" : "FAIL")}");
        Row("Worked example", "built-in sample", "installed sq ft", 451, worked.Area.Installed);
        Row("Worked example", "built-in sample", "preliminary sheets", 16, worked.Sheets);
        Row("Worked example", "built-in sample", "price before tax CAD", 383.35m, worked.Subtotal);
        var dir = Path.Combine(Path.GetTempPath(), "dep-release-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        var db = Path.Combine(dir, "projects.db");
        File.Copy(fixtureDb, db);
        var store = new Store(db);
        var plain = store.Load(Guid.Parse("22222222-2222-2222-2222-222222222222")).Calculate();
        Row("0.2.0 database: worked example copy", "upgraded from version 1", "installed sq ft", 451, plain.Area.Installed);
        Row("0.2.0 database: worked example copy", "upgraded from version 1", "preliminary sheets", 16, plain.Sheets);
        Row("0.2.0 database: worked example copy", "upgraded from version 1", "price before tax CAD", 383.35m, plain.Subtotal);
        var full = store.Load(Guid.Parse("11111111-1111-1111-1111-111111111111")).Calculate();
        Row("0.2.0 database: richer project", "upgraded from version 1", "installed sq ft", 563.5m, full.Area.Installed);
        Row("0.2.0 database: richer project", "upgraded from version 1", "preliminary sheets", 20, full.Sheets);
        File.WriteAllText(Path.Combine(folder, "Engine-Takeoff-Checks.csv"), take.ToString());
        Directory.Delete(dir, true);
        Console.WriteLine($"wrote {rows.Count} geometry rows and takeoff rows to {folder}");
        await Task.CompletedTask;
    }
}
