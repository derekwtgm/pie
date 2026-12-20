namespace Drywall;

// 0.2.3.3 §10: the project hierarchy and its persistent Ids.
public static class HierarchyChecks
{
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10);

    public static void Run(Action<string, bool> test, string folder)
    {
        var sample = Documents.Sample(true);
        var tree = Hierarchy.Build(sample);
        var all = tree.All().ToArray();
        test("Hierarchy: worked example rolls up to the estimate's 451 sq ft", tree.Area == 451 && sample.Calculate().Area.Installed == 451);
        test("Hierarchy: Project › Building › 2 floors (one per calibrated page)", tree.Kind == Hierarchy.ProjectKind && tree.Children.Single().Kind == Hierarchy.Building && tree.Children[0].Children.Length == 2);
        test("Hierarchy: the worked example's wall is under Suite › Room with face A, its board layer and the door",
            all.Single(n => n.Kind == Hierarchy.Wall) is { Area: 331 } w && w.Children.Single() is { Kind: Hierarchy.Face } f &&
            f.Children.Count(c => c.Kind == Hierarchy.Layer) == 1 && f.Children.Count(c => c.Kind == Hierarchy.Opening) == 1);
        test("Hierarchy: the ceiling is a 120 sq ft plane under Room › Ceiling", all.Single(n => n.Kind == Hierarchy.Ceiling).Children.Single() is { Kind: Hierarchy.Plane, Area: 120 });
        test("Hierarchy: every Id is unique", all.Select(n => n.Id).Distinct().Count() == all.Length);
        test("Hierarchy: Ids are the same when built again", Hierarchy.Build(sample).All().Select(n => n.Id).SequenceEqual(all.Select(n => n.Id)));
        var store = new Store(Path.Combine(folder, "hierarchy.db"));
        var pdfPath = Path.Combine(folder, "hierarchy-sample.pdf"); Documents.WriteSample(pdfPath);
        using (var pdf = File.OpenRead(pdfPath)) store.Save(sample, pdf);
        var reopened = Hierarchy.Build(store.Load(sample.Id)).All().Select(n => n.Id).ToArray();
        test("Hierarchy: Ids survive saving and reopening the project", reopened.SequenceEqual(all.Select(n => n.Id)));
        test("Hierarchy: every node Id starts with its parent's Id", Parents(tree));

        // Suites from room names; bulkheads and soffits under the room's ceiling; two-sided walls.
        Trace W(string room, double y) => new(Guid.NewGuid(), 1, false, [new(0, y), new(100, y)], 8, 1, []) { ScannedRoom = room };
        Trace L(string room, double y, string? surface = null) => new(Guid.NewGuid(), 1, true, [new(0, y), new(100, y), new(100, y + 50), new(0, y + 50)], 0, 1, []) { ScannedRoom = room, CeilingLevel = 9, Surface = surface };
        var job = new[] { W("SUITE 101 BEDROOM", 10), W("SUITE 102 BEDROOM", 100), L("SUITE 101 BEDROOM", 10), L("SUITE 101 BEDROOM", 200, SurfaceKind.Soffit),
                W("SUITE 101 BEDROOM", 300) with { Sides = 2, FaceB = [0, 0] }, W("CORRIDOR", 400) with { Surface = SurfaceKind.BulkheadSide, Height = 1 } }
            .Aggregate(new Project { Name = "Suites", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, Scale), (p, t) => p.Add(t));
        var jt = Hierarchy.Build(job); var ja = jt.All().ToArray();
        var suites = ja.Where(n => n.Kind == Hierarchy.Suite).Select(n => n.Name).Order().ToArray();
        test("Hierarchy: rooms are grouped by the suite in their name", suites.SequenceEqual(["No suite", "SUITE 101", "SUITE 102"]));
        test("Hierarchy: duplicate room names in different suites stay apart", ja.Count(n => n.Kind == Hierarchy.Room && n.Name.EndsWith("BEDROOM")) == 2);
        test("Hierarchy: a soffit sits under the ceiling of its room", ja.Single(n => n.Kind == Hierarchy.Soffit).Id.Contains("/ceiling/"));
        test("Hierarchy: a bulkhead side sits under the ceiling of its room", ja.Single(n => n.Kind == Hierarchy.Bulkhead) is { } b && b.Id.Contains("/ceiling/") && b.Id.Contains("room-corridor"));
        test("Hierarchy: a two-sided wall has faces A and B; face B carries its two layers",
            ja.Where(n => n.Kind == Hierarchy.Wall && n.Children.Length == 2).Single().Children is [{ Name: var a }, { Children.Length: 2 } fb] && a.StartsWith("Face A") && fb.Name.StartsWith("Face B"));
        test("Hierarchy: the suite job rolls up to its estimate", jt.Area == job.Calculate().Area.Installed);
        test("Hierarchy: Ids unique across suites, rooms and faces", ja.Select(n => n.Id).Distinct().Count() == ja.Length);
        var renamed = job with { Traces = job.Traces.Select(t => t.ScannedRoom == "CORRIDOR" ? t with { ScannedRoom = "Corridor" } : t).ToArray() };
        var rn = Hierarchy.Build(renamed).All().Where(n => n.Trace != null).Select(n => n.Trace!.Value).ToHashSet();
        test("Hierarchy: renaming a room keeps every measurement in the tree", rn.SetEquals(job.Traces.Select(t => t.Id)));
        test("Hierarchy: room names that read alike still get different Ids",
            Hierarchy.Build(job with { Traces = [W("Bed 1", 10), W("BED-1", 100)] }).All().Where(n => n.Kind == Hierarchy.Room).Select(n => n.Id).Distinct().Count() == 2);
        test("Hierarchy: a page with no scale is left out rather than guessed", Hierarchy.Build(job with { Traces = [.. job.Traces, W("X", 10) with { Page = 2 }], Pages = 2 }).All().All(n => n.Name != "Page 2"));
    }

    static bool Parents(Node n) => n.Children.All(c => c.Id.StartsWith(n.Id + "/") && Parents(c));
}
