using System.Globalization;

namespace Drywall;

// 0.2.3.3 §19: table-driven checks. Each row is a separate input with an expected value worked out by hand,
// not by the code under test, so any row can fail on its own.
public static class TableChecks
{
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10); // 10 page units = 1 ft
    static bool Near(double a, double b, double tol = 1e-6) => Math.Abs(a - b) <= tol * Math.Max(1, Math.Abs(b));

    public static void Run(Action<string, bool> test)
    {
        var inv = CultureInfo.InvariantCulture;
        // Lengths lettered on dimensions. Expected feet as fractions worked out by hand.
        (string Text, decimal? Feet)[] lengths =
        [
            ("10'-0\"", 10m), ("7'-11\"", 7m + 11m / 12), ("8'-1/2\"", 8m + 0.5m / 12), ("12'-3 3/4\"", 12m + 3.75m / 12),
            ("9' - 6\"", 9.5m), ("0'-6\"", 0.5m), ("0'-0\"", null), ("100'-0\"", 100m), ("8'-12\"", null), ("8'-6 1/0\"", null),
            ("3048", 10m), ("3 048", 10m), ("3048MM", 10m), ("3048 MM", 10m), ("299", null), ("30001", null), ("900MM", 900 / 304.8m),
            ("B2", null), ("8", null), ("8'", 8m), ("8'-0", 8m), ("2400", 2400 / 304.8m), ("EL. 100", null), ("1/2\"", null), ("11'-11 7/8\"", 11m + 11.875m / 12), ("2'-0\"", 2m),
        ];
        foreach (var (text, feet) in lengths)
        {
            var got = Dimensions.Length(text);
            test($"Dimension length \"{text}\" reads as {(feet is decimal f ? f.ToString("0.####", inv) + " ft" : "no length")}",
                feet is null ? got is null : got is decimal g && Math.Abs(g - feet.Value) < 0.00001m);
        }

        // Datum words at the end of a vertical dimension.
        (string Text, string? Kind)[] ends =
        [
            ("U/S OF CEILING", "Ceiling"), ("UNDERSIDE OF GWB", "Ceiling"), ("FIN CLG", "Ceiling"), ("CEILING HEIGHT", "Ceiling"), ("CLG LINE", "Ceiling"),
            ("T/O PLATE", "Plate"), ("TOP OF WALL PLATE", "Plate"), ("TOP PLATE", "Plate"), ("BRG", "Plate"), ("TIO PLATE", "Plate"),
            ("U/S JOIST", "Structure"), ("BOTTOM OF DECK", "Structure"), ("U/S ROOF STRUCTURE", "Structure"), ("IJ/S TRUSS", "Structure"),
            ("T/O FIN FLOOR", "Floor"), ("MAIN FLOOR", "Floor"), ("LEVEL 2", "Floor"), ("FFL", "Floor"), ("T/O SLAB", "Floor"),
            ("GRID A", null), ("ROOM 101", null), ("SEE DETAIL 3/A501", null),
        ];
        foreach (var (text, kind) in ends)
            test($"Dimension end \"{text}\" is {kind ?? "not a datum"}", Dimensions.EndKind(text) == kind);

        // OCR correction candidates: raw text, the expected first suggestion (or none).
        (string Raw, string? First)[] cands =
        [
            ("TIO PLATE", "T/O PLATE"), ("T0O PLATE", null), ("T1O PLATE", "T/O PLATE"), ("TlO", "T/O"), ("TI0 WALL", "T/O WALL"),
            ("IJ/S JOIST", "U/S JOIST"), ("IU/S DECK", "U/S DECK"), ("IJS", "U/S"), ("U1S", "U/S"),
            ("9-0", "9'-0\""), ("9-O", "9'-0\""), ("8'6", "8'-6\""), ("10'-O", "10'-0\""), ("8-6\"", "8'-6\""), ("3O68", "3068"),
            ("T/O PLATE", null), ("ROOM 101", null), ("3068", null), ("8'-6\"", null),
        ];
        foreach (var (raw, first) in cands)
        {
            var got = OcrCandidates.For(raw);
            test($"OCR candidate for \"{raw}\": {(first == null ? "none" : "\"" + first + "\"")}",
                first == null ? got.Count == 0 : got.Count > 0 && got[0].Suggested == first && got[0].Raw == raw && got[0].Why.Length > 0);
        }

        // 3D geometry: closed rectangular rooms of many sizes and heights. Expected area = perimeter × height × sides.
        (double W, double D, decimal H, int Sides)[] rooms =
        [
            (10, 12, 8, 1), (12, 10, 9, 1), (3.5, 7.25, 8, 2), (20, 30, 10, 1), (40, 60, 16, 1), (1, 1, 8, 1), (11.5, 13.75, 8.5m, 1),
            (15, 15, 12, 2), (8, 24, 7.5m, 1), (100, 2, 9, 1), (6.3, 9.7, 8.083m, 1), (25, 18, 14, 1),
        ];
        foreach (var (w, d, h, sides) in rooms)
        {
            Pt[] loop = [new(0, 0), new(w * 10, 0), new(w * 10, d * 10), new(0, d * 10), new(0, 0)];
            var scene = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, false, loop, h, sides, [])], Scale);
            double expect = 2 * (w + d) * (double)h * sides;
            double mesh = scene.Faces.Sum(f => Mesh.Area(Mesh.Triangles(f)) * f.Sides);
            test($"3D room {w}×{d} ft, {h} ft walls, {sides} side(s): drawn {expect:0.##} sq ft, mesh agrees within 0.1%",
                Near(scene.Rendered, expect, 1e-9) && Near(mesh, expect, .001) && scene.Faces.Length == 4);
        }

        // Ceilings: flat plane area = width × depth, at the ceiling level.
        (double W, double D, decimal Level)[] ceilings = [(10, 12, 8), (12.5, 9.25, 9), (30, 40, 10), (2, 50, 8.5m), (7.75, 7.75, 12)];
        foreach (var (w, d, level) in ceilings)
        {
            Pt[] loop = [new(0, 0), new(w * 10, 0), new(w * 10, d * 10), new(0, d * 10)];
            var c = new Trace(Guid.NewGuid(), 1, true, loop, 0, 1, []) { CeilingLevel = level };
            var scene = SceneBuilder.Build([c], Scale);
            var f = scene.Faces.Single();
            test($"3D ceiling {w}×{d} ft at {level} ft: {w * d:0.##} sq ft, flat at {level} ft",
                Near(scene.Rendered, w * d, 1e-9) && f.Outline.All(p => Near(p.Z, (double)level)) && Near(Mesh.Area(Mesh.Triangles(f)), w * d, 1e-6));
        }

        // Openings at many positions along a 20 ft × 9 ft wall: area = 180 − w×h, and the hole lies where it was placed.
        (decimal W, decimal H, decimal Offset, decimal Sill)[] holes = [(3, 7, 0.5m, 0), (2.5m, 6.67m, 10, 0), (6, 4, 7, 3), (4, 4, 15.5m, 2), (1.5m, 1.5m, 18, 6), (8, 8, 6, 0)];
        foreach (var (ow, oh, off, sill) in holes)
        {
            var o = new Opening(ow, oh, 1) { Segment = 0, Offset = off, Sill = sill };
            var scene = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(200, 0)], 9, 1, [o])], Scale);
            var hole = scene.Faces[0].Holes.SingleOrDefault();
            double expect = 180 - (double)(ow * oh);
            test($"3D opening {ow}×{oh} ft at {off} ft, sill {sill} ft: wall {expect:0.##} sq ft, hole in place",
                hole != null && Near(scene.Rendered, expect, 1e-9) && Near(hole.Min(p => p.X), (double)off) && Near(hole.Max(p => p.X), (double)(off + ow))
                && Near(hole.Min(p => p.Z), (double)sill) && Near(hole.Max(p => p.Z), (double)(sill + oh))
                && Near(Mesh.Area(Mesh.Triangles(scene.Faces[0])), expect, .001));
        }

        // Review board effect of one height change on a 10 ft wall, 1 side: area changes by 10 × Δh.
        foreach (var (from, to) in new (decimal, decimal)[] { (8, 9), (8, 10), (9, 8), (8, 8.5m), (10, 12) })
        {
            var t = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], from, 1, []);
            var job = new Project { Name = "Effect", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, Scale).Add(t);
            var eff = ReviewBoard.Preview(job, ReviewBoard.WithHeight(t, to));
            test($"Dashboard effect of changing a 10 ft wall from {from} ft to {to} ft is {10 * (to - from):+0.##;-0.##} sq ft", eff.Area == 10 * (to - from));
        }


        // L-shaped and notched rooms: wall area = perimeter × height; ceiling area by hand (rectangle minus notch).
        (string Name, (double X, double Y)[] Loop, double Perimeter, double Floor)[] shapes =
        [
            ("L 20×15 less 8×6", [(0, 0), (20, 0), (20, 9), (12, 9), (12, 15), (0, 15)], 70, 300 - 48),
            ("L 12×12 less 4×4", [(0, 0), (12, 0), (12, 8), (8, 8), (8, 12), (0, 12)], 48, 144 - 16),
            ("T 30×20", [(0, 0), (30, 0), (30, 8), (20, 8), (20, 20), (10, 20), (10, 8), (0, 8)], 100, 240 + 120),
            ("U 24×16 less 8×10", [(0, 0), (24, 0), (24, 16), (16, 16), (16, 6), (8, 6), (8, 16), (0, 16)], 100, 384 - 80),
        ];
        foreach (var (name, loop, perimeter, floor) in shapes)
        {
            var pts = loop.Select(p => new Pt(p.X * 10, p.Y * 10)).ToArray();
            var walls = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, false, [.. pts, pts[0]], 9, 1, [])], Scale);
            var ceiling = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, true, pts, 0, 1, []) { CeilingLevel = 9 }], Scale);
            var plane = ceiling.Faces.Single();
            test($"3D {name} room: walls {perimeter * 9:0} sq ft, ceiling {floor:0} sq ft, ceiling mesh agrees",
                Near(walls.Rendered, perimeter * 9, 1e-9) && walls.Faces.Length == loop.Length && Near(ceiling.Rendered, floor, 1e-9)
                && Near(Mesh.Area(Mesh.Triangles(plane)), floor, 1e-6));
        }

        // An opening placed on a later segment of a multi-segment wall lands on that segment only.
        foreach (int seg in new[] { 0, 1, 2 })
        {
            var o = new Opening(3, 7, 1) { Segment = seg, Offset = 1 };
            var scene = SceneBuilder.Build([new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0), new(100, 100), new(0, 100)], 8, 1, [o])], Scale);
            test($"3D opening on segment {seg + 1} of a three-segment wall is cut there only: {240 - 21} sq ft",
                Near(scene.Rendered, 240 - 21, 1e-9) && scene.Faces.Select((f, i) => f.Holes.Length == (i == seg ? 1 : 0)).All(b => b));
        }

        // Dashboard filters on a project with walls on two pages and a ceiling.
        var two = new Calibration(new(0, 0), new(100, 0), 10);
        var w1 = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 8, 1, []);
        var w2 = new Trace(Guid.NewGuid(), 2, false, [new(0, 0), new(200, 0)], 9, 1, []) { Locked = true };
        var c1 = new Trace(Guid.NewGuid(), 1, true, [new(0, 0), new(100, 0), new(100, 100), new(0, 100)], 0, 1, []) { CeilingLevel = 8 };
        var board = new Project { Name = "Filters", Drawing = "a.pdf", Pages = 2 }.Calibrate(1, two).Calibrate(2, two).Add(w1).Add(w2).Add(c1);
        var items = ReviewBoard.Items(board);
        test("Dashboard filter by page 2 lists only the page 2 wall", ReviewBoard.Filter(items, page: 2).Select(i => i.Trace).SequenceEqual([w2.Id]));
        test("Dashboard filter by ceiling surface lists only the ceiling", ReviewBoard.Filter(items, surface: items.Single(i => i.Trace == c1.Id).Surface).Select(i => i.Trace).SequenceEqual([c1.Id]));
        test("Dashboard open-only filter leaves out the locked (confirmed) wall", !ReviewBoard.Filter(items, openOnly: true).Any(i => i.Trace == w2.Id) && ReviewBoard.Filter(items, openOnly: true).Length == 2);
        test("Dashboard counts add up to every measurement, zero states included",
            ReviewBoard.Counts(items).Sum(c => c.Count) == 3 && ReviewBoard.Counts(items).Length == ReviewBoard.States.Length && ReviewBoard.Counts(items).Single(c => c.State == HeightStatus.Confirmed).Count == 1);

        // Performance-test plan: n measurements, one ceiling in five; each wall has 2 segments; the scene reconciles.
        foreach (int n in new[] { 10, 25, 50, 100, 250 })
        {
            var p = Performance.Measurements(n);
            int planes = n / 5, walls = n - planes;
            var scene = SceneBuilder.Build(p, 1);
            test($"Performance plan of {n}: {walls} walls and {planes} ceilings, {2 * walls + planes} faces, reconciled within 0.1%",
                p.Traces.Count(t => t.Ceiling) == planes && scene.Faces.Length == 2 * walls + planes && scene.WorstDifference <= .001
                && p.Traces.Select(t => t.Points[0]).Distinct().Count() == n);
        }
    }
}
