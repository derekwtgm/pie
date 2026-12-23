using System.Globalization;
using System.Text;
using Drywall;

// 0.2.3.7: what the Heights window, Auto heights, the scan review and the correction list promise about a height,
// checked against the rules they now share in the engine.
static class HeightWindowChecks
{
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10);
    static readonly Pt[] Left = [new(100, 100), new(300, 100), new(300, 300), new(100, 300)], Right = [new(400, 100), new(600, 100), new(600, 300), new(400, 300)];
    static readonly DateTimeOffset When = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    static HeightNote Note(string line, Pt? at = null, int page = 1, string? room = null, string? level = null) =>
        Vertical.Read(page, [new TextPiece(line, at ?? new(200, 200), 2)], "FLOOR PLAN").Single() is var n ? n with { Room = room ?? n.Room, Level = level ?? n.Level } : throw new InvalidOperationException();
    static Trace Lid(Pt[] at, string? name = null, int page = 1) => new(Guid.NewGuid(), page, true, at, 0, 1, []) { ScannedRoom = name };
    static Trace Wall(Pt[] at, string? name = null, decimal height = 8) => new(Guid.NewGuid(), 1, false, [.. at, at[0]], height, 1, []) { ScannedRoom = name };
    static Project Job(params Trace[] traces) => new Project { Name = "Heights", Drawing = "a.pdf", Pages = 3, Scales = new() { [1] = Scale, [2] = Scale, [3] = Scale }, Traces = traces };
    static HeightProposal Row(Project job, Trace t, params HeightNote[] notes) => HeightResolver.ProposeAll(job, notes, p => "MAIN FLOOR").Single(x => x.Trace == t.Id);

    // One page: a picture over the whole sheet, then the text, drawn normally (mode 0) or invisibly (mode 3) as a scanner does.
    static byte[] Page(string[] text, int mode, bool picture, int width = 1224, int height = 792, string extra = "")
    {
        var content = new StringBuilder();
        if (picture) content.Append($"q {width} 0 0 {height} 0 0 cm /Im Do Q\n");
        content.Append(extra).Append($"BT /F 10 Tf {mode} Tr 14 TL 100 600 Td\n");
        foreach (var line in text) content.Append($"({line.Replace("(", "\\(").Replace(")", "\\)")}) Tj T*\n");
        content.Append("ET\n");
        string[] objects = ["<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {width} {height}] /Contents 4 0 R /Resources << /Font << /F 5 0 R >> /XObject << /Im 6 0 R >> >> >>",
            $"<< /Length {content.Length} >>\nstream\n{content}endstream", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Type /XObject /Subtype /Image /Width 1 /Height 1 /ColorSpace /DeviceGray /BitsPerComponent 8 /Length 1 >>\nstream\n~\nendstream"];
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (int i = 0; i < objects.Length; i++) { offsets.Add(pdf.Length); pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
        int xref = pdf.Length;
        pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) pdf.Append($"{o:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    public static async Task Run(Action<string, bool> test, Action<string, Action> reject)
    {
        // Rooms named as Scan building saves them: the number in its list, then the name.
        var scanned = BuildingTakeoff.Apply(Job(), [new RoomSelection(1, "3 BEDROOM 2", new(Left, 400, []), 8, 0, 0, []), new RoomSelection(1, "4 KITCHEN", new(Right, 400, []), 8, 0, 0, []) { HeightTyped = true }]);
        var bedroom = scanned.Traces.Single(t => t.Ceiling && t.ScannedRoom == "3 BEDROOM 2");
        var note = Note("BEDROOM 2 9'-0\" CLG", new(900, 600), 2, level: "MAIN FLOOR");
        test("A note naming a room reaches the scanned room, on another sheet of the storey", note.Room == "BEDROOM 2" && Row(scanned, bedroom, note) is { Status: HeightStatus.Medium, Feet: 9 });
        test("The saved room name keeps its number", scanned.Traces.All(t => t.ScannedRoom is "3 BEDROOM 2" or "4 KITCHEN"));
        test("Only one leading number is left out of a room name", HeightResolver.Identity("3 2 BEDROOM").Names.SequenceEqual(["2 BEDROOM"]) && HeightResolver.Identity("3 BEDROOM 2 / CLOSET").Names.SequenceEqual(["BEDROOM 2", "CLOSET"]));
        test("Two sheets naming a scanned room give High", Row(scanned, bedroom, note, note with { Page = 3, At = new Pt(500, 500) }).Status == HeightStatus.High);
        var twin = Job(Lid(Left, "3 BEDROOM 2"), Lid(Right, "7 BEDROOM 2"));
        test("Two scanned rooms with one name are Ambiguous", twin.Traces.All(t => Row(twin, t, note) is { Status: HeightStatus.Ambiguous, Feet: null }));
        var suites = Job(Lid(Left, "1 SUITE A BEDROOM 2"), Lid(Right, "2 SUITE B BEDROOM 2"));
        var suiteA = Note("SUITE A BEDROOM 2 9'-0\" CLG", new(900, 600), 2, level: "MAIN FLOOR");
        test("A suite in the note tells scanned rooms apart", Row(suites, suites.Traces[0], suiteA).Feet == 9 && Row(suites, suites.Traces[1], suiteA).Status == HeightStatus.Missing);
        var plain = Lid(Left);
        var about = Note("CLG 9'-0\" +/-");
        test("The fixture reads a tolerance", about.Approximate);
        var sure = Row(scanned, bedroom, about, note);
        test("An approximate note confirms nothing: Medium, and the row says to measure", sure.Status == HeightStatus.Medium && sure.Explanation.Contains("One of the notes gives this height as approximate (+/-): measure it on site"));

        // A note lettered in the hall for the powder room.
        var hall = Lid(Left, "1 HALL"); var powder = Lid(Right, "2 PWDR");
        var pwdr = Note("PWDR 8'-0\" CLG", room: "PWDR");
        var both = Job(hall, powder);
        test("A note naming another measured room is not given to the room it is lettered in", Row(both, hall, pwdr).Status == HeightStatus.Missing && Row(both, powder, pwdr).Feet == 8);
        test("Without that room on the page the note stays with the room around it", Row(Job(hall), hall, pwdr).Feet == 8);
        var bare = Wall(Left); var named = Lid(Left, "2 PWDR");
        test("A hand-traced wall still takes the note inside its own room", Row(Job(bare, named), bare, pwdr).Feet == 8);

        // Heights set by hand never start ticked.
        var wallNote = Note("WALL HT 8'-0\"");
        var kitchen = scanned.Traces.Single(t => !t.Ceiling && t.ScannedRoom == "4 KITCHEN");
        var inKitchen = wallNote with { At = new Pt(500, 200) };
        test("A wall height typed in the scan review is saved as entered by hand", kitchen.HeightSource == "Manual" && scanned.Traces.Where(t => t.Id != kitchen.Id).All(t => t.HeightSource == null));
        test("... and starts unticked, while the typical height does not", Row(scanned, kitchen, inKitchen) is { Status: HeightStatus.Medium } k && !PickedNotes.StartsTicked(k, kitchen)
            && scanned.Traces.Single(t => !t.Ceiling && t.ScannedRoom == "3 BEDROOM 2") is var typical && PickedNotes.StartsTicked(Row(scanned, typical, wallNote), typical));
        var typed = Wall(Left, height: 10) with { HeightSource = "Manual" };
        var disputed = HeightResolver.Mark(Job(typed), [Row(Job(typed), typed, wallNote, Note("WALL HT 9'-0\"", new(210, 210)))]).Traces.Single();
        test("A typed height flagged Conflict once still starts unticked afterwards", disputed is { HeightStatus: HeightStatus.Conflict, Height: 10 } && !PickedNotes.StartsTicked(Row(Job(disputed), disputed, wallNote), disputed));
        var read = HeightResolver.Apply(Job(Wall(Left)), [Row(Job(typed), typed, wallNote) with { Trace = Guid.Empty }]).Traces.Single();
        test("A wall without a height source starts ticked (control)", PickedNotes.StartsTicked(Row(Job(read), read, wallNote), read));

        // Picked notes: the confidence, what is refused, and what is saved.
        var ocr = Note("CLG HT 9'-0\"") with { Method = OcrText.Method };
        test("Picked OCR notes are Low, also on two sheets", PickedNotes.Read(true, [ocr]).Status == HeightStatus.Low && PickedNotes.Read(true, [ocr, ocr with { Page = 2 }]).Status == HeightStatus.Low);
        test("A picked OCR suggestion is Low and keeps the raw text", PickedNotes.Read(true, [ocr with { Method = OcrText.Suggested, Line = "CLG 9'-0\" [OCR read \"CLG 9-O\"]" }]) is { Status: HeightStatus.Low, Feet: 9 } s
            && s.Source([ocr with { Line = "CLG 9'-0\" [OCR read \"CLG 9-O\"]" }]).Contains("9-O"));
        test("OCR does not confirm a printed note", PickedNotes.Read(true, [Note("CLG HT 9'-0\""), ocr with { Page = 2 }]).Status == HeightStatus.Medium);
        test("Picked approximate notes are at most Medium", PickedNotes.Read(true, [about, about with { Page = 2 }]).Status == HeightStatus.Medium);
        test("Two printed sheets picked are High (control)", PickedNotes.Read(true, [Note("CLG HT 9'-0\""), Note("CLG HT 9'-0\"", page: 2)]).Status == HeightStatus.High);
        test("A number without a settled unit cannot be picked", PickedNotes.Read(true, [Note("CEILING 2400")]) is { Feet: null } c && c.Message.Contains("unit not printed"));
        test("The same number is picked once the set settles its unit", PickedNotes.Read(true, [Vertical.Settle(Note("CEILING 2400"), "metric")]) is { Feet: > 7.87m and < 7.88m, Status: HeightStatus.Medium });
        test("An EL. elevation cannot be picked", PickedNotes.Read(true, [Note("CLG EL. 109'-0\"")]) is { Feet: null } e && e.Message.Contains("elevation from the project datum"));
        test("A plate note cannot be picked for a wall, and the message says so", PickedNotes.Read(false, [Note("T/O PLATE 9'-1\"")]) is { Feet: null } p && p.Message.StartsWith("Only wall heights"));
        HeightNote top = Note("T/O WALL 112'-0\""), slab = Note("T/O SLAB 100'-0\"", new(200, 260));
        test("Top of wall minus floor on one sheet is Low", PickedNotes.Read(false, [top, slab]) is { Feet: 12, Status: HeightStatus.Low, Method: PickedNotes.TopMinusFloor });
        test("Top minus floor across sheets is refused", PickedNotes.Read(false, [top with { Page = 2 }, slab]).Feet == null);
        test("Top minus floor across unit systems is refused", PickedNotes.Read(false, [top, Note("T/O SLAB 30.480")]).Feet == null);
        test("A top below its floor is refused", PickedNotes.Read(false, [top with { Feet = 90 }, slab]).Feet == null);

        PickedNotes.Entry Hand(decimal feet, bool locked = false) => new([feet], 0, null, null, [], locked);
        var pick = PickedNotes.Read(false, [wallNote]);
        var picked = new PickedNotes.Entry([8], 0, pick.Source([wallNote]), pick, [wallNote], true);
        var missing = Wall(Right) with { HeightStatus = HeightStatus.Missing };
        test("A typed height given to other walls clears their Missing status", PickedNotes.SaveAlso(missing, Wall(Left), Hand(9), "a.pdf") is { Height: 9, HeightStatus: null, HeightSource: "Manual" });
        var also = PickedNotes.SaveAlso(missing, Wall(Left), picked, "a.pdf");
        test("Picked notes given to other walls bring their own confidence, never Confirmed or the lock", also is { HeightStatus: HeightStatus.Medium, Locked: false } && also.Evidence().Single().Status == HeightStatus.Medium);
        test("Locking in the Heights window is Confirmed", PickedNotes.Save(Wall(Left), picked, "a.pdf") is { Locked: true, HeightStatus: HeightStatus.Confirmed });
        var chosen = PickedNotes.Save(Wall(Left), picked with { Locked = false }, "a.pdf");
        test("A height picked in the Heights window is not ticked over by Auto heights", chosen.HeightStatus == HeightStatus.Medium && Row(Job(chosen), chosen, Note("WALL HT 9'-0\"")) is { Status: HeightStatus.Medium } r && !PickedNotes.StartsTicked(r, chosen));

        var old = Wall(Left) with { HeightSource = "Section 3, sheet A-301" };
        test("A height confirmed in 0.2.3 (a source, no status) starts unticked", !PickedNotes.StartsTicked(Row(Job(old), old, wallNote), old));
        var lidLeft = Lid(Left);
        test("A Low row can be ticked but never starts ticked", Row(Job(lidLeft), lidLeft, ocr) is { Status: HeightStatus.Low } low && PickedNotes.CanTick(low, lidLeft) && !PickedNotes.StartsTicked(low, lidLeft));

        // Editing by hand keeps the mark of the tool that made the surface.
        var lid = Lid(Left);
        var side = PickedNotes.Save(CeilingTools.Drop(lid, 0, 1.5m), Hand(2), "a.pdf");
        test("A bulkhead side with a new drop is still a bulkhead side", side.Height == 2 && SurfaceKind.Of(side) == SurfaceKind.BulkheadSide && HeightResolver.Protected(side) != null);
        test("Its mark is not copied to ordinary walls", PickedNotes.SaveAlso(Wall(Right), side, Hand(2), "a.pdf").HeightSource == "Manual");
        var vault = CeilingTools.VaultWithGables(lid, Scale, 0, 10, 4, 8, true);
        var plane = PickedNotes.Save(vault[0], new([9], vault[0].RisePer12, null, null, [], false), "a.pdf");
        test("A vault plane with a new level is still a vault plane", plane.CeilingLevel == 9 && SurfaceKind.Of(plane) == SurfaceKind.Vaulted && HeightResolver.Protected(plane) != null);
        var gable = PickedNotes.Save(vault.First(t => !t.Ceiling), new([0, 5, 0], 0, null, null, [], false), "a.pdf");
        test("A gable face with a new peak is still a gable face", gable.Height == 5 && SurfaceKind.Of(gable) == SurfaceKind.Gable);
        reject("Vault / soffit refuses a plane of an earlier vault", () => CeilingTools.Vault(vault[0], Scale, 0, 5, 4, 8));
        var clicked = Lid([Left[0], new(300, 102), Left[2], Left[3]]);
        test("A rectangle clicked two units out of square can be vaulted, with its area as traced",
            Math.Abs(CeilingTools.Vault(clicked, Scale, 0, 10, 4, 8).Sum(t => (t with { RisePer12 = 0 }).Quantify(Scale).Installed) - clicked.Quantify(Scale).Installed) < .001m);
        reject("A ceiling five degrees out of square is refused", () => CeilingTools.Vault(Lid([Left[0], new(300, 117), Left[2], Left[3]]), Scale, 0, 10, 4, 8));

        // A height whose reading is ignored or corrected later.
        var high = Note("WALL HT 12'-0\"");
        var room = Wall(Left);
        var applied = HeightResolver.Apply(Job(room), [Row(Job(room), room, high)]);
        Trace After(Project job, params HeightNote[] notes) => HeightResolver.Mark(job, HeightResolver.ProposeAll(job, notes, _ => null), notes).Traces.Single();
        test("A height whose reading is ignored keeps its number and becomes Missing", applied.Traces.Single() is { Height: 12, HeightStatus: HeightStatus.Medium } && After(applied) is { Height: 12, HeightStatus: HeightStatus.Missing });
        test("... also when another note now gives a lower height", After(applied, Note("CLG 9'-0\"")) is { Height: 12, HeightStatus: HeightStatus.Missing });
        test("A height whose reading is still there keeps its status", After(applied, high).HeightStatus == HeightStatus.Medium && After(applied, high with { Line = "WALL HT. 12'-0\" U.N.O." }).HeightStatus == HeightStatus.Medium);
        test("A height typed or confirmed by hand is never marked Missing", After(Job(typed)) == typed && After(Job(room with { Height = 12, Locked = true, HeightSource = "x", HeightStatus = HeightStatus.Confirmed })).HeightStatus == HeightStatus.Confirmed);
        var scannedHigh = high with { Method = OcrText.Method };
        var byOcr = HeightResolver.Apply(Job(room), [Row(Job(room), room, scannedHigh)]);
        string? Marked(HeightNote[] raw, int[] unread) => HeightResolver.Mark(byOcr, HeightResolver.ProposeAll(byOcr, [], _ => null), [], raw, unread).Traces.Single().HeightStatus;
        test("A height from a scanned page keeps its status when that page could not be read this time", Marked([], [1]) == HeightStatus.Low && Marked([], [2]) == HeightStatus.Missing);
        test("... but not when the page's text was read and that reading ignored", Marked([scannedHigh], [1]) == HeightStatus.Missing);
        var pair = PickedNotes.Read(false, [top, slab]);
        var between = PickedNotes.Save(room, new([12], 0, pair.Source([top, slab]), pair, [top, slab], false), "a.pdf");
        test("A top minus floor height needs both its notes", After(Job(between), top, slab).HeightStatus == HeightStatus.Low && After(Job(between), slab).HeightStatus == HeightStatus.Missing);
        HeightNote nine = Note("CLG HT 9'-0\""), slant = Note("6:12 VAULTED CLG", new(200, 210));
        var pitched = HeightResolver.Apply(Job(lidLeft), [Row(Job(lidLeft), lidLeft, nine, slant)]);
        test("A slope note alone (it stays when the ceiling height is ignored) does not support a ceiling level", After(pitched, nine, slant).HeightStatus == HeightStatus.Medium && After(pitched, slant).HeightStatus == HeightStatus.Missing);
        test("A height saved without recorded readings cannot be compared and is left alone", After(Job(room with { HeightSource = "Direct note • old", HeightStatus = HeightStatus.Medium })).HeightStatus == HeightStatus.Medium);
        test("The area, sheets and price do not move when a height is marked", After(applied) is var lost && (applied with { Traces = [lost] }).Calculate() is var now && applied.Calculate() is var was && now.Area == was.Area && now.Sheets == was.Sheets && now.Total == was.Total);

        // Corrections.
        Correction Fix(HeightNote n, decimal feet) => new(Corrections.Value, n.Line, null, null, feet, null, "from the section", When);
        HeightNote Corrected(HeightNote n, Correction rule) => Corrections.Apply([n], [rule]).Notes.Single();
        foreach (var n in new[] { Note("CEILING 2400"), Note("CLG EL. 109'-0\""), ocr with { Method = OcrText.Suggested } })
            test($"A corrected value is used for \"{n.Line}\" ({n.Unit ?? n.Method})", Row(Job(plain), plain, n).Feet == null && Row(Job(plain), plain, Corrected(n, Fix(n, 8.5m))) is { Feet: 8.5m, Status: HeightStatus.Medium });
        var tag = Vertical.Settle(Vertical.Meaning(Vertical.Read(1, "GWB-1 2700").Single(), null, new Dictionary<string, string>()), "metric") with { Method = OcrText.Method, At = new Pt(200, 200), Unit = Vertical.MetricDrawing + Vertical.NoLegend };
        var meaning = new Correction(Corrections.Tag, "GWB-1", null, null, null, "Gypsum", "spec 09 21 16", When);
        test("A tag meaning does not vouch for digits read by OCR", Row(Job(plain), plain, Corrected(tag, meaning)) is { Status: HeightStatus.Low, Feet: not null } g && g.Explanation.Contains("check every digit"));
        test("A tag without a legend is named in the row", Row(Job(plain), plain, tag) is { Status: HeightStatus.Missing } m && m.Explanation.Contains("GWB-1 2700 (tag not in legend)"));
        test("A board note without a tag is not called a tag", Row(Job(plain), plain, Note("CLG HT 9'-0\"") with { Surface = "Board note", Tag = null }).Explanation is var quiet && !quiet.Contains("tag not in legend"));
        test("A C1 tag without a legend gives that as the reason", Row(Job(plain), plain, Note("CLG 9'-0\"") with { Tag = "C1", Unit = Vertical.NoLegend, Line = "C1 9'-0\"" }).Explanation.Contains("C1 9'-0\" (tag not in legend)"));

        // Suggested readings.
        string? First(string raw) => OcrText.Corrected([new TextPiece(raw, new(0, 0), 2)]).Lines[0].Text;
        test("A complete value keeps its digits in a suggestion", First("TIO SLAB 100'-0\"") == "T/O SLAB 100'-0\"" && First("TIO WALL 112'-0\"") == "T/O WALL 112'-0\"" && First("IJ/S CEILING 108'-0\"") == "U/S CEILING 108'-0\"" && First("EL. 124'-0\"") == "EL. 124'-0\"");
        HeightNote main = Note("MAIN FLOOR 100'-0\""), upper = Note("UPPER FLOOR 110'-0\"", new(200, 100));
        test("Suggestions take no part in the floor-to-floor lines", Vertical.Intervals([main, upper]).Any() && !Vertical.Intervals([main, upper with { Method = OcrText.Suggested }]).Any());

        // The slope that changes the area is a source like the height.
        var slope = Note("6:12 VAULTED CLG", new(210, 210));
        var sloped = Row(Job(plain), plain, Note("CLG 9'-0\""), slope);
        test("A slope note is shown and recorded as a source", slope.Rise == 6 && sloped.Rise == 6 && sloped.Sources.Contains(slope) &&
            HeightResolver.Apply(Job(plain), [sloped]).Traces.Single().Evidence().Any(x => x.Line == slope.Line));

        // Text a scanner put on the page counts as text recognition.
        string[] busy = ["CLG HT 9'-0\"", .. Enumerable.Range(0, 40).Select(i => $"FLOOR PLAN LEVEL {i} BEDROOM AND KITCHEN NOTES SEE SECTION FOR WALL AND CEILING FINISH")];
        async Task<(HeightNote Note, bool Asked)> Scan(int mode, bool picture)
        {
            var bytes = Page(busy, mode, picture);
            using var doc = await Blueprint.Open(x => x.Write(bytes));
            bool asked = false;
            var result = await doc.Heights(null, default, (_, _) => { asked = true; return Task.FromResult(new List<TextPiece>()); });
            return (result.Notes.Single(n => n.Surface == "Ceiling" && n.Feet == 9), asked);
        }
        test("Invisible text over a full-page picture is OCR text, however long, and the page goes to OCR", await Scan(3, true) is { Note.Method: OcrText.Method, Asked: true });
        test("Printed text over a picture, and invisible text without one, are read as printed", await Scan(0, true) is { Note.Method: null, Asked: false } && await Scan(3, false) is { Note.Method: null, Asked: false });

        var ceilings = Page([.. busy, "GWB", "9'-6\""], 3, true, extra: "BT /F 24 Tf 3 Tr 100 700 Td (REFLECTED CEILING PLAN) Tj ET\n");
        using (var doc = await Blueprint.Open(x => x.Write(ceilings)))
            test("A ceiling tag in a scanner's text is OCR text too", (await doc.Heights(null, default)).Notes.Where(n => n.Feet == 9.5m).ToArray() is { Length: > 0 } tags && tags.All(n => n.Method == OcrText.Method));

        // A dimension line drawn over a scan, lettered and named by the scanner's text.
        string Line(int mode) => "1 w 300 400 m 300 544 l S 298.5 398.5 m 301.5 401.5 l S 298.5 542.5 m 301.5 545.5 l S " + string.Concat(new[] { ("8'-0\"", 304, 468), ("U/S CEILING", 312, 541), ("MAIN FLOOR", 312, 397) }.Select(t => $"BT /F 8 Tf {mode} Tr {t.Item2} {t.Item3} Td ({t.Item1}) Tj ET\n"));
        async Task<HeightNote[]> Measured(int mode, bool picture)
        {
            using var doc = await Blueprint.Open(x => x.Write(Page([], mode, picture, extra: Line(mode))));
            return [.. (await doc.Heights(null, default)).Notes.Where(n => n.Surface == "Ceiling" && n.Feet == 8)];
        }
        test("A dimension line read with a scanner's text is OCR text, and with printed text it is not", await Measured(0, false) is [{ Method: not OcrText.Method }] && await Measured(3, true) is [{ Method: OcrText.Method }]);

        // The picture given to text recognition: a 36 x 48 in sheet with a bar 3/32 in high, 30 in from the top.
        var sheet = Page([], 0, false, 2592, 3456, FormattableString.Invariant($"0 g 1296 {3456 - 30 * 72} 72 -6.75 re f\n"));
        using (var doc = await Blueprint.Open(x => x.Write(sheet)))
        {
            var strips = new List<OcrStrip>();
            for (int i = 0; await doc.Strip(1, i) is { } one; i++) strips.Add(one);
            test("A large sheet is drawn for OCR at 250 dots per inch, in strips that cover it and overlap", strips.Count > 1 && strips.All(x => x is { Width: 9000, PageHeight: 12000 }) && strips[0].Top == 0
                && strips[^1].Top + strips[^1].Height == 12000 && strips.Zip(strips.Skip(1)).All(x => x.Second.Top == x.First.Top + x.First.Height - 300));
            var bars = strips.Select(x => (x.Top, Rows: Enumerable.Range(0, x.Height).Where(y => x.Pixels[y * x.Width + 4600] < 128).ToArray())).Where(x => x.Rows.Length > 0).ToArray();
            test("3/32 in lettering is 23 pixels high there, at its place on the sheet", bars.Length > 0 && bars.All(x => x.Rows.Length is 23 or 24 && Math.Abs(x.Top + x.Rows[0] - 7500) <= 1));
        }
        using (var doc = await Blueprint.Open(x => x.Write(Page([], 0, false, 2592, 7200))))
            test("A sheet longer than 80 in is drawn no longer than 20,000 pixels", await doc.Strip(1, 0) is { PageHeight: > 19900 and <= 20000 });
        test("A line found in a lower strip keeps its place on the page", OcrText.Pieces(OcrText.Parse("100\t50\t40\t20\tCLG 9'-0\"\n", 3400), 10800).Single().At is var at && Math.Abs(at.Y - 3460 * 1000d / 10800) < .001);
    }
}
