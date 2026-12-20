using Drywall;

// 0.2.3.2 recognition: metric elevations (7.1), metric ceiling tags (7.2),
// dimensions between level markers (7.3) and fractions (7.4).
static class MetricChecks
{
    static HeightNote? One(string line) => Vertical.Read(1, line).SingleOrDefault();
    static TextPiece P(string text, double x, double y, double size = 4) => new(text, new Pt(x, y), size);
    static bool Near(decimal a, decimal b, decimal tol = 0.0005m) => Math.Abs(a - b) <= tol;

    public static async Task Run(Action<string, bool> test, string folder)
    {
        // 7.1 Forms from the brief.
        test("7.1 LEVEL 1 85000 is a level in mm", One("LEVEL 1 85000") is { Surface: "Level", Unit: Vertical.MillimetresInferred } a && Near(a.Feet, 85000 / 304.8m));
        test("7.1 10 000 T/O LEVEL 1 (grouped digits) is a level in mm", One("10 000 T/O LEVEL 1") is { Surface: "Level", Unit: Vertical.MillimetresInferred } b && Near(b.Feet, 10000 / 304.8m));
        test("7.1 T/O SLAB 100.000 is a floor in metres", One("T/O SLAB 100.000") is { Surface: "Floor", Unit: "m assumed" } c && Near(c.Feet, 100 / .3048m));
        test("7.1 U/S STL DECK 104.500 is structure", One("U/S STL DECK 104.500") is { Surface: "Structure" } d && Near(d.Feet, 104.5m / .3048m));
        test("7.1 MAIN FLOOR LEVEL 49.50' is decimal feet", One("MAIN FLOOR LEVEL 49.50'") is { Surface: "Level", Unit: null, Feet: 49.5m });
        test("7.1 FINISHED FLOOR 100 000 is a floor in mm", One("FINISHED FLOOR 100 000") is { Surface: "Floor" } e && Near(e.Feet, 100000 / 304.8m));
        test("7.1 T/O WALL 103.050 is a top of wall in metres", One("T/O WALL 103.050") is { Surface: "Top" } f && Near(f.Feet, 103.05m / .3048m));
        test("7.1 U/S STRUCTURE 104.200 is structure", One("U/S STRUCTURE 104.200") is { Surface: "Structure" } g && Near(g.Feet, 104.2m / .3048m));
        test("7.1 suffixes (- 02, (HIGH)) are read", One("U/S STL DECK - 01 (HIGH) 104.150") is { Surface: "Structure" } && One("T/O SLAB (MAIN) 100.000")?.Surface == "Floor");
        test("7.1 two decimals with no unit stay unconfirmed", One("EL: 85.00") is { Unit: Vertical.MetresOrFeet });

        // Difference between compatible elevations: 100.000 to 103.050 m = 3.050 m = 10.007 ft.
        var slab = One("T/O SLAB 100.000")! with { At = new Pt(100, 500) };
        var top = One("T/O WALL 103.050")! with { At = new Pt(100, 300) };
        test("7.1 100.000 to 103.050 m is 10.007 ft", Datums.Difference(slab, top) is decimal diff && Math.Round(diff, 3) == 10.007m && Math.Round(diff * .3048m, 3) == 3.050m);
        test("7.1 no difference across sheets", Datums.Difference(slab, top with { Page = 2 }) == null);
        test("7.1 no difference between metric and imperial markers", Datums.Difference(slab, One("T.O. WALL 10'-0\"")!) == null);
        test("7.1 no difference with an unconfirmed unit", Datums.Difference(slab, One("EL: 103.05")!) == null);
        test("7.1 an absolute elevation is never a wall height", HeightResolver.Propose(ReliabilityChecks.Room(false), [ReliabilityChecks.Room(false)],
            [top with { At = new Pt(300, 300) }], _ => null).Feet == null);

        // Units are settled only by the drawing set's own evidence.
        var dual = Vertical.UnitEvidence(string.Join(" ", Enumerable.Repeat("SCALE 1:100 3 600 2400mm", 10)));
        test("7.1 metric drawing evidence counted", Vertical.System(dual) == "metric");
        test("7.1 imperial drawing evidence counted", Vertical.System(Vertical.UnitEvidence(string.Join(" ", Enumerable.Repeat("12'-6\" 1/4\" = 1'-0\"", 12)))) == "imperial");
        // Found on a development drawing: a metric set printing door sizes in feet and inches ("3'0\"x6'8\"")
        // was settled as imperial, so "LEVEL 2 13.81" (metres) was shown as 13.81 ft.
        var doors = string.Join(" ", Enumerable.Repeat("SCALE 1:100 2400mm 3'0\"x6'8\" 2'-8\"x6'-8\" 3'0\" X 7'0\"", 12));
        test("7.1 door sizes in feet do not make a metric set imperial", Vertical.UnitEvidence(doors) is { Metric: 24, Imperial: 0 } && Vertical.System(Vertical.UnitEvidence(doors)) == "metric");
        test("7.1 feet-and-inch dimensions still count beside door sizes", Vertical.UnitEvidence("3'0\"x6'8\" 12'-6\" 9'-0\"") is { Imperial: 2 });
        test("7.1 mixed drawing settles nothing", Vertical.System(Vertical.UnitEvidence(string.Join(" ", Enumerable.Repeat("12'-6\" [3810] 1:100", 12)))) == null);
        var el = One("EL: 85.00")!;
        test("7.1 two-decimal level settled as metres on a metric set", Vertical.Settle(el, "metric") is { Unit: Vertical.MetresMetric } m && Near(m.Feet, 85 / .3048m));
        test("7.1 two-decimal level settled as feet on an imperial set", Vertical.Settle(el, "imperial") is { Unit: Vertical.FeetImperial, Feet: 85.00m });
        // Found on held-back drawings: a bare EL number on an imperial set was shown as metres (230.59 -> 756.5 ft).
        var plate = One("TOP PLATE EL 230.59");
        test("7.1 bare-number elevation keeps its unit open", plate is { Surface: "Plate", Unit: Vertical.ElevationUnconfirmed } && Vertical.IsElevation(plate));
        test("7.1 bare-number elevation settled as feet on an imperial set", Vertical.Settle(plate!, "imperial") is { Unit: Vertical.ElevationImperial, Feet: 230.59m } ip && Vertical.IsElevation(ip));
        test("7.1 bare-number elevation settled as metres on a metric set", Vertical.Settle(plate!, "metric") is { Unit: Vertical.ElevationMetric } mp && Near(mp.Feet, 230.59m / .3048m));
        test("7.1 bare-number elevation stays unconfirmed without evidence", Vertical.Settle(plate!, null).Unit == Vertical.ElevationUnconfirmed);
        test("7.1 elevation with printed feet is not reconverted", One("TOP OF WALL EL 223'-3\"") is { Unit: Vertical.Elevation } fe && Vertical.Settle(fe, "imperial").Feet == fe.Feet);
        test("7.1 unsettled mm stays unusable", Vertical.Settle(One("CLG 2700")!, null).Unit == Vertical.MillimetresInferred);

        // 7.2 Metric ceiling tags and legends.
        test("7.2 CLG 2700 is a ceiling in mm", One("CLG 2700") is { Surface: "Ceiling", Unit: Vertical.MillimetresInferred } h && Near(h.Feet, 2700 / 304.8m));
        test("7.2 GYP BD 2440 read", One("GYP BD 2440") is { Unit: Vertical.MillimetresInferred } i && Near(i.Feet, 2440 / 304.8m));
        test("7.2 GWB @ 2750 AFF read", One("GWB @ 2750 AFF") is { Unit: Vertical.MillimetresInferred } j && Near(j.Feet, 2750 / 304.8m));
        test("7.2 ACT-1 2800 carries its tag", One("ACT-1 2800") is { Tag: "ACT-1", Surface: "Acoustic" });
        test("7.2 GWB-2 3050 carries its tag", One("GWB-2 3050") is { Tag: "GWB-2" } k && Near(k.Feet, 3050 / 304.8m));
        test("7.2 SWC-1 3200 carries its tag", One("SWC-1 3200")?.Tag == "SWC-1");
        test("7.2 a ceiling height of 200 mm is refused", One("CLG 200") == null);
        var legend = Vertical.Legend([P("ACT-1", 100, 100), P("NEW T-BAR CEILING SYSTEM 610mm x 1220mm ACOUSTIC TILE", 160, 100),
            P("GWB-1", 100, 120), P("13mm GYPSUM BOARD CEILING ON FURRING", 160, 120), P("SWC-1", 100, 140), P("SPECIALTY WALL COATING ON CONCRETE", 160, 140)]);
        test("7.2 legend rows read", legend.Count == 3 && legend["GWB-1"].Contains("GYPSUM"));
        var act = Vertical.Meaning(Vertical.Settle(One("ACT-1 2800")!, "metric"), legend, new Dictionary<string, string>());
        var gwb = Vertical.Meaning(Vertical.Settle(One("GWB-1 2800")!, "metric"), legend, new Dictionary<string, string>());
        var swc = Vertical.Meaning(Vertical.Settle(One("SWC-1 3200")!, "metric"), legend, new Dictionary<string, string>());
        test("7.2 acoustic tile is never drywall", act.Surface == "Acoustic" && act.Legend != null);
        test("7.2 a gypsum board tag becomes a ceiling height", gwb is { Surface: "Ceiling", Unit: Vertical.MetricDrawing } && Near(gwb.Feet, 2800 / 304.8m));
        test("7.2 a non-board finish is neither ceiling nor drywall", swc.Surface == "Other finish");
        var swapped = Vertical.Meaning(Vertical.Settle(One("GWB-1 2800")!, "metric"),
            Vertical.Legend([P("GWB-1", 100, 100), P("PERFORATED METAL PANEL CEILING", 160, 100)]), new Dictionary<string, string>());
        test("7.2 a code means what this set's legend says, not what the abbreviation suggests", swapped.Surface == "Other finish");
        var nolegend = Vertical.Meaning(Vertical.Settle(One("GWB-1 2800")!, "metric"), null, new Dictionary<string, string>());
        test("7.2 a tag without a legend is flagged and never applied", nolegend.Unit!.EndsWith(Vertical.NoLegend)
            && HeightResolver.Propose(ReliabilityChecks.Room(), [ReliabilityChecks.Room()], [nolegend with { At = new Pt(300, 300) }], _ => null).Feet == null);
        test("7.2 a gypsum tag with a legend applies to the room", HeightResolver.Propose(ReliabilityChecks.Room(), [ReliabilityChecks.Room()],
            [gwb with { At = new Pt(300, 300) }], _ => null) is { Feet: decimal ft } && Near(ft, 2800 / 304.8m));
        test("7.2 two different definitions of one code are dropped", Vertical.Legend([P("GWB-1", 100, 100), P("GYPSUM BOARD CEILING", 160, 100), P("GWB-1", 100, 300), P("ACOUSTIC PANEL CEILING", 160, 300)]).Count == 0);
        test("7.2 a line of several tags gives one note each", Vertical.Read(1, [P("ACT-1 2800 ACT-1 2800", 100, 100)], "").Count() == 2);

        // 7.3 Dimensions between level markers.
        var level1 = One("LEVEL 1 85000")! with { At = new Pt(800, 500) };
        var level2 = One("LEVEL 2 89250")! with { At = new Pt(800, 300) };
        var deck = One("U/S STL DECK 104.500")! with { At = new Pt(200, 300) };
        var slab2 = One("T/O SLAB 100.000")! with { At = new Pt(200, 500) };
        var between = Datums.Between(1, [level1, level2, deck, slab2], [P("4250", 780, 400), P("4500", 180, 400), P("4250", 780, 600), P("3000", 780, 400)], "").ToList();
        test("7.3 storey dimension between two level markers is floor to floor", between.Any(n => n is { Surface: "Floor to floor" } && Near(n.Feet, 4250 / 304.8m)));
        test("7.3 slab to deck dimension is height to structure", between.Any(n => n is { Surface: "Structure AFF" } && Near(n.Feet, 4500 / 304.8m)));
        test("7.3 the same number outside the two markers is not used", between.Count(n => n.Surface == "Floor to floor") == 1);
        test("7.3 a dimension that matches no marker pair is not used", between.Count == 2);
        var imperial = Datums.Between(1, [One("523'-2\" LEVEL 1")! with { At = new Pt(800, 500) }, One("535'-2\" LEVEL 2")! with { At = new Pt(800, 300) }],
            [P("12'-0\"", 780, 400), P("12'-0\"", 100, 400)], "").ToList();
        test("7.3 imperial storey dimension read once, near its markers", imperial.Single() is { Surface: "Floor to floor", Feet: 12m });
        test("7.3 a level marker drawn lower than its partner is not paired", !Datums.Between(1, [level1 with { At = new Pt(800, 300) }, level2 with { At = new Pt(800, 500) }], [P("4250", 780, 400)], "").Any());

        // Spot elevations near the project datum only, never on sheets with level markers.
        var spots = Datums.Spots([level1 with { Page = 3 }], new Dictionary<int, (List<TextPiece>, string)>
        {
            [1] = ([P("85500", 100, 100), P("12500", 100, 140), P("99000", 100, 180)], "FLOOR PLAN"),
            [3] = ([P("85500", 100, 100)], "BUILDING SECTION"),
        }).ToList();
        test("7.1 spot elevation near the datum read on a plan", spots.Single() is { Page: 1, Surface: "Floor" } s && Near(s.Feet, 85500 / 304.8m));
        test("7.1 spot elevations need a project datum of 50 m or more", !Datums.Spots([One("10 000 T/O LEVEL 1")!], new Dictionary<int, (List<TextPiece>, string)> { [1] = ([P("11 560", 100, 100)], "") }).Any());

        // 7.4 Fractions.
        var raised = Vertical.Read(1, [P("TOP OF PLATE", 140, 100, 7.4), P("19'-1", 100, 100, 7.4), P("1/2\"", 113, 99, 4.9)], "").ToList();
        test("7.4 19'-1 1/2\" with a raised fraction is not read as 19'-1\"", raised.Single() is { Surface: "Plate", Feet: 19.125m });
        var stacked = Vertical.Read(1, [P("CLG HT", 60, 100, 7), P("9'-6", 100, 100, 7), P("3", 112, 97, 4), P("4", 112, 103, 4)], "").ToList();
        test("7.4 stacked 3 over 4 gives 9'-6 3/4\"", stacked.Single().Feet == 9.5625m);
        test("7.4 unicode fraction", One("CLG HT 8'-1½\"")?.Feet == 8.125m);
        test("7.4 separated feet and inches", One("CLG HT 8' 6\"")?.Feet == 8.5m);
        test("7.4 a fraction far from the value is not joined", Vertical.Read(1, [P("CLG HT", 60, 100, 7), P("9'-6", 100, 100, 7), P("1/2\"", 200, 100, 4)], "").Single().Feet == 9.5m);
        test("7.4 a larger number is never taken as a fraction", Vertical.JoinFractions([P("9'-6", 100, 100, 4), P("1/2\"", 112, 100, 8)]).Count == 2);
        test("7.4 an odd denominator is refused", Vertical.JoinFractions([P("9'-6", 100, 100, 7), P("1/3\"", 112, 100, 4)]).Count == 2);
        test("7.4 full precision kept: 9'-1 1/8\" = 9.09375", One("CLG HT 9'-1 1/8\"")?.Feet == 9.09375m);

        // End to end through a PDF: positions, fraction, legend and unit evidence.
        var pdf = Path.Combine(folder, "metric-" + Guid.NewGuid().ToString("N")[..8] + ".pdf");
        var filler = Enumerable.Range(0, 24).Select(k => ($"{2400 + k * 100}mm", 40.0 + k * 30, 40.0, 6.0));
        Documents.WriteText(pdf, 1000, 750, [.. filler, ("SCALE 1:100", 40, 700, 8), ("GWB-1", 600, 600, 6), ("GYPSUM BOARD CEILING", 650, 600, 6),
            ("GWB-1 2700", 300, 300, 6), ("ACT-1", 600, 640, 6), ("SUSPENDED ACOUSTIC TILE CEILING", 650, 640, 6), ("ACT-1 2440", 400, 300, 6)]);
        using var doc = await Blueprint.Open(st => { using var fs = File.OpenRead(pdf); fs.CopyTo(st); });
        var (notes, _, _, _) = await doc.Heights(null, CancellationToken.None);
        test("7.2 PDF: gypsum tag read as a metric ceiling from the legend", notes.Any(n => n is { Surface: "Ceiling", Unit: Vertical.MetricDrawing, Tag: "GWB-1" } && Near(n.Feet, 2700 / 304.8m)));
        test("7.2 PDF: acoustic tag stays acoustic", notes.Any(n => n is { Surface: "Acoustic", Tag: "ACT-1" }) && !notes.Any(n => n.Tag == "ACT-1" && n.Surface == "Ceiling"));

        // A plan's own storey title joined to a nearby door height is not a level marker.
        var titled = Blueprint.PageHeights(1, [P("THIRD FLOOR", 100, 100), P("6'-8\"", 104, 104), P("CLG HT 9'-0\"", 400, 400)], "THIRD FLOOR PLAN");
        test("Storey title on its own plan is not read as a level", titled.Count() == 1 && titled.Single().Surface == "Ceiling");
        test("Storey marker on a section still read", Blueprint.PageHeights(1, [P("THIRD FLOOR", 100, 100), P("20'-8\"", 104, 104)], "BUILDING SECTION").Single().Surface == "Level");

        // Order independence of the new readers.
        TextPiece[] markers = [P("LEVEL 1", 800, 500), P("85000", 800, 506), P("LEVEL 2", 800, 300), P("89250", 800, 306), P("4250", 780, 400), P("TOP OF PLATE", 140, 600, 7.4), P("19'-1", 100, 600, 7.4), P("1/2\"", 113, 599, 4.9)];
        var reference = Vertical.Read(1, markers, "").Select(n => n.ToString()).Order().ToArray();
        var rng = new Random(7412); bool same = true;
        for (int r = 0; r < 12; r++) same &= Vertical.Read(1, markers.OrderBy(_ => rng.Next()).ToArray(), "").Select(n => n.ToString()).Order().SequenceEqual(reference);
        test("Metric and fraction reading identical in any text order", same && reference.Length >= 3);
    }
}
