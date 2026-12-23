using System.Text.Json;

namespace Drywall;

// Floor heights: the wall height and the ceiling height typed once for a whole page (Engine/FloorHeights.cs).
public static class FloorHeightChecks
{
    // 100 page units are 10 ft, so each 10 x 10 ft room has 40 ft of wall.
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10);
    static Pt[] Square(double x, double y) => [new(x, y), new(x + 100, y), new(x + 100, y + 100), new(x, y + 100)];
    static string Json(object? x) => JsonSerializer.Serialize(x);

    static Project Blank => new Project { Name = "Floors", Customer = "Customer", Company = "Company", Drawing = "Practice.pdf", Pages = 3, Terms = new(Tax: 0) }
        .Calibrate(1, Scale).Calibrate(2, Scale).Calibrate(3, Scale);
    static RoomSelection Pick(int page, int n, string name, decimal height = 8, params Opening[] openings) => new(page, name, new Space(Square(150 * n, 0), 100, []), height, 0, 0, openings);
    // Pages 1 and 2 as Scan building saves them with 8 ft in its settings. Mixed: 12 ft typed for one room in its
    // review, which the scan does not record. Scanned: that room's 12 ft typed in Heights, which does record it.
    static Project Mixed() => BuildingTakeoff.Apply(Blank, [Pick(1, 0, "1 BED"), Pick(1, 1, "2 BATH"), Pick(1, 2, "3 GREAT ROOM", 12), Pick(1, 3, "4 HALL"), Pick(2, 0, "1 LOFT"), Pick(2, 1, "2 STUDY")]);
    static Project Scanned() => Mixed() is var p ? Swap(p, Wall(p, "3 GREAT ROOM") with { HeightSource = "Manual" }) : p;

    static Trace Wall(Project p, string room, int page = 1) => p.Traces.Single(t => !t.Ceiling && t.Page == page && t.ScannedRoom == room);
    static Trace Ceiling(Project p, string room, int page = 1) => p.Traces.Single(t => t.Ceiling && t.Page == page && t.ScannedRoom == room);
    static Trace Now(Project p, Trace t) => p.Traces.Single(x => x.Id == t.Id);
    static Project Swap(Project p, params Trace[] changed) => p with { Traces = p.Traces.Select(x => changed.SingleOrDefault(t => t.Id == x.Id) ?? x).ToArray() };
    static FloorPlan Plan(Project p, decimal? wall, decimal? ceiling, bool replace = false, bool locks = false, int page = 1) => FloorHeights.Plan(p, [new(page, wall, ceiling)], replace, locks);
    static Project Enter(Project p, decimal? wall, decimal? ceiling, bool replace = false, bool locks = false, int page = 1) => Plan(p, wall, ceiling, replace, locks, page).After;
    static string Message(Action action) { try { action(); return ""; } catch (ArgumentException e) { return e.Message; } }

    // Every public value compared one by one, so a value left out of the saved record counts as a difference.
    static bool Equal(object? a, object? b)
    {
        if (a == null || b == null) return a == b;
        if (a is string or decimal or Guid or DateTimeOffset or Enum || a.GetType().IsPrimitive) return a.Equals(b);
        if (a is System.Collections.IEnumerable x && b is System.Collections.IEnumerable y)
        {
            var (left, right) = (x.Cast<object?>().ToArray(), y.Cast<object?>().ToArray());
            return left.Length == right.Length && left.Zip(right).All(p => Equal(p.First, p.Second));
        }
        return a.GetType() == b.GetType() && a.GetType().GetProperties().Where(p => p.GetIndexParameters().Length == 0).All(p => Equal(p.GetValue(a), p.GetValue(b)));
    }

    public static void Run(Action<string, bool> test, Action<string, Action> reject, string folder)
    {
        void Check(string name, bool ok) => test("Floor heights: " + name, ok);
        var job = Scanned();
        string start = Json(job);
        var great = Wall(job, "3 GREAT ROOM");
        Trace[] walls = [Wall(job, "1 BED"), Wall(job, "2 BATH"), Wall(job, "4 HALL")];
        Project Marked(Project p) => HeightResolver.Mark(p, HeightResolver.ProposeAll(p, [], _ => null));

        // Nothing typed, the right page, the right box.
        var idle = FloorHeights.Plan(job, [new(1, null, null), new(2, null, null)], true, true);
        Check("blank boxes change nothing, even with both ticks on", ReferenceEquals(idle.After, job) && idle.Items.Length == 0);
        var sample = Documents.Sample(true);
        Check("the worked example with nothing typed stays at 451 sq ft, 16 sheets and $383.35",
            FloorHeights.Plan(sample, [new(1, null, null), new(2, null, null)], true, true).After is var same && ReferenceEquals(same, sample) && same.Calculate() is { Area.Installed: 451, Sheets: 16, Subtotal: 383.35m });
        var both = Enter(job, 9, 8.5m);
        Check("only the typed page changes", Json(both.Traces.Where(t => t.Page != 1)) == Json(job.Traces.Where(t => t.Page != 1)) && Now(both, walls[0]).Height == 9);
        Check("walls take the wall height and ceilings the ceiling height", walls.All(w => Now(both, w).Height == 9) && both.Traces.Where(t => t.Page == 1 && t.Ceiling).All(t => t is { CeilingLevel: 8.5m, Height: 0 }));
        Check("a wall height alone leaves every ceiling as it was", Json(Enter(job, 9, null).Traces.Where(t => t.Ceiling)) == Json(job.Traces.Where(t => t.Ceiling)));
        Check("a ceiling height alone leaves every wall as it was", Json(Enter(job, null, 9).Traces.Where(t => !t.Ceiling)) == Json(job.Traces.Where(t => !t.Ceiling)));

        // What counts as no height yet. Scan building gives every wall the height from its settings.
        var missing = Marked(job);
        Check("a wall marked Missing takes the height and loses the mark", Now(missing, walls[0]).HeightStatus == HeightStatus.Missing && Now(Enter(missing, 9, null), walls[0]) is { Height: 9, HeightStatus: null });
        Check("a ceiling marked Missing takes the height and loses the mark", Ceiling(missing, "1 BED").HeightStatus == HeightStatus.Missing && Ceiling(Enter(missing, null, 9), "1 BED") is { CeilingLevel: 9, HeightStatus: null });
        Check("a height typed for one room in Heights stays without the tick and changes with it", Now(both, great).Height == 12 && Now(Enter(job, 9, null, replace: true), great).Height == 9);
        // Rooms at different heights: the app cannot tell which ones were typed in the scan review, so none changes by itself.
        var mixed = Mixed();
        Check("a height typed for one room in the scan review stays without the tick, and so do the rooms beside it", Plan(mixed, 9, null) is { Changed: 0 } kept && ReferenceEquals(kept.After, mixed) && Plan(Marked(mixed), 9, null).Changed == 0);
        Check("the tick changes them all", Enter(mixed, 9, null, replace: true).Traces.Where(t => t.Page == 1 && !t.Ceiling).All(t => t.Height == 9));
        Check("a page is not held up by the rooms of another page", Plan(mixed, 9, null, page: 2).Changed == 2);
        var most = BuildingTakeoff.Apply(Blank, [Pick(1, 0, "1 BED"), Pick(1, 1, "2 BATH", 10), Pick(1, 2, "3 HALL", 10), Pick(1, 3, "4 DEN", 10)]);
        Check("heights typed for most rooms in the scan review stay without the tick", Plan(most, 9, null).Changed == 0 && Plan(most, 9, null).Text(1) == "4 walls stay: the height may have been typed for that room in the scan (8 ft, 10 ft).");
        var last = Swap(mixed, new[] { "1 BED", "2 BATH", "4 HALL" }.Select(r => Wall(mixed, r)).Select(w => w with { Height = 9, HeightSource = FloorHeights.Source(1) }).ToArray());
        Check("the last room without a source stays when the others were entered here before", Wall(Enter(last, 10, null), "3 GREAT ROOM").Height == 12);
        var second = Enter(both, 10, null);
        Check("a height typed for one room stays when the page is entered a second time", Now(second, great).Height == 12);
        Check("a floor height entered earlier stays without the tick and changes with it", Now(second, walls[0]).Height == 9 && Now(Enter(both, 10, null, replace: true), walls[0]).Height == 10);
        var pair = BuildingTakeoff.Apply(Blank, [Pick(1, 0, "1 BED"), Pick(1, 1, "2 LIVING", 12)]);
        Check("two scanned rooms with different heights both stay: neither is known to be the scan's height", ReferenceEquals(Enter(pair, 9, null), pair));
        // Hand-drawn walls saved by an early version (no source) and walls typed later never decide what the scan's height was.
        Trace Drawn(double y, decimal height) => new(Guid.NewGuid(), 1, false, [new(0, y), new(100, y)], height, 1, []);
        var crowd = BuildingTakeoff.Apply(Blank, [Pick(1, 0, "1 BED"), Pick(1, 1, "2 BATH"), Pick(1, 2, "3 HALL"), Pick(1, 3, "4 DEN"), Pick(1, 4, "5 LOFT")]);
        crowd = Swap(crowd, new[] { "3 HALL", "4 DEN", "5 LOFT" }.Select(r => Wall(crowd, r) with { Height = 12, HeightSource = "Manual" }).ToArray());
        crowd = crowd with { Traces = [.. crowd.Traces, Drawn(300, 10), Drawn(320, 10), Drawn(340, 10)] };
        Check("the scan's height is found among many typed walls", Wall(Enter(crowd, 9, null), "1 BED").Height == 9 && Wall(Enter(crowd, 9, null), "2 BATH").Height == 9 && Plan(crowd, 9, null).Changed == 2);

        // Heights that were typed, read or checked before.
        var typed = Swap(job, walls[0] with { Height = 10, HeightSource = "Manual" });
        Check("a height typed for one wall stays without the tick and changes with it", Now(Enter(typed, 9, null), walls[0]).Height == 10 && Now(Enter(typed, 9, null), walls[1]).Height == 9 && Now(Enter(typed, 9, null, replace: true), walls[0]).Height == 9);
        Check("a height typed for one wall stays even when it equals the scan's", Now(Enter(Swap(job, walls[0] with { HeightSource = "Manual" }), 9, null), walls[0]).Height == 8);
        var stale = Swap(job, walls[0] with { HeightSource = "Manual", HeightStatus = HeightStatus.Missing });
        Check("a typed height with an old Missing mark stays without the tick", Now(Enter(stale, 9, null), walls[0]).Height == 8);
        var level = Swap(job, Ceiling(job, "1 BED") with { CeilingLevel = 10, HeightSource = "Manual" });
        Check("a ceiling height typed earlier stays without the tick and changes with it", Ceiling(Enter(level, null, 9), "1 BED").CeilingLevel == 10 && Ceiling(Enter(level, null, 9, replace: true), "1 BED").CeilingLevel == 9 && Plan(level, null, 9).Text(1).EndsWith("\n1 ceiling stays: entered earlier (10 ft)."));
        var readLevel = Swap(job, Ceiling(job, "1 BED") with { CeilingLevel = 10, HeightStatus = HeightStatus.High, HeightSource = "High confidence • Direct note • p2" });
        Check("a ceiling height read from the drawings stays without the tick and changes with it", Ceiling(Enter(readLevel, null, 9), "1 BED").CeilingLevel == 10 && Ceiling(Enter(readLevel, null, 9, replace: true), "1 BED").CeilingLevel == 9 && Plan(readLevel, null, 9).Text(1).EndsWith("\n1 ceiling stays: read from the drawings earlier (10 ft)."));
        foreach (var status in new[] { HeightStatus.High, HeightStatus.Medium, HeightStatus.Low })
        {
            var read = Swap(job, walls[0] with { HeightStatus = status, HeightSource = status + " • Direct note • p2" });
            Check($"a height read from the drawings ({status}) stays without the tick and changes with it",
                Now(Enter(read, 9, null), walls[0]) is { Height: 8, HeightStatus: not null } && Now(Enter(read, 9, null, replace: true), walls[0]) is { Height: 9, HeightStatus: null }
                && Plan(read, 9, null).Text(1).Contains("\n1 wall stays: read from the drawings earlier (8 ft).\n"));
        }
        var ticked = Swap(job, walls[0] with { Reviewed = true }, Ceiling(job, "1 BED") with { Reviewed = true });
        Check("a wall marked as checked stays without the tick", Now(Enter(ticked, 9, 9), walls[0]) is { Height: 8, Reviewed: true } && Plan(ticked, 9, 9).Text(1).Contains("\n1 wall stays: marked as checked (8 ft).\n"));
        Check("a checked ceiling with no height takes one and must be checked again", Ceiling(Enter(ticked, 9, 9), "1 BED") is { CeilingLevel: 9, Reviewed: false });
        // A real project saved by 0.2.0, which did not record that a height was typed in the wall form.
        string fixture = Path.Combine(folder, "floor-0.2.0.db");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Projects-0.2.0.db"), fixture, true);
        var opened = new Store(fixture);
        var old = opened.List().Select(x => opened.Load(x.Id)).Single(p => p.Traces.Count(t => !t.Ceiling) == 2);
        static decimal[] Heights(Project p) => p.Traces.Where(t => !t.Ceiling).Select(t => t.Height).ToArray();
        Check("walls typed in 0.2.0 (8 and 9 ft, no source saved) stay without the tick and change with it", Heights(old).SequenceEqual([8m, 9m]) && ReferenceEquals(Enter(old, 10, null), old) && Heights(Enter(old, 10, null, replace: true)).SequenceEqual([10m, 10m]));
        Check("walls typed in 0.2.0 are said to be entered earlier", Plan(old, 10, null).Text(1) == "2 walls stay: entered earlier (8 ft, 9 ft).");
        Check("a wall drawn by hand in an early version stays beside scanned walls of the same height", (job with { Traces = [.. job.Traces, Drawn(300, 8)] }) is var beside && Enter(beside, 9, null).Traces[^1].Height == 8 && Now(Enter(beside, 9, null), walls[0]).Height == 9);
        Check("walls typed in 0.2.0 stay without the tick after Auto heights marked them Missing", Marked(old).Traces.Count(t => !t.Ceiling && t.HeightStatus == HeightStatus.Missing) == 2 && Heights(Enter(Marked(old), 10, null)).SequenceEqual([8m, 9m]));

        // Never changed, with both ticks on. Page 3 holds one of each beside a wall and a ceiling that do change.
        Trace Run(double y, decimal height = 8) => new(Guid.NewGuid(), 3, false, [new(0, y), new(100, y)], height, 1, []);
        Trace Lid(double y) => new(Guid.NewGuid(), 3, true, Square(300, y), 0, 1, []);
        Trace plainWall = Run(0), plainLid = Lid(0);
        (string What, Trace Item, string Why)[] never =
        [
            ("a locked wall", Run(10) with { Locked = true, HeightStatus = HeightStatus.Confirmed, HeightSource = "Manual" }, FloorHeights.Locked),
            ("a locked ceiling", Lid(200) with { Locked = true, CeilingLevel = 8, HeightStatus = HeightStatus.Confirmed, HeightSource = "Manual" }, FloorHeights.Locked),
            ("a bulkhead side", CeilingTools.Drop(Lid(400), 0, 1.5m), FloorHeights.BulkheadSide),
            ("a wall the user calls a bulkhead side", Run(20, 2) with { HeightSource = "Manual", Surface = SurfaceKind.BulkheadSide }, FloorHeights.BulkheadSide),
            ("a profiled wall", Run(30, 12) with { Tops = [8, 12], HeightSource = "Manual" }, FloorHeights.Varies),
            ("a gable face", CeilingTools.Gables(Lid(600), Scale, 0, 5, 3, 8)[0], FloorHeights.Varies),
            ("a wall that starts above the floor", Run(40, 4) with { CeilingLevel = 8, HeightSource = "Manual" }, FloorHeights.Raised),
            ("a vault plane", CeilingTools.Vault(Lid(800), Scale, 0, 5, 3, 8)[0], FloorHeights.Vault),
            ("a sloped ceiling", Lid(1000) with { RisePer12 = 4 }, FloorHeights.Sloped),
            ("a sloped ceiling the user calls a specialty surface", Lid(1100) with { RisePer12 = 4, Surface = SurfaceKind.Specialty }, FloorHeights.Sloped),
            ("a ceiling the user calls vaulted", Lid(1200) with { Surface = SurfaceKind.Vaulted }, FloorHeights.Sloped),
            ("a ceiling the user calls cathedral", Lid(1300) with { Surface = SurfaceKind.Cathedral }, FloorHeights.Sloped),
            ("a ceiling the user calls sloped", Lid(1500) with { Surface = SurfaceKind.Sloped }, FloorHeights.Sloped),
            ("a soffit", Lid(1400) with { Surface = SurfaceKind.Soffit }, FloorHeights.Lowered),
            ("the underside of a bulkhead", Lid(1600) with { Surface = SurfaceKind.Bulkhead }, FloorHeights.Lowered)
        ];
        var special = Blank with { Traces = [plainWall, plainLid, .. never.Select(x => x.Item)] };
        var forced = Plan(special, 9, 9.5m, replace: true, locks: true, page: 3);
        foreach (var (what, item, why) in never)
            Check($"{what} never changes", Equal(Now(forced.After, item), item) && forced.Items.Single(i => i.Trace == item.Id).Why == why);
        Check("the wall and the ceiling beside them do change", Now(forced.After, plainWall).Height == 9 && Now(forced.After, plainLid).CeilingLevel == 9.5m && forced.Changed == 2);

        // Conflict and ambiguous rooms are settled one at a time in Heights, never by a floor height.
        HeightNote Note(string line, decimal feet) => new(1, "Ceiling", feet, line, "") { At = new Pt(50, 50) };
        var disputed = Ceiling(job, "1 BED") with { HeightStatus = HeightStatus.Conflict, ConflictEvidence = HeightResolver.Evidence("Practice.pdf", "Conflicting notes", HeightStatus.Conflict, [Note("CLG 9'-0\"", 9), Note("CLG 8'-0\"", 8)]) };
        var unclear = walls[1] with { HeightStatus = HeightStatus.Ambiguous };
        var unsettled = Swap(job, disputed, unclear);
        var settled = Plan(unsettled, 9, 9, replace: true, locks: true);
        Check("a conflict keeps its height, mark and evidence, with both ticks on", Equal(Now(settled.After, disputed), disputed));
        Check("a room with an ambiguous note keeps its height and mark, with both ticks on", Equal(Now(settled.After, unclear), unclear));
        Check("a conflict and an ambiguous note still block a customer estimate", Readiness.Open(settled.After).Select(i => i.Kind).Intersect([Readiness.HeightConflict, Readiness.Ambiguous]).Count() == 2);
        Check("the window says to settle them in Heights", settled.Text(1).Contains("1 wall stays: a height note fits more than one room. Settle this in Heights.") && settled.Text(1).Contains("1 ceiling stays: the drawings disagree. Settle this in Heights."));

        // The lock tick, and how the rest of the app sees a floor height.
        var locked = Enter(job, 9, 9, locks: true);
        Check("the lock tick locks and confirms what changed", walls.All(w => Now(locked, w) is { Locked: true, HeightStatus: HeightStatus.Confirmed }) && locked.Traces.Where(t => t.Page == 1 && t.Ceiling).All(t => t is { Locked: true, HeightStatus: HeightStatus.Confirmed }));
        Check("the lock tick leaves what stays unlocked", Equal(Now(locked, great), great) && locked.Traces.Where(t => t.Page == 2).All(t => !t.Locked));
        Check("without the lock tick nothing is locked or confirmed", both.Traces.All(t => !t.Locked && t.HeightStatus == null) && Now(both, walls[0]).Height == 9);
        var bed = Now(both, walls[0]);
        Check("the source says it was entered by hand for the floor, and the page", bed.HeightSource == "Manual • entered by hand for the whole floor • page 1" && Wall(Enter(job, 9, null, page: 2), "1 LOFT", 2).HeightSource == "Manual • entered by hand for the whole floor • page 2");
        Check("apart from the source it is the change Dashboard makes for one height", Equal(bed with { HeightSource = "Manual" }, ReviewBoard.WithHeight(walls[0], 9)) && Equal(Ceiling(both, "2 BATH") with { HeightSource = "Manual" }, ReviewBoard.WithHeight(Ceiling(job, "2 BATH"), 8.5m)));
        var entered = Enter(missing, 9, 9);
        Check("a floor height is no longer listed as missing, nor as unverified", Readiness.Issues(missing).Any(i => i.Trace == bed.Id && i.Kind == Readiness.MissingHeight) && !Readiness.Issues(entered).Any(i => i.Trace == bed.Id));
        // Auto heights starts a row unticked when the height has a source and no status (Desktop/AutoHeights.cs).
        Check("Auto heights sees it as entered by hand, also after a Missing mark", Now(entered, walls[0]) is { HeightSource: not null, HeightStatus: null } && Ceiling(entered, "1 BED") is { HeightSource: not null, HeightStatus: null });
        Check("Auto heights does not mark it Missing again", Now(Marked(entered), walls[0]).HeightStatus == null && Ceiling(Marked(Enter(missing, 9, null)), "1 BED").HeightStatus == HeightStatus.Missing);
        Check("the kind of surface does not change", both.Traces.All(t => SurfaceKind.Of(t) == SurfaceKind.Of(Now(job, t)) && HeightResolver.Protected(t) == null) && bed.HeightSource != null);
        Check("the same height typed again still records who gave it", Now(Enter(job, 8, null), walls[0]) is { Height: 8, HeightSource: not null });

        // A wall that cannot take the height stays and is named with the reason. The rest change.
        void Refuses(string what, decimal height, Opening[] openings, string reason)
        {
            var plan = Plan(BuildingTakeoff.Apply(Blank, [Pick(2, 0, "1 LOFT"), Pick(1, 0, "1 BED"), Pick(1, 1, "2 BATH", 8, openings), Pick(1, 2, "3 HALL")]), height, null);
            var bath = Wall(plan.Before, "2 BATH");
            Check($"{what}: that wall stays, is named with the reason, and the rest change", Equal(Now(plan.After, bath), bath) && Wall(plan.After, "1 BED").Height == height && Wall(plan.After, "3 HALL").Height == height
                && plan.Text(1) == $"2 walls will be {height} ft (now 8 ft).\nWall #3 (2 BATH) stays at 8 ft: {reason}, so it cannot be {height} ft. To change it, select the wall and press Edit."
                && plan.Done() == "Heights saved for 2 walls. Undo edit puts them all back. Not changed because of an opening: page 1 wall #3 (2 BATH).");
        }
        Refuses("an opening is taller", 7, [new(3, 7.5m, 1) { Segment = 0, Offset = 2 }], "it has an opening 7.5 ft tall");
        Refuses("an opening sits too high", 7, [new(3, 4, 1) { Segment = 0, Offset = 2, Sill = 3.5m }], "an opening in it reaches 7.5 ft above the floor");
        Refuses("a full-height opening no longer reaches the top", 9, [new(3, 8, 1) { Shape = OpeningShape.FullHeight }], "its full-height opening is 8 ft tall");
        Refuses("the openings are larger than the wall", 7, [new(20, 7, 2), new(10, 2, 1)], "its openings are larger than the wall would be");

        Opening Tall() => new(3, 7.5m, 1) { Segment = 0, Offset = 2 };
        string Doors(int walls) => Plan(BuildingTakeoff.Apply(Blank, [Pick(1, 0, "HALL"), .. Enumerable.Range(1, walls).Select(i => new RoomSelection(1, $"R{i}", new Space(Square(150 * (i % 6), 150 * (i / 6)), 100, []), 8, 0, 0, [Tall()]))]), 7, null).Done();
        Check("the message after saving names at most five walls that stay and counts the others", Doors(5).EndsWith("page 1 wall #9 (R4), page 1 wall #11 (R5).") && Doors(7).EndsWith("page 1 wall #9 (R4), page 1 wall #11 (R5) and 2 more."));

        // Saved, loaded, undone, and compared with typing each height by hand.
        string path = Path.Combine(folder, $"floors-{Guid.NewGuid()}.db"), pdf = Path.Combine(folder, "floors.pdf");
        Documents.WriteSample(pdf);
        var store = new Store(path);
        using (var stream = File.OpenRead(pdf)) store.Save(missing, stream);
        string untouched = Json(missing);
        var history = new History();
        var metric = FloorHeights.Plan(missing, [FloorHeights.Read(1, "2700 mm", "2743 mm"), FloorHeights.Read(2, "9' 6\"", "")], false, true).Save();
        history.Save(missing, metric, x => store.Save(x));
        Check("the changed project saves and loads equal, to the last digit", Equal(store.Load(job.Id), metric) && store.Load(job.Id).Calculate() == metric.Calculate() && Wall(store.Load(job.Id), "1 BED").Height == 2700 / 304.8m);
        var undone = history.Move(metric, false, x => store.Save(x));
        Check("one undo restores the exact project on both pages", Json(undone) == untouched && Json(store.Load(job.Id)) == untouched);
        static string Fields(Trace t) => string.Join(",", JsonDocument.Parse(Json(t)).RootElement.EnumerateObject().Select(p => p.Name));
        Check("the saved record has no new field", Fields(Now(metric, walls[0])) == Fields(walls[0]));
        // Priced with added costs above 8.75 ft, so walls and ceiling levels both count.
        var priced = Swap(job, walls[1] with { Sides = 2, Openings = [new(3, 7, 1)], FaceB = [0] }) with { Extras = new JobCosts { HighAbove = 8.75m, HighRate = .5m }, Terms = new(Method: Pricing.Markup, LabourCost: 1, Tax: 5) };
        var single = priced;
        foreach (var t in priced.Traces.Where(t => t.Page == 1 && t.Id != great.Id))
            single = Swap(single, t.Ceiling ? t with { CeilingLevel = 9.25m, HeightSource = "Manual" } : t with { Height = 9, HeightSource = "Manual" });
        Check("the estimate equals typing the same heights by hand one at a time", Enter(priced, 9, 9.25m).Calculate() == single.Calculate() && single.Calculate() != priced.Calculate());

        // What the boxes accept.
        string[] forms = ["9", "9.5", "9' 6\"", "9'-6 1/2\"", "9'", "114\"", "2700 mm", "2.7 m", "9 ft", " 9 "];
        Check("a height is written the same ways as in Heights", forms.All(f => FloorHeights.Read(1, f, f) == new FloorEntry(1, Vertical.Dimension(f), Vertical.Dimension(f))) && FloorHeights.Read(1, "9' 6\"", "114\"") == new FloorEntry(1, 9.5m, 9.5m));
        Check("an empty box is blank, not zero", FloorHeights.Read(1, "", "   ") == new FloorEntry(1, null, null));
        foreach (var bad in new[] { "nine", "9,5", "8, 11, 8", "-9", "9' 14\"", "9 6", "'", new string('9', 40) + "'" })
            Check($"\"{(bad.Length > 12 ? "a 40-digit number" : bad)}\" is refused with the page, the box and the ways to write a height",
                Message(() => FloorHeights.Read(3, "9", bad)) == $"Page 3, ceiling height: \"{bad}\" is not a height. Type it like 9, 9' 6\", 114\" or 2700 mm.");
        Check("0 is refused", Message(() => FloorHeights.Read(2, "0", "9")) == "Page 2, wall height: a height must be more than 0. Clear the box to change nothing.");
        Check("2700 without a unit is refused as 2700 ft", Message(() => FloorHeights.Read(2, "2700", "")) == "Page 2, wall height: 2700 ft is too high. Add \" for inches or mm for millimetres.");
        reject("Floor heights: one bad box out of four saves nothing", () => FloorHeights.Plan(job, [FloorHeights.Read(1, "9", "9"), FloorHeights.Read(2, "9", "nine")], true, true).Save());
        Check("Apply with every box blank asks for a height", Message(() => idle.Save()) == "Type a height for at least one page first.");
        Check("Apply refuses an entry that changes nothing", Message(() => Plan(sample, 9, null).Save()) == "Nothing would change. The lines under each page say why.");

        // What the window shows.
        string Counts(Project p, int page) => FloorHeights.Rows(p, _ => null).Single(r => r.Page == page).Counts;
        Check("one row for each page with measurements, in page order, with the storey when it is known", FloorHeights.Rows(job with { Traces = job.Traces.Reverse().ToArray() }, p => p == 2 ? "LEVEL 2" : null).Select(r => r.Title).SequenceEqual(["Page 1", "Page 2 • LEVEL 2"]));
        Check("a row counts what still needs a height", Counts(job, 1) == "4 walls: 3 still need a height (8 ft from the scan now)   •   4 ceilings: 4 still need a height"
            && Counts(job, 2) == "2 walls: 2 still need a height (8 ft from the scan now)   •   2 ceilings: 2 still need a height");
        Check("a row counts one of each in the singular", Counts(BuildingTakeoff.Apply(Blank, [Pick(1, 0, "1 BED")]), 1) == "1 wall: 1 still needs a height (8 ft from the scan now)   •   1 ceiling: 1 still needs a height");
        Check("a row counts walls that cannot be told apart", Counts(pair, 1) == "2 walls: 2 may already have their own height   •   2 ceilings: 2 still need a height");
        Check("a row counts one wall that may have its own height", Counts(last, 1).StartsWith("4 walls: 1 may already have its own height   •"));
        Check("a row counts what is left after an entry", Counts(both, 1) == "4 walls: all have a height   •   4 ceilings: all have a height");
        Check("a row counts what must be settled in Heights", Counts(unsettled, 1) == "4 walls: 2 still need a height (8 ft from the scan now), 1 to settle in Heights   •   4 ceilings: 3 still need a height, 1 to settle in Heights");
        Check("a sloped ceiling or a soffit without a level is counted as needing one", Counts(special, 3) == "7 walls: all have a height   •   10 ceilings: 8 still need a height");
        Check("a locked ceiling without a level is not said to have a height", Counts(Swap(job, Ceiling(job, "1 LOFT", 2) with { Locked = true }), 2).EndsWith("2 ceilings: 2 still need a height"));
        Check("a page without ceilings says so", FloorHeights.Rows(sample, _ => null)[0].Counts == "1 wall: it has a height   •   no ceilings");
        Check("the lines under a row say what changes, what stays and why", Plan(typed, 9, 9).Text(1) == "2 walls will be 9 ft (now 8 ft).\n2 walls stay: entered earlier (10 ft, 12 ft).\n4 ceilings will be 9 ft (now blank).");
        Check("a metric height is shown in feet to a thousandth", Plan(job, FloorHeights.Read(1, "2700 mm", "").Wall, null).Text(1).StartsWith("3 walls will be 8.858 ft (now 8 ft).\n"));
        Check("the lines show what both ticks do", Plan(typed, 9, null, replace: true, locks: true).Text(1) == "4 walls will be 9 ft and locked (now 8 ft, 10 ft, 12 ft).");
        var many = BuildingTakeoff.Apply(Blank, Enumerable.Range(0, 5).Select(i => Pick(1, i, $"{i + 1} ROOM", 8 + i)).ToArray());
        Check("more than four different heights are shown as a range", Plan(many, 9, null, replace: true).Text(1) == "5 walls will be 9 ft (now 8 ft to 12 ft).");
        Check("the lines say when the height is the one already there", Plan(job, 8, null).Text(1).StartsWith("3 walls will be 8 ft (same as now).\n"));
        Check("the lines group what never changes by reason", forced.Text(3) == "1 wall will be 9 ft and locked (now 8 ft).\n1 wall stays: locked.\n2 walls stay: part of a bulkhead.\n2 walls stay: the height varies along the wall.\n1 wall stays: raised above the floor.\n" +
            "1 ceiling will be 9.5 ft and locked (now blank).\n1 ceiling stays: locked.\n1 ceiling stays: part of a vault.\n5 ceilings stay: sloped.\n2 ceilings stay: a bulkhead or soffit.");
        Check("a height outside 3 to 60 ft is questioned but not refused", Plan(job, 96, null).Text(1).EndsWith("\n96 ft is an unusual wall height. Add \" for inches or mm for millimetres.") && !Plan(job, 60, null).Text(1).Contains("unusual") && Now(Enter(job, 96, null), walls[0]).Height == 96);
        Check("the worked example to 9 ft shows 451 to 495 sq ft, 16 to 18 sheets and $383.35 to $420.75", Plan(sample, 9, null, replace: true).Totals() ==
            "Whole job now: 451.0 sq ft installed, 16 sheets, $383.35 before tax.\nWith these heights: 495.0 sq ft installed, 18 sheets, $420.75 before tax.");
        Check("the worked example keeps its 8 ft without the tick", ReferenceEquals(Enter(sample, 9, null), sample) && Plan(sample, 9, null).Totals() == "Whole job now: 451.0 sq ft installed, 16 sheets, $383.35 before tax.");
        Check("the totals say when there is no price yet", Plan(sample with { Terms = new(Method: Pricing.Markup) }, null, null).Totals() == "Whole job now: 451.0 sq ft installed, 16 sheets, no price yet.");
        Check("the message after saving counts walls and ceilings", Plan(job, 9, 9).Done() == "Heights saved for 3 walls and 4 ceilings. Undo edit puts them all back." && Plan(job, null, 9).Done() == "Heights saved for 4 ceilings. Undo edit puts them all back.");
        Check("working out what would happen never changes the open project", Json(job) == start);

        // Heights Auto heights found, for reference only.
        HeightNote Read(int page, string surface, decimal feet, string line) => new(page, surface, feet, line, "");
        string[] Found(params HeightNote[] notes) => FloorHeights.Found(notes);
        Check("the reference list gives each height once a page, walls first, with its page and its shortest text", Found(Read(4, "Ceiling", 9, "BEDROOM 9'-0\" CLG"), Read(4, "Ceiling", 9, "CLG 9'-0\""), Read(4, "Wall", 10, "WALL HT 10'-0\""), Read(2, "Ceiling", 9, "CLG 9'-0\""))
            .SequenceEqual(["Page 2 • ceiling 9 ft • \"CLG 9'-0\"\"", "Page 4 • wall 10 ft • \"WALL HT 10'-0\"\"", "Page 4 • ceiling 9 ft • \"CLG 9'-0\"\" • 2 times"]));
        string[] kinds = ["Wall", "Top AFF", "Top", "Plate", "Ceiling", "Ceiling datum", "Acoustic", "Bulkhead", "Pony wall", "Structure", "Structure AFF"];
        Check("it names every kind of height in words", Found(kinds.Select((k, i) => Read(1, k, 3 + i, "X")).ToArray()).Select(x => x[9..x.IndexOf(" ft")])
            .SequenceEqual(["wall 3", "top of wall 4", "top of wall 5", "top of plate 6", "ceiling 7", "ceiling 8", "acoustic ceiling 9", "bulkhead 10", "pony wall 11", "underside of structure 12", "underside of structure 13"]));
        Check("it says when the unit was not printed, when it was read from a scan and when it was corrected", Found(Read(1, "Ceiling", 2743.2m / 304.8m, "GWB 2743") with { Unit = Vertical.MillimetresInferred },
            Read(2, "Acoustic", 8, "ACT 8'-0\"") with { Method = OcrText.Method }, Read(3, "Wall", 9, "WALL HT 9") with { Unit = Vertical.MetresOrFeet, Corrected = "corrected by contractor" }, Read(4, "Wall", 9, "WALL HT 2743") with { Unit = Vertical.MetricDrawing })
            .SequenceEqual(["Page 1 • ceiling 9 ft • \"GWB 2743\" • no unit printed, check it", "Page 2 • acoustic ceiling 8 ft • \"ACT 8'-0\"\" • read from a scan, check the digits", "Page 3 • wall 9 ft • \"WALL HT 9\" • corrected by you", "Page 4 • wall 9 ft • \"WALL HT 2743\""]));
        foreach (var (what, note) in new[] { ("a floor level", Read(1, "Level", 10, "LEVEL 2 10'-0\"")), ("a level marker", Read(1, "Ceiling datum", 9, "U/S CLG 9'-0\"") with { Datum = true }), ("an elevation", Read(1, "Top", 12, "T.O. WALL EL. 12'-0\"") with { Unit = Vertical.Elevation }),
            ("a value over 60 ft", Read(1, "Ceiling datum", 109, "MAIN FLOOR CEILING 109'-0\"")), ("a value under 3 ft", Read(1, "Bulkhead", 2, "BULKHEAD 2'-0\"")), ("a slope", Read(1, "Ceiling", 9, "6:12 CLG") with { Rise = 6 }), ("an unconfirmed OCR correction", Read(1, "Ceiling", 9, "CLG 9'-O\"") with { Method = OcrText.Suggested }) })
            Check($"it leaves out {what}", Found(note, Read(1, "Wall", 8, "WALL HT 8'-0\"")).Length == 1);
        HeightNote Level(int page, string name, decimal feet) => Read(page, "Level", feet, $"{name} {feet}'-0\"") with { Level = name };
        Check("floor to floor heights come last, once each with all their pages, and are said not to be wall heights", Found(Level(2, "LEVEL 1", 100), Level(2, "LEVEL 2", 110), Level(2, "LANDING", 112), Level(2, "ROOF", 180),
            Level(5, "LEVEL 1", 100), Level(5, "LEVEL 2", 110), Level(5, "LEVEL 3", 119), Level(5, "LEVEL 4", 128) with { Method = OcrText.Suggested }, Read(6, "Wall", 9, "WALL HT 9'-0\""))
            .SequenceEqual(["Page 6 • wall 9 ft • \"WALL HT 9'-0\"\"", "Pages 2, 5 • LEVEL 1 to LEVEL 2 10 ft • floor to floor, not a wall or ceiling height", "Page 5 • LEVEL 2 to LEVEL 3 9 ft • floor to floor, not a wall or ceiling height"]));
        Check("it cuts a long text", Found(Read(1, "Wall", 8, new string('A', 61)))[0] == $"Page 1 • wall 8 ft • \"{new string('A', 60)}…\"");
    }
}
