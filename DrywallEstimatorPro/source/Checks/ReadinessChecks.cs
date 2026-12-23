using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Drywall;

// 0.2.3.7: what the app says before and on a customer estimate matches what is measured and priced.
public static class ReadinessChecks
{
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10); // 0.1 ft per page unit
    static readonly DateTimeOffset Day = DateTimeOffset.UnixEpoch;
    static Project Job(params Trace[] traces) => new()
    {
        Name = "Ready", Company = "Example Drywall", Customer = "Sample customer", Drawing = "job.pdf", Pages = 1,
        Scales = new() { [1] = Scale }, Terms = new(Tax: 0), Traces = traces
    };
    static Trace Wall(decimal height, params Pt[] p) => new(Guid.NewGuid(), 1, false, p, height, 1, []) { HeightSource = "Manual" };
    static Pt[] Box(double x, double y, double w, double h) => [new(x, y), new(x + w, y), new(x + w, y + h), new(x, y + h), new(x, y)];
    static Trace Lid(double x, double y, double w, double h) => new(Guid.NewGuid(), 1, true, Box(x, y, w, h)[..4], 0, 1, []);
    static ReadinessIssue[] Of(Project p, string kind) => Readiness.Open(p).Where(i => i.Kind == kind).ToArray();
    static Project Tick(Project p, Func<Trace, bool> which) => p with { Traces = p.Traces.Select(t => which(t) ? t with { Reviewed = true } : t).ToArray() };
    static async Task<(int Pages, Func<string, int> Hits)> Read(string pdf)
    {
        using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(pdf); f.CopyTo(s); });
        var text = new List<string>();
        for (int i = 1; i <= doc.Count; i++) text.Add(doc.Pieces(i).Text);
        string all = System.Text.RegularExpressions.Regex.Replace(string.Join("\n", text), @"\s+", " ");
        return (doc.Count, s => all.Split(s).Length - 1);
    }

    public static async Task Run(Action<string, bool> test, Action<string, Action> reject, string folder)
    {
        string Pdf() => Path.Combine(folder, "ready-" + Guid.NewGuid().ToString("N")[..8] + ".pdf");
        Heights(test, reject);
        await ScopeLine(test, Pdf);
        HighSides(test);
        Repeats(test);
        Openings(test);
        await InternalList(test, Pdf);
        Prices(test);
        View(test);
        await Dots(test, Pdf);
    }

    // Wall heights typed for a whole scan are listed until somebody confirms them.
    static void Heights(Action<string, bool> test, Action<string, Action> reject)
    {
        RoomSelection Room(int page, string name, double x, decimal height = 8) => new(page, name, new Space(Box(x, 0, 120, 100)[..4], 120, []), height, 0, 0, []);
        var start = new Project { Name = "Scan", Company = "A", Customer = "B", Drawing = "scan.pdf", Pages = 1, Terms = new(Tax: 5) }.Calibrate(1, Scale);
        var scan = BuildingTakeoff.Apply(start, [Room(1, "1 BED", 0), Room(1, "2 DEN", 200), Room(1, "3 BATH", 400, 9)]);
        var item = Of(scan, Readiness.Unconfirmed);
        test("a2 scanned wall heights nobody confirmed: one item for the page", item.Length == 1 && item[0].Page == 1 && item[0].CanAccept);
        test("a2 the item gives the number of rooms and the heights", item.Single().Message.StartsWith("3 rooms from Scan building still use the wall height typed for the scan (8 ft, 9 ft)."));
        reject("a2 customer estimate refused while scanned heights are not confirmed", () => Readiness.RequireCustomerReady(scan));
        var walls = scan.Traces.Where(t => !t.Ceiling).Select(t => t.Id).ToArray();
        test("a2 ticking one wall as checked leaves two", Of(Tick(scan, t => t.Id == walls[2]), Readiness.Unconfirmed).Single().Message.StartsWith("2 rooms from Scan building still use the wall height typed for the scan (8 ft)."));
        test("a2 ticking, locking or changing every wall clears it", Readiness.Open(Tick(scan, t => !t.Ceiling)).Length == 0
            && Readiness.Open(scan with { Traces = scan.Traces.Select(t => t with { Locked = true }).ToArray() }).Length == 0
            && Readiness.Open(scan with { Traces = scan.Traces.Select(t => t with { HeightSource = "Manual" }).ToArray() }).Length == 0);
        var accepted = Readiness.Accept(scan, item[0], "Measured on site", Day);
        test("a2 it can be accepted, and ticking a wall afterwards keeps the note", Readiness.Open(accepted).Length == 0 && Readiness.Open(Tick(accepted, t => t.Id == walls[0])).Length == 0 && Readiness.Lapsed(Tick(accepted, t => t.Id == walls[0])).Length == 0);
        test("a2 the note lapses when a height is changed on that page", Of(accepted with { Traces = accepted.Traces.Select(t => t.Id == walls[0] ? t with { Height = 10 } : t).ToArray() }, Readiness.Unconfirmed).Length == 1);
        var two = BuildingTakeoff.Apply((scan with { Pages = 2 }).Calibrate(2, Scale), [Room(2, "4 BED", 0)]);
        test("a2 two scanned pages give one item each", Of(two, Readiness.Unconfirmed).Select(i => i.Page).SequenceEqual([1, 2]));
        var missing = scan with { Traces = scan.Traces.Select(t => t.Ceiling ? t : t with { HeightStatus = HeightStatus.Missing }).ToArray() };
        test("a2 a wall already listed as Missing height is not listed twice", Of(missing, Readiness.Unconfirmed).Length == 0 && Of(missing, Readiness.MissingHeight).Length == 3);
        test("a2 a height typed for one wall by hand is not listed", Of(Job(Wall(8, new(0, 0), new(100, 0))), Readiness.Unconfirmed).Length == 0);
        var before = scan.Calculate();
        test("a2 the item changes no area, sheets or price", Tick(scan, _ => true).Calculate() == before && before.Total != null);
    }

    // The customer's scope line follows what is in the price.
    static async Task ScopeLine(Action<string, bool> test, Func<string> pdf)
    {
        var plain = Job(Wall(8, new(0, 0), new(100, 0)));
        test("a3 nothing else priced: other materials excluded", Documents.Scope(plain, plain.Calculate()) == "Board excluded • Hanging excluded • Other materials excluded");
        test("a3 a hanging rate is said to be included", Documents.Scope(plain with { Extras = new JobCosts(.5m) }, plain.Calculate()) == "Board excluded • Hanging included • Other materials excluded");
        var priced = plain with
        {
            Terms = new(Tax: 5, LabourCost: .5m, Profit: 20, Method: Pricing.Markup),
            Extras = new JobCosts { Expenses = [new("Insulation", 5000), new("Steel framing", 8000), new("Material delivery", 400), new("Waste removal", 0)] }
        };
        string line = Documents.Scope(priced, priced.Calculate());
        test("a3 priced insulation, framing and delivery are named as included", line == "Board excluded • Hanging excluded • Also included: Insulation, Steel framing, Material delivery");
        var file = pdf(); Documents.Export(priced, file);
        var (pages, hits) = await Read(file);
        test("a3 the customer PDF no longer excludes what it charges for", pages == 1 && hits("Other materials excluded") == 0 && hits("Insulation") == 1);
        test("a3 the customer PDF does not show the contractor's costs", hits("5,000") + hits("8,000") + hits("400.00") == 0);
        var other = priced with { Extras = new JobCosts(Other: 250) };
        test("a3 other direct costs are said to be included, without the amount", Documents.Scope(other, other.Calculate()) == "Board excluded • Hanging excluded • Also included: Other job items");
        var supplied = priced with { Extras = new JobCosts { Supplies = [new("Compound", 200, 20)], Expenses = [new("Insulation", 10)] } };
        test("a3 supplies and expenses are listed together", Documents.Scope(supplied, supplied.Calculate()).EndsWith("Also included: Compound, Insulation"));
        // More names than fit under the scope line: they go to a second page and the export still works.
        var names = new[] { "Compound", "Tape", "Primer", "Fasteners", "Drywall screws", "Drywall adhesive", "Paper tape", "Fibreglass mesh tape", "All-purpose compound", "Taping compound",
            "Finishing compound", "Setting compound", "Corner bead", "Bullnose bead", "L-bead", "J-bead", "Tear-away bead", "Control joints", "Acoustic sealant", "Fire-rated sealant", "Backing", "Resilient channel", "Drywall suspension" };
        var many = priced with { Extras = priced.Extras with { Supplies = names.Select(n => new Supply(n, 200, 5)).ToArray() } };
        file = pdf(); Documents.Export(many, file); (pages, hits) = await Read(file);
        test("a3 a long list goes on page 2 with every name", pages == 2 && hits("Also included: see page 2") == 1 && names.Append("Steel framing").All(n => hits(n) >= 1) && hits("Waste removal") == 0);
    }

    // Bulkhead sides carry their drop, not their level: reported, never charged differently.
    static void HighSides(Action<string, bool> test)
    {
        var lid = Lid(0, 0, 200, 20) with { CeilingLevel = 12, HeightSource = "Manual" };
        var sides = Enumerable.Range(0, 4).Select(i => CeilingTools.Drop(lid, i, 2)).ToArray();
        var job = Job([lid, .. sides]) with { Terms = new(Tax: 0, LabourCost: 1, Method: Pricing.Markup), Extras = new JobCosts { HighRate = 1, HighAbove = 10 } };
        var e = job.Calculate();
        test("a4 bulkhead at 12 ft: the charge stays on the 40 sq ft underside", e.HighArea == 40 && e.HighUnchecked == 0 && e.Total == 128 + 40);
        test("a4 its four sides are counted as not in the allowance", e.HighSides == 4);
        test("a4 and listed before a customer estimate", Of(job, Readiness.HighWork).Single().Message == "4 bulkhead or soffit sides are not in the high work allowance: the app does not know how high they hang. Above 10 ft, add the cost yourself, then accept.");
        test("a4 nothing is listed when no high work height is entered", Of(job with { Extras = new JobCosts() }, Readiness.HighWork).Length == 0);
        test("a4 a side with a recorded level, and an ordinary wall, are judged and not listed",
            (job with { Traces = [lid, sides[0] with { CeilingLevel = 12 }, Wall(8, new(0, 300), new(100, 300))] }).Calculate() is { HighSides: 0, HighArea: 80 });
        test("a4 a side with a drop over the height is in the charge, so it is not counted as left out",
            (job with { Traces = [lid, sides[0] with { Height = 11 }] }).Calculate() is { HighSides: 0, HighArea: > 40 });
    }

    // Walls traced twice, and the two other geometry warnings under their own names.
    static void Repeats(Action<string, bool> test)
    {
        double In(double inches) => inches / 12 / .1; // inches in page units
        var room = Wall(8, Box(100, 100, 120, 100));
        Trace Again(double inches) => Wall(8, Box(100 + In(inches), 100 + In(inches), 120, 100));
        int Flagged(params Trace[] t) => Of(Job(t), Readiness.Duplicate).Length;
        foreach (var gap in new[] { .012, .25, 1.2, 3.5 }) test($"a6 a room traced twice {gap} in apart is listed", Flagged(room, Again(gap)) == 2);
        test("a6 the message says how close, and which wall", Of(Job(room, Again(.25)), Readiness.Duplicate)[0].Message.Contains("S1 is 0.25 in beside #2 S1 for 11.98 ft"));
        test("a6 a short wall at 8 degrees beside another is not a repeat", Flagged(Wall(8, new(100, 100), new(200, 100)), Wall(8, new(100, 100.05), new(110.5, 101.5))) == 0);
        test("a6 a room traced 6 in inside another is not listed", Flagged(room, Again(6)) == 0);
        foreach (var gap in new[] { .5, 2.6, 4.5 }) test($"a6 the two faces of one {gap} in partition are not a repeat", Flagged(room, Wall(8, Box(220 + In(gap), 100, 120, 100))) == 0);
        var face = Wall(8, new(0, 0), new(100, 0));
        Trace Open(double inches, double from = 0) => Wall(8, new(from, In(inches)), new(from + 100, In(inches)));
        test("a6 single walls: 1.5 in apart is a repeat, 2.6 in is a thin partition", Flagged(face, Open(1.5)) == 2 && Flagged(face, Open(2.6)) == 0);
        test("a6 walls that only meet end to end are not a repeat", Flagged(face, Open(1, 95)) == 0);
        test("a6 a crossing wall is not a repeat", Flagged(face, Wall(8, new(50, 0), new(50, 50))) == 0);
        test("a6 a gable face over the wall is not a repeat of it", Flagged(face, Open(1) with { CeilingLevel = 8, Height = 3 }) == 0);

        var open = Wall(8, [.. Box(100, 100, 120, 100)[..4], new(100, 105)]);
        test("a6 a nearly closed run has its own name", Of(Job(open), Readiness.Unclosed).Length == 1 && Of(Job(open), Readiness.Duplicate).Length == 0);
        var lid = Lid(100, 100, 120, 101) with { ScannedRoom = "1" };
        var moved = Job(room with { ScannedRoom = "1" }, lid);
        test("a6 scan corners that differ have their own name, and nothing says remove one", Of(moved, Readiness.Moved).Length == 2 && Of(moved, Readiness.Duplicate).Length == 0 && Of(moved, Readiness.Moved).All(i => !i.Message.Contains("Remove one")));
        // Notes accepted in 0.2.3.6 were stored under the shared name.
        test("a6 the only warning on a measurement keeps the key it had", Of(Job(open), Readiness.Unclosed).Single().Key == $"duplicate:{open.Id}" && Of(moved, Readiness.Moved).All(i => i.Key.StartsWith("duplicate:")));
        var both = Job(open, Wall(8, Box(100, 100, 120, 100)));
        test("a6 a repeat that is also nearly closed gives two items with different keys", Readiness.Open(both).Where(i => i.Trace == open.Id).Select(i => (i.Kind, i.Key)).SequenceEqual([(Readiness.Duplicate, $"duplicate:{open.Id}"), (Readiness.Unclosed, $"unclosed:{open.Id}")]));
        // An old note on a nearly closed run must not silently cover the repeat now found beside it.
        var beside = open with { Id = Guid.NewGuid(), Points = open.Points.Select(p => new Pt(p.X + 1, p.Y + 1)).ToArray() };
        var pair = Job(open, beside);
        var fresh = Readiness.Issues(pair);
        var old = pair with { Accepted = fresh.Where(i => i.Kind == Readiness.Unclosed).Select(i => new Acceptance("duplicate:" + i.Trace, i.Fingerprint, "Open closet", Day)).ToArray() };
        test("a6 a note accepted before walls a little apart were found does not cover them", old.Accepted.Length == 2 && Of(old, Readiness.Duplicate).Length == 2);
        test("a6 warnings change no area, sheets or price", both.Calculate().Area.Net == open.Quantify(Scale).Net + 352);
    }

    // A deduction on either face of a partition, or typed by hand at the opening, places it.
    static void Openings(Action<string, bool> test)
    {
        // A door in a 4 1/2 in partition, marked in the middle of it. 1/4 in = 1 ft on a 17 in wide sheet: 14.7 units per ft.
        var fine = new Calibration(new(0, 0), new(147, 0), 10);
        double half = 2.25 / 12 * 14.7;
        var door = new OpeningFinding(1, new(100, 200), new(100, 200), 1, "Door", "D1", null, 3, 7, null, true, false, "D1");
        OpeningSource From(double x) => new(1, new(x, 200), "Strong", "D1", 3, null);
        Opening At(decimal offset, OpeningSource? s = null) => new(3, 7, 1) { Segment = 0, Offset = offset, Source = s };
        // The wall starts at y 100, 6.8 ft above the door's middle.
        Trace Face(double x, params Opening[] o) => Wall(8, new(x, 100), new(x, 300)) with { Openings = o };
        decimal middle = decimal.Round((decimal)(100 / 14.7), 3) - 1.5m;
        int Loose(params Trace[] t) => Of(Job(t) with { Scales = new() { [1] = fine }, Findings = [door] }, Readiness.Openings).Length;
        test("a7 a door deducted on both faces of a partition is placed", Loose(Face(100 - half, At(middle, From(100 - half))), Face(100 + half, At(middle, From(100 + half)))) == 0);
        test("a7 a deduction made from the door counts even if its offset was edited later", Loose(Face(100 - half, At(middle + 4, From(100 - half)))) == 0);
        test("a7 a door with no deduction is still listed", Loose(Face(100 - half)) == 1);
        test("a7 a deduction typed by hand at the door places it", Loose(Face(100 - half, At(middle))) == 0);
        test("a7 nor one on a curved wall, whose openings are measured along the curve", Loose(Face(100 - half, At(middle)) with { ArcThrough = new(50, 200) }) == 1);
        test("a7 a deduction elsewhere on that wall does not", Loose(Face(100 - half, At(middle + 4))) == 1);
        test("a7 nor one on a wall 1 ft away", Loose(Face(100 - 14.7, At(middle))) == 1);
        test("a7 nor an unplaced deduction", Loose(Face(100 - half, new Opening(3, 7, 1))) == 1);
        test("a7 nor a small opening where a wide one was found", Loose(Face(100 - half, At(middle + 1) with { Width = 1 })) == 1);
        test("a7 nor a door under a window found above it", Of(Job(Face(100 - half, At(middle))) with { Scales = new() { [1] = fine }, Findings = [door with { Sill = 7.2m, Height = .5m }] }, Readiness.Openings).Length == 1);
    }

    // The internal copy lists every item, however many pages that takes.
    static async Task InternalList(Action<string, bool> test, Func<string> pdf)
    {
        var walls = Enumerable.Range(0, 120).Select(i => Wall(8, new(0, 5 * i), new(100, 5 * i)) with { HeightStatus = HeightStatus.Missing }).ToArray();
        var job = Job(walls);
        foreach (var i in Readiness.Issues(job).Take(5)) job = Readiness.Accept(job, i, "Seen on site", Day);
        var file = pdf(); Documents.Export(job, file, ExportPurpose.Internal);
        var (pages, hits) = await Read(file);
        string said = Readiness.Issues(job)[0].Message.Split(": ", 2)[1]; // the sentence itself, whatever its wording
        test("a8 the internal copy lists all 115 open and 5 accepted items", Readiness.Open(job).Length == 115 && hits(said) == 120 && hits("Accepted by the contractor") == 1 && hits("Seen on site") == 5);
        test("a8 every page carries the red band", pages > 2 && hits("NOT FOR CUSTOMER") == pages);
    }

    // The message names what is missing and the button it is entered under.
    static void Prices(Action<string, bool> test)
    {
        var job = Job(Wall(8, new(0, 0), new(100, 0))) with { Terms = new(SheetCost: 15, LabourCost: .5m, Tax: 5, Profit: 20, Method: Pricing.Markup, Supply: true) };
        string Said(Project p) => Readiness.Open(p).Single(i => i.Kind == Readiness.Pricing).Message;
        test("a11 no tax rate", Said(job with { Terms = job.Terms with { Tax = null } }) == "Enter the tax rate (0 if none applies) under Board & pricing.");
        test("a11 no labour or board cost", Said(job with { Terms = job.Terms with { LabourCost = null, SheetCost = null } }) == "Enter the finishing labour cost and the board cost under Board & pricing.");
        test("a11 a supply without a price", Said(job with { Extras = new JobCosts { Supplies = [new("Tape", 200, null), new("Primer", 200, 4)] } }) == "Enter the package price of Tape under Labour, supplies & schedule.");
        test("a11 a catalogue board without a price", Said(job with { Catalogue = [new("Type X", 4, 8, null)], Traces = [job.Traces[0] with { FaceA = [1] }] }) == "Enter the price of Type X under Catalogue.");
        test("a11 nothing missing, nothing said", Readiness.Open(job).Length == 0);
    }

    // The 3D window shows the building the right way round, and bold marks tall tops.
    static void View(Action<string, bool> test)
    {
        // Turning direction of an L on the sheet (y down), and of the same L as the camera sees it (y down).
        Pt[] plan = [new(0, 0), new(100, 0), new(100, 40), new(40, 40), new(40, 100), new(0, 100)];
        static double Turn(IReadOnlyList<Pt> p) => Enumerable.Range(0, p.Count).Sum(i => p[i].X * p[(i + 1) % p.Count].Y - p[(i + 1) % p.Count].X * p[i].Y);
        static P3 Cross(P3 a, P3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        static double Dot(P3 a, P3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        Pt[] Seen(double yaw, double pitch)
        {
            var toward = SceneView.Toward(yaw, pitch); var look = new P3(-toward.X, -toward.Y, -toward.Z);
            var right = Cross(look, new(0, 1, 0)); var up = Cross(right, look);
            return plan.Select(p => SceneView.World(new(p.X, p.Y, 8))).Select(w => new Pt(Dot(w, right), -Dot(w, up))).ToArray();
        }
        test("c5 from above, the 3D model turns the same way as the plan at every angle", Turn(plan) > 0 && Enumerable.Range(0, 24).All(i => new[] { 20.0, 30, 60, 89 }.All(t => Turn(Seen(15 * i, t)) > 0)));
        var straight = Seen(0, 89);
        test("c5 seen straight down, right on the sheet is right and down is down", straight[1].X > straight[0].X && straight[5].Y > straight[0].Y);
        test("c5 higher stays higher", SceneView.World(new(0, 0, 8)).Y == 8);
        var special = Wall(8, new(0, 0), new(100, 0)) with { Surface = SurfaceKind.Specialty };
        test("c20 a wall marked as another specialty surface is still a wall in the 3D window", SceneBuilder.Build([special, Lid(0, 0, 50, 50)], Scale).Faces.Select(f => f.Ceiling).SequenceEqual([false, true]));

        var gable = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(50, 0), new(100, 0)], 3, 1, []) { Tops = [0, 3, 0], CeilingLevel = 8 };
        test("b28 a gable that tops out at 11 ft is bold at its peak only", Enumerable.Range(0, 3).Select(i => HeightCaption.Bold(gable, i)).SequenceEqual([false, true, false]) && HeightCaption.Wall(gable, 1) == "3 ft above 8 ft");
        var lid = Lid(0, 0, 50, 50);
        test("b28 a 12 ft ceiling is bold on its level, a 9 ft or blank one is not", HeightCaption.Bold(lid with { CeilingLevel = 12 }, 0) && !HeightCaption.Bold(lid with { CeilingLevel = 12 }, 1) && !HeightCaption.Bold(lid with { CeilingLevel = 9 }, 0) && !HeightCaption.Bold(lid, 0));
        test("b28 walls: over 10 ft bold, 10 ft not", HeightCaption.Bold(Wall(12, new(0, 0), new(1, 0)), 0) && !HeightCaption.Bold(Wall(10, new(0, 0), new(1, 0)), 0) && HeightCaption.Wall(Wall(12, new(0, 0), new(1, 0)), 0) == "12 ft");
        test("c5 a quarter turn puts the viewer on the right of the sheet", SceneView.Toward(90, 0) is var side && side.X > .999 && Math.Abs(side.Y) + Math.Abs(side.Z) < 1e-9);
    }

    // Round dots at the ends of a dimension line are read like ticks.
    static async Task Dots(Action<string, bool> test, Func<string> pdf)
    {
        Documents.WriteText(pdf(), 100, 100, []); // registers the fonts
        async Task<List<Seg>> Page(Action<XGraphics> draw)
        {
            var file = pdf();
            using (var doc = new PdfDocument())
            {
                var page = doc.AddPage(); page.Width = XUnit.FromPoint(1000); page.Height = XUnit.FromPoint(750);
                using (var g = XGraphics.FromPdfPage(page)) draw(g);
                doc.Save(file);
            }
            using var plan = await Blueprint.Open(s => { using var f = File.OpenRead(file); f.CopyTo(s); });
            return plan.Strokes(1).Strokes;
        }
        PlacedText[] words = [new("8'-0\"", new(98, 252), 2.7, 2.7, 10), new("MAIN FLOOR", new(240, 300), 2.7, 30, 2.7), new("TOP PLATE", new(240, 204), 2.7, 30, 2.7)];
        var pen = new XPen(XColors.Black, .3);
        bool read = true;
        foreach (var size in new[] { .8, 1.5, 2.5, 4, 5.5 })
        {
            var strokes = await Page(g => { g.DrawLine(pen, 100, 204, 100, 300); foreach (int y in new[] { 204, 300 }) g.DrawEllipse(XBrushes.Black, 100 - size / 2, y - size / 2, size, size); });
            read &= Dimensions.Find(1, strokes, words).Found.SingleOrDefault() is { Feet: 8, Kind: DimensionKind.FloorToPlate } d && Math.Abs(d.Top - 204) < .1 && Math.Abs(d.Bottom - 300) < .1;
        }
        test("b31 8'-0\" between round dots of five sizes is read, floor to plate", read);
        var chain = await Page(g => { g.DrawLine(pen, 100, 204, 100, 420); foreach (int y in new[] { 204, 300, 420 }) g.DrawEllipse(XBrushes.Black, 99, y - 1, 2, 2); });
        test("b31 a dot between two dimensions on one line ends both", Dimensions.Find(1, chain, [.. words, new("10'-0\"", new(98, 360), 2.7, 2.7, 10)]).Found.Select(f => f.Feet).Order().SequenceEqual([8m, 10m]));
        var stray = await Page(g => { g.DrawLine(pen, 100, 204, 100, 300); for (int i = 0; i < 20; i++) g.DrawEllipse(XBrushes.Black, 110 + 5 * i, 250, 2, 2); g.DrawEllipse(pen, 99, 203, 2, 2); g.DrawEllipse(XBrushes.Black, 90, 290, 20, 20); });
        test("b31 dots off the line, open circles and large discs are not line ends", stray.Count == 1);
    }
}
