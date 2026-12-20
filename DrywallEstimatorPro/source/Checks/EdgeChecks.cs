using Drywall;

// 0.2.3.2 edge cases for OCR text, high work geometry, corrections and evidence.
static class EdgeChecks
{
    static readonly DateTimeOffset When = new(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);
    public static async Task Run(Action<string, bool> test, Action<string, Action> reject)
    {
        // OCR text cleaning: only quotes, primes and a letter O inside a number change.
        test("OCR 1O'-O\" becomes 10'-0\"", OcrText.Clean("1O'-O\"") == "10'-0\"");
        test("OCR words with O unchanged", OcrText.Clean("OFFICE ROOM DOOR") == "OFFICE ROOM DOOR");
        test("OCR primes become feet and inch marks", OcrText.Clean("9\u2032-0\u2033 CLG") == "9'-0\" CLG");
        test("OCR doubled apostrophe read as inch mark", OcrText.Clean("8'-6'' CLG") == "8'-6\" CLG");
        test("OCR comma decimal coordinates rejected", OcrText.Parse("1200,5\t800\t240\t40\tCLG HT 9'-0\"").Count == 0);
        test("OCR NaN coordinates rejected", OcrText.Parse("NaN\t800\t240\t40\tX").Count == 0);
        test("OCR tab inside text kept with the text", OcrText.Parse("1\t2\t3\t4\tA\tB").Single().Text == "A\tB");
        reject("OCR image width zero refused", () => OcrText.Pieces([new("X", 1, 1, 1, 1)], 0));
        var far = OcrText.Pieces([new("CLG HT 9'-0\"", 1200, 800, 240, 40), new("CLG HT 9'-0\"", 2400, 800, 240, 40)], 4000);
        test("OCR same text in two places kept twice", far.Count == 2);

        // OCR through Heights: cancellation is not swallowed; OCR pages add unit evidence.
        var pdf = Path.Combine(Path.GetTempPath(), "dep-edge-" + Guid.NewGuid().ToString("N")[..8] + ".pdf");
        Documents.WriteText(pdf, 1000, 750, []);
        using (var doc = await Blueprint.Open(s => { using var f = File.OpenRead(pdf); f.CopyTo(s); }))
        {
            bool cancelled = false;
            try { await doc.Heights(null, default, (_, _) => throw new OperationCanceledException()); }
            catch (OperationCanceledException) { cancelled = true; }
            test("OCR cancellation stops the reading", cancelled);
            var metricPage = Enumerable.Range(0, 25).Select(i => new TextPiece(i % 2 == 0 ? "SCALE 1:100" : "2400mm", new Pt(50 + 30 * i, 600), 3)).ToList();
            metricPage.Add(new TextPiece("EL: 85.00", new Pt(500, 100), 3));
            var scan = await doc.Heights(null, default, (_, _) => Task.FromResult(metricPage));
            test("OCR page counts as drawing-set unit evidence", scan.Notes.Any(n => n.Line == "EL: 85.00" && n.Unit == Vertical.MetresMetric && n.Method == OcrText.Method));
        }
        File.Delete(pdf);

        // High work geometry.
        Calibration scale = new(new(0, 0), new(100, 0), 10);
        var wall = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 14, 1, []);
        test("P8 wall entirely below the height gives nothing", HighWork.WallAbove(wall with { Height = 9 }, scale, 10) == 0);
        test("P8 wall top exactly at the height gives nothing", HighWork.WallAbove(wall with { Height = 10 }, scale, 10) == 0);
        var falling = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 14, 1, []) { Tops = [14, 8] };
        test("P8 falling top line cut at the height (4 x 4 / 2 / 6 x 10 = 13.33)", decimal.Round(HighWork.WallAbove(falling, scale, 10), 4) == 13.3333m);
        var clerestory = new Opening(4, 2, 1) { Sill = 11 };
        test("P8 window wholly above the height deducts all of it", HighWork.WallAbove(wall with { Openings = [clerestory] }, scale, 10) == 32);
        test("P8 two windows counted", HighWork.WallAbove(wall with { Openings = [clerestory with { Count = 2 }] }, scale, 10) == 24);
        test("P8 two faces deduct twice", HighWork.WallAbove(wall with { Sides = 2, Openings = [clerestory] }, scale, 10) == 64);
        var arch = new Opening(4, 12, 1) { Shape = OpeningShape.RoundHead };
        double d = 1, r = 2;
        decimal segment = (decimal)(r * r * Math.Acos(d / r) - d * Math.Sqrt(r * r - d * d));
        test("P8 round head cut above its spring line deducts the circular segment", Math.Abs(HighWork.WallAbove(wall with { Openings = [arch] }, scale, 11) - (30 - segment)) < .0001m);
        reject("P8 high work above-area on a ceiling refused", () => HighWork.WallAbove(wall with { Ceiling = true }, scale, 10));
        var job = new Project { Name = "Edge", Drawing = "a", Pages = 1, Terms = new(Method: Pricing.Markup, LabourCost: 1) }.Calibrate(1, scale).Add(wall);
        reject("P8 percentage with Level 4 rate pricing refused", () => (job with { Terms = new(), Extras = new JobCosts { HighMode = HighWork.Percent, HighPercent = 10, HighAbove = 10 } }).Calculate());
        test("P8 method with no amount adds nothing", (job with { Extras = new JobCosts { HighMode = HighWork.Fixed, HighAbove = 10 } }).Calculate() is { HighArea: 140, Direct: 140 });
        test("P8 changing method changes area only for walls (above vs whole)",
            (job with { Extras = new JobCosts { HighMode = HighWork.Above, HighAbove = 10 } }).Calculate().HighArea == 40 &&
            (job with { Extras = new JobCosts { HighMode = HighWork.Whole, HighAbove = 10 } }).Calculate().HighArea == 140);
        test("P8 worked example unaffected by high work methods", Documents.Sample(true).Calculate() is { Area.Installed: 451, Sheets: 16, Subtotal: 383.35m });

        // Corrections: scope and matching.
        var note = Vertical.Read(4, [new TextPiece("CLG HT 9'-0\"", new(300, 300), 4)], "RCP").Single();
        var here = new Correction(Corrections.Ignore, note.Line, 4, note.At, null, null, "test", When);
        test("P9 position rule ignores a note with no position", Corrections.Apply([note with { At = null }], [here]).Notes.Count == 1);
        test("P9 position rule ignores the same text 10 units away", Corrections.Apply([note with { At = new Pt(310, 300) }], [here]).Notes.Count == 1);
        test("P9 page rule without position matches anywhere on that page only",
            Corrections.Apply([note, note with { At = new Pt(800, 800) }, note with { Page = 5 }], [here with { At = null }]).Notes is [{ Page: 5 }]);
        test("P9 text match ignores case and spacing", Corrections.Apply([note with { Line = "clg  ht 9'-0\"" }], [here with { Page = null, At = null }]).Notes.Count == 0);
        reject("P8 fixed amount with the whole surface method refused", () => (job with { Extras = new JobCosts { HighMode = HighWork.Whole, HighFixed = 150, HighAbove = 10 } }).Calculate());
        reject("P8 fixed amount with the area above method refused", () => (job with { Extras = new JobCosts { HighMode = HighWork.Above, HighFixed = 150, HighAbove = 10 } }).Calculate());
        test("P9 unused rule reported with zero readings", Corrections.Apply([note], [here with { Line = "NOTHING" }]).Log.Single().Contains("0 readings"));
        var tagNote = Vertical.Meaning(Vertical.Read(5, "GWB-1 2700").Single(), null, new Dictionary<string, string>());
        test("P9 tag rule matches the code in any case", Corrections.Apply([tagNote], [new(Corrections.Tag, "gwb-1", null, null, null, "Gypsum", "spec", When)]).Notes.Single().Surface == "Ceiling");
        var shuffled = Corrections.Apply([note with { Page = 5 }, note], [here]).Notes;
        test("P9 result does not depend on note order", shuffled is [{ Page: 5 }] && Corrections.Apply([note, note with { Page = 5 }], [here]).Notes is [{ Page: 5 }]);

        // Evidence.
        var ev = new SourceEvidence("Direct • x", [new SourceRef("a.pdf", 1, new Pt(1, 2), "PDF text", HeightStatus.Medium, "Ceiling", 9, "CLG HT 9'-0\"")]);
        test("P6 evidence compares by value", ev == new SourceEvidence("Direct • x", [ev.Items[0] with { }]));
        test("P6 evidence differs when a position differs", ev != new SourceEvidence("Direct • x", [ev.Items[0] with { At = new Pt(1, 3) }]));
        var traced = wall with { HeightSource = "Direct • x", HeightEvidence = ev };
        test("P6 evidence applies while its source is current", traced.Evidence().Length == 1 && (traced with { HeightSource = "Direct • y" }).Evidence().Length == 0);
        var locked = job with { Traces = [wall with { Locked = true, HeightStatus = HeightStatus.Confirmed }] };
        var lockedNote = Vertical.Read(1, [new TextPiece("WALL HT 12'-0\"", new(50, 0), 2)], "PLAN").Single();
        test("P6 locked trace gets no new evidence", HeightResolver.Apply(locked, HeightResolver.ProposeAll(locked, [lockedNote], _ => null)).Traces.Single().HeightEvidence == null);
    }
}
