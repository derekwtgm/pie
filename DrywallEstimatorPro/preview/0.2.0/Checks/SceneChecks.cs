namespace Drywall;

// 0.2.3.3 §12: the 3D model is built from real geometry and its drawn areas reconcile with the estimate.
public static class SceneChecks
{
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10); // 0.1 ft per page unit
    static Trace Wall(params Pt[] p) => new(Guid.NewGuid(), 1, false, p, 8, 1, []);
    static bool Near(double a, double b, double tol = 1e-6) => Math.Abs(a - b) <= tol * Math.Max(1, Math.Abs(b));

    public static void Run(Action<string, bool> test)
    {
        // Worked example: every trace reconciles, and the drawn total plus what cannot be drawn is 451 sq ft.
        var sample = Documents.Sample(true);
        var pages = sample.Traces.Select(t => t.Page).Distinct().ToArray();
        var scenes = pages.Select(p => SceneBuilder.Build(sample, p)).ToArray();
        double drawn = scenes.Sum(s => s.Rendered + (double)s.NotDrawn);
        test("3D worked example: drawn area plus undrawn parts equals the estimate's 451 sq ft within 0.1%", Near(drawn, 451, .001) && sample.Calculate().Area.Installed == 451);
        test("3D worked example: each measurement reconciles within 0.1%", scenes.All(s => s.Lines.Length > 0 && s.WorstDifference <= .001));
        test("3D worked example: one face per wall segment and one plane per ceiling",
            scenes.Sum(s => s.Faces.Length) == sample.Traces.Sum(t => t.Ceiling || t.ArcThrough != null ? 1 : t.Points.Length - 1));
        var again = pages.Select(p => SceneBuilder.Build(sample, p)).SelectMany(s => s.Faces.Select(f => f.Id)).ToArray();
        var ids = scenes.SelectMany(s => s.Faces.Select(f => f.Id)).ToArray();
        test("3D face IDs are unique and persistent across rebuilds", ids.Distinct().Count() == ids.Length && ids.SequenceEqual(again));

        // A plain 10 ft × 8 ft wall, one face.
        var plain = SceneBuilder.Build([Wall(new(0, 0), new(100, 0))], Scale);
        test("3D plain wall: 80 sq ft drawn", Near(plain.Rendered, 80));
        test("3D plain wall: vertical face from floor to 8 ft", plain.Faces[0].Outline.Min(p => p.Z) == 0 && plain.Faces[0].Outline.Max(p => p.Z) == 8);
        var both = SceneBuilder.Build([Wall(new(0, 0), new(100, 0)) with { Sides = 2 }], Scale);
        test("3D two-sided wall counts both faces: 160 sq ft", Near(both.Rendered, 160) && both.WorstDifference < 1e-9);

        // Placed openings are cut out; the hole area matches the deduction.
        var door = new Opening(3, 7, 1) { Segment = 0, Offset = 2 };
        var window = new Opening(4, 3, 1) { Segment = 0, Offset = 6, Sill = 3 };
        var cut = SceneBuilder.Build([Wall(new(0, 0), new(100, 0)) with { Openings = [door, window] }], Scale);
        test("3D placed door and window cut: 80 − 21 − 12 = 47 sq ft", Near(cut.Rendered, 47) && cut.Faces[0].Holes.Length == 2);
        test("3D window hole sits between 3 ft and 6 ft", cut.Faces[0].Holes[1].Min(p => p.Z) == 3 && cut.Faces[0].Holes[1].Max(p => p.Z) == 6);
        test("3D window hole spans 6 ft to 10 ft along the wall", Near(cut.Faces[0].Holes[1].Min(p => p.X), 6) && Near(cut.Faces[0].Holes[1].Max(p => p.X), 10));
        var arch = new Opening(3, 7, 1) { Segment = 0, Offset = 2, Shape = OpeningShape.RoundHead };
        var arched = SceneBuilder.Build([Wall(new(0, 0), new(100, 0)) with { Openings = [arch] }], Scale);
        test("3D round-head opening reconciles with the estimate within 0.01%", arched.WorstDifference < 1e-4 && arched.Faces[0].Holes[0].Length > 100);
        var loose = new Opening(3, 7, 2);
        var unplaced = SceneBuilder.Build([Wall(new(0, 0), new(100, 0)) with { Openings = [loose] }], Scale);
        test("3D unplaced openings are reported as deducted but not drawn", Near(unplaced.Rendered, 80) && unplaced.NotDrawn == -42 && unplaced.WorstDifference < 1e-9
            && unplaced.Lines[0].Note.Contains("no position"));
        var small = new Opening(1, 1, 1) { Segment = 0, Offset = 1, DeductMinimum = 4 };
        var kept = SceneBuilder.Build([Wall(new(0, 0), new(100, 0)) with { Openings = [small] }], Scale);
        test("3D opening below the deduction minimum is not cut, as in the estimate", kept.Faces[0].Holes.Length == 0 && Near(kept.Rendered, 80) && kept.WorstDifference < 1e-9);
        var twin = new Opening(3, 7, 2) { Segment = 0, Offset = 2 };
        var twins = SceneBuilder.Build([Wall(new(0, 0), new(100, 0)) with { Openings = [twin] }], Scale);
        test("3D a placed opening with count 2 is refused by the estimate's rules and listed, not drawn", twins.Faces.Length == 0 && twins.Notes.Single().Contains("one opening at a time"));

        // A sloped wall top (variable profile) and gable faces.
        var profile = SceneBuilder.Build([Wall(new(0, 0), new(100, 0), new(200, 0)) with { Height = 12, Tops = [8, 12, 8] }], Scale);
        test("3D variable-height wall: two trapezoids of 100 sq ft", Near(profile.Rendered, 200) && profile.Faces.Length == 2 && profile.WorstDifference < 1e-9);
        Trace Lid() => new(Guid.NewGuid(), 1, true, [new(0, 0), new(120, 0), new(120, 200), new(0, 200)], 0, 1, []);
        var vault = CeilingTools.VaultWithGables(Lid(), Scale, 0, 6, 3, 12, true);
        var vs = SceneBuilder.Build(vault, Scale);
        var planes = vs.Faces.Where(f => f.Kind == SurfaceKind.Vaulted).ToArray();
        test("3D vault: two planes rise from the 12 ft eave to the 15 ft ridge", planes.Length == 2 && planes.All(p => Near(p.Outline.Min(q => q.Z), 12) && Near(p.Outline.Max(q => q.Z), 15)));
        test("3D vault planes meet at the ridge line x = 6 ft", planes.All(p => p.Outline.Where(q => Near(q.Z, 15)).All(q => Near(q.X, 6))));
        test("3D vault planes report the ridge as inferred", planes.All(p => p.Note.Contains("ridge")));
        test("3D vault plane areas equal the estimate (6.708 × 20 each)", planes.All(p => Near(p.Area, Math.Sqrt(45) * 20, 1e-6)) && vs.WorstDifference < 1e-6);
        var gables = vs.Faces.Where(f => f.Kind == SurfaceKind.Gable).ToArray();
        test("3D gables: triangles standing on the 12 ft eave, apex at 15 ft", gables.Length == 4 && gables.All(g => g.Outline.Length == 3 && Near(g.Outline.Min(q => q.Z), 12) && Near(g.Outline.Max(q => q.Z), 15)));
        test("3D gables: 18 sq ft per end", Near(gables.Sum(g => g.Area), 36));
        var single = SceneBuilder.Build([Lid() with { RisePer12 = 6, CeilingLevel = 9 }], Scale);
        test("3D single sloped plane rises at its pitch: 9 ft to 15 ft across 12 ft", Near(single.Faces[0].Outline.Min(q => q.Z), 9) && Near(single.Faces[0].Outline.Max(q => q.Z), 15)
            && single.Faces[0].Note.Contains("inferred") && single.WorstDifference < 1e-6);
        var flat = SceneBuilder.Build([Lid() with { CeilingLevel = 9 }], Scale);
        test("3D flat ceiling drawn at its 9 ft level: 240 sq ft", flat.Faces[0].Outline.All(q => q.Z == 9) && Near(flat.Rendered, 240));
        var nolevel = SceneBuilder.Build([Lid(), Wall(new(0, 0), new(100, 0)) with { Height = 10 }], Scale);
        test("3D ceiling with no level is drawn at the highest wall and says so", nolevel.Faces[0].Outline.All(q => q.Z == 10) && nolevel.Faces[0].Note.Contains("No ceiling level"));

        // Curved wall: drawn finely enough to match the analytical length.
        var arc = new Trace(Guid.NewGuid(), 1, false, [new(0, 100), new(200, 100)], 8, 1, []) { ArcThrough = new(100, 0) };
        var curved = SceneBuilder.Build([arc], Scale);
        test("3D curved wall reconciles with its analytical length within 0.001%", curved.WorstDifference < 1e-5 && curved.Faces.Length == 1);
        test("3D curved wall bulges to the arc's middle point", curved.Faces[0].Outline.Any(q => Math.Abs(q.X - 10) < .05 && Math.Abs(q.Y) < 1e-3) && curved.Faces[0].Outline.Min(q => q.Y) > -1e-9);
        var arcLoose = SceneBuilder.Build([arc with { Openings = [new Opening(3, 7, 2)] }], Scale);
        test("3D curved wall: unplaced openings are reported as deducted but not drawn (−42 sq ft)",
            arcLoose.NotDrawn == -42 && Near(arcLoose.Rendered, curved.Rendered) && arcLoose.WorstDifference < 1e-5 && arcLoose.Lines[0].Note.Contains("no position"));
        test("3D Newell area of a unit square tilted 45°", Near(SceneBuilder.Area([new(0, 0, 0), new(1, 0, 0), new(1, 1, 1), new(0, 1, 1)]), Math.Sqrt(2)));
        // Triangles for display: their area equals the face area, so no hole is filled and no gap appears.
        var all = new[] { cut, arched, kept, profile, vs, single, flat, curved, both }.Concat(scenes).SelectMany(x => x.Faces).ToArray();
        var worst = all.Max(fc => Math.Abs(Mesh.Area(Mesh.Triangles(fc)) * fc.Sides - fc.Area) / fc.Area);
        if (Environment.GetEnvironmentVariable("DEP_MESH") == "1")
        {
            foreach (var fc in all) Console.WriteLine($"MESH {fc.Kind} s{fc.Segment} strips {fc.Strips} holes {fc.Holes.Length} face {fc.Area:0.####} mesh {Mesh.Area(Mesh.Triangles(fc)) * fc.Sides:0.####}");
            Console.WriteLine($"ARC {curved.Rendered} {arcDoor0().Rendered} {arcDoor0().Lines[0].Estimate} {Mesh.Area(Mesh.Triangles(arcDoor0().Faces[0]))}");
        }
        Scene arcDoor0() => SceneBuilder.Build([arc with { Openings = [new Opening(3, 7, 1) { Segment = 0, Offset = 5 }] }], Scale);
        test($"3D mesh: triangle area matches every face area within 0.001% ({all.Length} faces)", worst < 1e-5);
        var doorWall = cut.Faces[0]; var tris = Mesh.Triangles(doorWall);
        bool InHole(P3 c) => doorWall.Holes.Any(h => c.X > h.Min(q => q.X) + 1e-9 && c.X < h.Max(q => q.X) - 1e-9 && c.Z > h.Min(q => q.Z) + 1e-9 && c.Z < h.Max(q => q.Z) - 1e-9);
        test("3D mesh: no triangle covers the door or window opening", Enumerable.Range(0, tris.Length / 3).All(i => !InHole(new((tris[3 * i].X + tris[3 * i + 1].X + tris[3 * i + 2].X) / 3, 0, (tris[3 * i].Z + tris[3 * i + 1].Z + tris[3 * i + 2].Z) / 3))));
        var ell = new Trace(Guid.NewGuid(), 1, true, [new(0, 0), new(200, 0), new(200, 100), new(100, 100), new(100, 200), new(0, 200)], 0, 1, []) { CeilingLevel = 8 };
        var ellScene = SceneBuilder.Build([ell], Scale);
        test("3D mesh: L-shaped ceiling triangulates to its 300 sq ft", Near(Mesh.Area(Mesh.Triangles(ellScene.Faces[0])), 300) && Near(ellScene.Rendered, 300));
        var arcDoor = SceneBuilder.Build([arc with { Openings = [new Opening(3, 7, 1) { Segment = 0, Offset = 5 }] }], Scale);
        test("3D curved wall with a placed door: 21 sq ft cut from the drawing and the mesh", arcDoor.WorstDifference < 1e-5 && Near(Mesh.Area(Mesh.Triangles(arcDoor.Faces[0])), arcDoor.Rendered, 1e-5)
            && Near(curved.Rendered - arcDoor.Rendered, 21, 1e-5));
        // A measurement that fails its own checks is listed, not silently dropped.
        var bad = SceneBuilder.Build([Wall(new(0, 0), new(100, 0)) with { Height = 0 }], Scale);
        test("3D invalid measurement is reported, not drawn", bad.Faces.Length == 0 && bad.Notes.Length == 1);
    }
}
