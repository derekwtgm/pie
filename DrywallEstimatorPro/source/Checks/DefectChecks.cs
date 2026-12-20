namespace Drywall;

// 0.2.3.3 defects found by an independent review. Each check reproduces the reported failure.
public static class DefectChecks
{
    static readonly Calibration Scale = new(new(0, 0), new(100, 0), 10); // 0.1 ft per page unit

    // A 12 ft x 20 ft rectangular ceiling; edge 0 is the 12 ft side, so the ridge runs along the 20 ft side.
    static Trace Lid(decimal? stored) => new(Guid.NewGuid(), 1, true, [new(0, 0), new(120, 0), new(120, 200), new(0, 200)], 0, 1, []) { CeilingLevel = stored };

    static Project Job(Trace[] traces, JobCosts extras) =>
        traces.Aggregate(new Project { Name = "Gables", Drawing = "a", Pages = 1, Terms = new(Method: Pricing.Markup, LabourCost: 1), Extras = extras }.Calibrate(1, Scale), (p, t) => p.Add(t));

    static decimal Charge(Project p) { var e = p.Calculate(); return HighWork.Cost(p.Extras, e.HighArea, p.Profile.FinishRate); }

    public static void Run(Action<string, bool> test, Action<string, Action> reject)
    {
        if (Environment.GetEnvironmentVariable("DEP_REPRO") == "5.1")
            foreach (decimal? stored in new decimal?[] { null, 8, 10, 12 })
            {
                var g = CeilingTools.VaultWithGables(Lid(stored), Scale, 0, 6, 3, 12, true).Where(t => !t.Ceiling).ToArray();
                Console.WriteLine($"REPRO 5.1 stored {(stored?.ToString() ?? "blank")}: area-above charge ${Charge(Job(g, new JobCosts { HighMode = HighWork.Above, HighRate = .5m, HighAbove = 10 }))}");
            }
        // ── 5.1 Gable high work: eave 12 ft, rise 3 ft, 12 ft wide, threshold 10 ft, $0.50 per sq ft ──
        foreach (decimal? stored in new decimal?[] { null, 8, 10, 12 })
        {
            var made = CeilingTools.VaultWithGables(Lid(stored), Scale, 0, 6, 3, 12, true);
            var gables = made.Where(t => !t.Ceiling).ToArray();
            foreach (var mode in new[] { HighWork.Whole, HighWork.Above })
            {
                var job = Job(gables, new JobCosts { HighMode = mode, HighRate = .5m, HighAbove = 10 });
                test($"5.1 gables with stored ceiling {(stored?.ToString() ?? "blank")}: {mode} charges $18", Charge(job) == 18m && job.Calculate().HighArea == 36);
            }
            test($"5.1 gable faces stand on the entered 12 ft eave (stored {(stored?.ToString() ?? "blank")})", gables.Length == 2 && gables.All(g => g.CeilingLevel == 12));
        }
        var fresh = CeilingTools.VaultWithGables(Lid(8), Scale, 0, 6, 3, 12, true).Where(t => !t.Ceiling).ToArray();
        foreach (var (threshold, expected) in new[] { (8m, 36m), (10m, 36m), (12m, 36m), (13.5m, 9m), (14m, 4m), (15m, 0m), (16m, 0m) })
        {
            var job = Job(fresh, new JobCosts { HighMode = HighWork.Above, HighRate = .5m, HighAbove = threshold });
            test($"5.1 gable area above {threshold} ft is {expected} sq ft", job.Calculate().HighArea == expected);
        }
        // The area above a height can never be more than the surface itself, whatever its base.
        foreach (var level in new decimal?[] { null, 0, 4, 12, 30 })
            foreach (var h in new[] { 0m, 2m, 10m, 13m, 40m })
            {
                var g = fresh[0] with { CeilingLevel = level };
                var face = g.Quantify(Scale).Net;
                var above = HighWork.WallAbove(g, Scale, h);
                test($"5.1 area above {h} ft on a face based at {(level?.ToString() ?? "floor")} ft is between 0 and the face", above >= 0 && above <= face);
            }
        var again = Job(fresh, new JobCosts { HighMode = HighWork.Above, HighRate = .5m, HighAbove = 13.5m });
        test("Defect 5.1 recalculating identical geometry gives identical results", Enumerable.Range(0, 5).Select(_ => again.Calculate().HighArea).Distinct().Count() == 1);
        // A wall on the floor: empty space is never charged when the threshold is below the wall's base.
        var tall = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 14, 1, []);
        test("Defect 5.1 a 10 ft by 14 ft wall above 10 ft is 40 sq ft", HighWork.WallAbove(tall, Scale, 10) == 40);
        test("Defect 5.1 a raised 2 ft high face based at 12 ft is 20 sq ft above 10 ft (no empty space)", HighWork.WallAbove(tall with { Height = 2, CeilingLevel = 12 }, Scale, 10) == 20);
        test("Defect 5.1 the same raised face above 0 ft is still 20 sq ft", HighWork.WallAbove(tall with { Height = 2, CeilingLevel = 12 }, Scale, 0) == 20);
        // Openings deduct only their part above the height, measured on the wall's own base.
        var window = new Opening(4, 3, 1) { Sill = 9 };
        test("Defect 5.1 a window 9-12 ft deducts its 2 ft above 10 ft", HighWork.WallAbove(tall with { Openings = [window] }, Scale, 10) == 40 - 8);
        test("Defect 5.1 a window on a raised face deducts only above the height", HighWork.WallAbove(tall with { Height = 4, CeilingLevel = 10, Openings = [new Opening(2, 1, 1) { Sill = 1 }] }, Scale, 11) == 30 - 2);
        // Asymmetric gable: ridge 3 ft from one end of a 12 ft wall, 4 ft rise, eave 10 ft.
        var lopsided = CeilingTools.VaultWithGables(Lid(null), Scale, 0, 3, 4, 10, true).Where(t => !t.Ceiling).ToArray();
        test("Defect 5.1 asymmetric gable faces are 24 sq ft each", lopsided.All(g => g.Quantify(Scale).Net == 24));
        test("Defect 5.1 asymmetric gable above 12 ft: a quarter of the face", Job(lopsided, new JobCosts { HighMode = HighWork.Above, HighRate = 1, HighAbove = 12 }).Calculate().HighArea == 2 * 6);
        // A sloped (profiled) wall from 8 ft to 14 ft over 10 ft: 15 sq ft above 11 ft.
        var sloped = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 14, 1, []) { Tops = [8, 14] };
        test("Defect 5.1 sloped wall area above 11 ft is 7.5 sq ft", HighWork.WallAbove(sloped, Scale, 11) == 7.5m);
        // Several board layers do not multiply the finished surface charged.
        var layered = fresh.Select(g => g with { FaceA = [0, 0] }).ToArray();
        test("Defect 5.1 two board layers do not double the high work area", Job(layered, new JobCosts { HighMode = HighWork.Above, HighRate = .5m, HighAbove = 10 }).Calculate().HighArea == 36);
        // A whole vault: the two planes are ceilings above 10 ft and count whole; the gables add 36.
        var vault = CeilingTools.VaultWithGables(Lid(null), Scale, 0, 6, 3, 12, true);
        var whole = Job(vault, new JobCosts { HighMode = HighWork.Above, HighRate = .5m, HighAbove = 10 }).Calculate();
        test("Defect 5.1 vault planes plus gables above 10 ft", whole.HighArea == vault.Where(t => t.Ceiling).Sum(t => t.Quantify(Scale).Ceiling) + 36 && whole.HighUnchecked == 0);
        // An elevated soffit side (bulkhead drop) based at 11 ft: 1.5 ft drop over 10 ft, all above 10 ft.
        var soffit = new Trace(Guid.NewGuid(), 1, false, [new(0, 0), new(100, 0)], 1.5m, 1, []) { CeilingLevel = 11 };
        test("Defect 5.1 elevated soffit side above 10 ft counts its own 15 sq ft only", HighWork.WallAbove(soffit, Scale, 10) == 15);
            // Gables saved by 0.2.3.2 carry the ceiling's stored height as their base: flagged, never altered.
        var oldFace = CeilingTools.Gables(Lid(null), Scale, 0, 6, 3, 12)[0] with { CeilingLevel = 8, HeightSource = "Manual gable above eave • rise 3 ft" };
        var oldJob = (Documents.Sample(true) with { Terms = new(Tax: 0) }).Calibrate(2, Scale).Add(oldFace);
        test("Defect 5.1 a gable saved by an earlier version is listed for review", Readiness.Open(oldJob).Any(i => i.Kind == Readiness.OldGable && i.Trace == oldFace.Id && i.Message.Contains("8 ft")));
        test("Defect 5.1 listing it does not change the saved face", oldJob.Traces.Single(t => t.Id == oldFace.Id) == oldFace);
        test("Defect 5.1 a gable made by this version is not listed", !Readiness.Issues((Documents.Sample(true) with { Terms = new(Tax: 0) }).Calibrate(2, Scale).Add(CeilingTools.Gables(Lid(null), Scale, 0, 6, 3, 12)[0])).Any(i => i.Kind == Readiness.OldGable));
        test("Defect 5.1 a locked old gable is not listed", !Readiness.Issues(oldJob with { Traces = oldJob.Traces.Select(t => t with { Locked = true }).ToArray() }).Any(i => i.Kind == Readiness.OldGable));
        Rooms53(test);
        Approvals52(test, reject);
    }

    // ── 5.3 Duplicate room names on different sheets of the same storey ──
    static HeightNote Note(string line, int page, string? level) => Vertical.Read(page, line).Single() with { Page = page, Level = level };
    static Trace Room(int page, string name, double x) => new(Guid.NewGuid(), page, true, [new(x, 0), new(x + 120, 0), new(x + 120, 160), new(x, 160)], 0, 1, []) { ScannedRoom = name };
    static Project Units(params Trace[] rooms) => rooms.Aggregate(
        Enumerable.Range(1, rooms.Max(r => r.Page) + 1).Aggregate(new Project { Name = "Units", Drawing = "a", Pages = rooms.Max(r => r.Page) + 1 }, (p, n) => p.Calibrate(n, Scale)), (p, t) => p.Add(t));

    static void Rooms53(Action<string, bool> test)
    {
        string? Level2(int page) => "LEVEL 2";
        var a = Room(1, "SUITE A / BEDROOM 2", 0);
        var b = Room(2, "SUITE B / BEDROOM 2", 0);
        var job = Units(a, b);
        var note = Note("BEDROOM 2 9'-0\" CLG", 3, "LEVEL 2");
        var pa = HeightResolver.Propose(a, job.Traces, [note], Level2);
        var pb = HeightResolver.Propose(b, job.Traces, [note], Level2);
        if (Environment.GetEnvironmentVariable("DEP_REPRO") == "5.3")
            Console.WriteLine($"REPRO 5.3 Suite A: {pa.Status} {pa.Feet}; Suite B: {pb.Status} {pb.Feet}");
        test("Defect 5.3 Suite A Bedroom 2 is not given the unqualified sheet 3 note", pa is { Status: HeightStatus.Ambiguous, Feet: null } && !pa.Applicable);
        test("Defect 5.3 Suite B Bedroom 2 is not given the unqualified sheet 3 note", pb is { Status: HeightStatus.Ambiguous, Feet: null } && !pb.Applicable);
        test("Defect 5.3 the ambiguity names both rooms' count", pa.Explanation.Contains("2 rooms"));
        test("Defect 5.3 apply-all sets neither room", HeightResolver.ProposeAll(job, [note], Level2).All(p => !p.Applicable));
        // A note that names the suite picks exactly that room.
        var named = Note("SUITE A BEDROOM 2 9'-0\" CLG", 3, "LEVEL 2");
        var na = HeightResolver.Propose(a, job.Traces, [named], Level2);
        var nb = HeightResolver.Propose(b, job.Traces, [named], Level2);
        test("Defect 5.3 a note naming Suite A applies to Suite A", na is { Feet: 9 } && na.Applicable);
        test("Defect 5.3 a note naming Suite A never applies to Suite B", !nb.Applicable && nb.Feet == null);
        // The same room drawn on two aligned sheets (floor plan and ceiling plan) is still one room.
        var plan = Room(1, "BEDROOM 2", 0);
        var rcp = Room(2, "BEDROOM 2", 0);
        var aligned = HeightResolver.Propose(plan, Units(plan, rcp).Traces, [note], Level2);
        test("Defect 5.3 one room drawn on two aligned sheets stays one room", aligned is { Feet: 9 } && aligned.Applicable);
        // A different storey never counts.
        var up = Room(2, "BEDROOM 2", 0);
        string? Split(int page) => page == 2 ? "LEVEL 3" : "LEVEL 2";
        test("Defect 5.3 a same-named room on another storey does not make it ambiguous", HeightResolver.Propose(plan, Units(plan, up).Traces, [note], Split).Applicable);
        // Repetitive layouts: one Bedroom 2 per unit, units spread over sheets of the storey.
        foreach (int units in new[] { 2, 10, 50, 100 })
        {
            var rooms = Enumerable.Range(0, units).Select(u => Room(1 + u % 4, $"UNIT {101 + u} / BEDROOM 2", 200 * (u / 4))).ToArray();
            var all = Units(rooms);
            var plain = HeightResolver.ProposeAll(all, [note], Level2);
            test($"Defect 5.3 {units} repeated units: an unqualified Bedroom 2 note sets no room", plain.Count == units && plain.All(p => p.Status == HeightStatus.Ambiguous && !p.Applicable));
            var one = Note($"UNIT {101 + units - 1} BEDROOM 2 9'-0\" CLG", 5, "LEVEL 2");
            var picked = HeightResolver.ProposeAll(all, [one], Level2).Where(p => p.Applicable).ToList();
            test($"Defect 5.3 {units} repeated units: a unit-qualified note sets exactly its own room", picked.Count == 1 && picked[0].Trace == rooms[^1].Id);
        }
    }

    // ── 5.2 An approval is tied to the evidence it was given on ──
    static readonly Pt[] Square = [new(0, 0), new(120, 0), new(120, 160), new(0, 160)];
    internal static (Project Job, Guid Wall, HeightNote Nine, HeightNote Ten) Conflicted()
    {
        var job = (Documents.Sample(true) with { Terms = new(Tax: 0) }).Calibrate(2, Scale);
        var lid = new Trace(Guid.NewGuid(), 2, true, Square, 0, 1, []) { ScannedRoom = "BEDROOM 2", CeilingLevel = 9, HeightSource = "Manual", Locked = true };
        var wall = new Trace(Guid.NewGuid(), 2, false, [new(0, 0), new(120, 0)], 9, 1, []) { ScannedRoom = "BEDROOM 2" };
        job = job.Add(lid).Add(wall);
        var nine = Vertical.Read(2, "WALL HT 9'-0\"").Single() with { Page = 2, At = new Pt(60, 80) };
        var ten = Vertical.Read(2, "WALL HT 10'-0\"").Single() with { Page = 2, At = new Pt(40, 60) };
        return (Mark(job, wall.Id, [nine, ten]), wall.Id, nine, ten);
    }
    // What Auto heights does: proposals for the wall, after the project's correction rules.
    static Project Mark(Project job, Guid wall, HeightNote[] raw)
    {
        var notes = Corrections.Apply(raw, job.Corrections).Notes;
        var chosen = HeightResolver.ProposeAll(job, notes, _ => null).Where(x => x.Trace == wall).ToList();
        return HeightResolver.Apply(HeightResolver.Mark(job, chosen), chosen);
    }
    static Project AcceptAll(Project p, DateTimeOffset when) => Readiness.Open(p).Aggregate(p, (x, i) => Readiness.Accept(x, i, "Checked: " + i.Kind, when));

    static void Approvals52(Action<string, bool> test, Action<string, Action> reject)
    {
        var t0 = DateTimeOffset.UnixEpoch; var t1 = t0.AddDays(1); var t2 = t0.AddDays(2);
        var (job, wall, nine, ten) = Conflicted();
        var conflict = Readiness.Open(job).SingleOrDefault(i => i.Kind == Readiness.HeightConflict);
        test("Defect 5.2 9 ft and 10 ft wall notes make a height conflict", conflict != null && job.Traces.Single(t => t.Id == wall).HeightStatus == HeightStatus.Conflict);
        var evidence = job.Traces.Single(t => t.Id == wall).ConflictEvidence;
        test("Defect 5.2 the conflict records both readings with page and position", evidence is { Items.Length: 2 } && evidence.Items.Select(x => x.Value).Order().SequenceEqual([9m, 10m]) && evidence.Items.All(x => x.Page == 2 && x.At != null));
        var accepted = AcceptAll(job, t0);
        test("Defect 5.2 accepting with a note makes the customer export allowed", Readiness.Open(accepted).Length == 0);
        var basis = accepted.Accepted.Single(a => a.Key == conflict!.Key).Basis ?? [];
        test("Defect 5.2 the acceptance records drawing, scale, geometry, readings, interpretation and status",
            basis.Any(x => x.StartsWith("Drawing: Practice.pdf")) && basis.Any(x => x.StartsWith("Scale p2: 10 ft")) && basis.Any(x => x.StartsWith("Geometry: p2 wall"))
            && basis.Count(x => x.StartsWith("Reading: p2 at (")) == 2 && basis.Any(x => x.Contains("= 10 ft")) && basis.Any(x => x.StartsWith("Interpretation:")) && basis.Any(x => x.Contains("status " + HeightStatus.Conflict)));
        test("Defect 5.2 the acceptance is in the history", accepted.AcceptanceHistory.Count(e => e.Event == AcceptanceEvent.Accepted) == accepted.Accepted.Length);

        // The reported failure: a correction changes the 10 ft reading to 12 ft.
        var rule = new Correction(Corrections.Value, ten.Line, 2, ten.At, 12, null, "Detail 4/A301 shows 12 ft", t1);
        var corrected = accepted with { Corrections = [rule] };
        if (Environment.GetEnvironmentVariable("DEP_REPRO") == "5.2")
            Console.WriteLine($"REPRO 5.2 after the 10 -> 12 correction, customer export open items: {Readiness.Open(corrected).Length}; old approval still accepted: {Readiness.IsAccepted(corrected, Readiness.Issues(corrected).First(i => i.Key == conflict!.Key))}");
        test("Defect 5.2 adding the correction makes the old approval lapse", Readiness.Open(corrected).Any(i => i.Key == conflict!.Key));
        reject("Defect 5.2 customer export refused after the correction", () => Readiness.RequireCustomerReady(corrected));
        test("Defect 5.2 only the affected approval lapses", Readiness.Lapsed(corrected).Select(a => a.Key).SequenceEqual([conflict!.Key]) && Readiness.Open(corrected).Length == 1);
        var expired = Readiness.Expire(corrected, t2);
        var gone = expired.AcceptanceHistory.SingleOrDefault(e => e.Event == AcceptanceEvent.Expired);
        test("Defect 5.2 the expired approval moves to the history with the reason", gone != null && gone.Key == conflict.Key && gone.Note == "Checked: " + Readiness.HeightConflict
            && gone.Reason.Contains("now: Correction rule: " + Corrections.Value) && gone.Reason.Contains("12 ft") && gone.Recorded == t2 && expired.Accepted.All(a => a.Key != conflict.Key)
            && expired.Accepted.Length == accepted.Accepted.Length - 1);
        test("Defect 5.2 expiring again changes nothing", Readiness.Expire(expired, t2.AddDays(1)) == expired);

        // Re-running Auto heights with the correction: 9 ft against 12 ft, a new conflict with new evidence.
        var rerun = Mark(corrected, wall, [nine, ten]);
        var w = rerun.Traces.Single(t => t.Id == wall);
        test("Defect 5.2 re-read conflict records the corrected value and why", w.HeightStatus == HeightStatus.Conflict && w.ConflictEvidence?.Items.Any(x => x.Value == 12 && x.Corrected != null) == true && w.ConflictEvidence.Items.Any(x => x.Value == 9));
        test("Defect 5.2 the re-read conflict is open again", Readiness.Open(rerun).Any(i => i.Key == conflict.Key));
        var why = Readiness.Expire(rerun, t2).AcceptanceHistory.FirstOrDefault(e => e.Event == AcceptanceEvent.Expired)?.Reason ?? "";
        test("Defect 5.2 the reason shows the old and new readings", why.Contains("was: Reading: p2") && why.Contains("= 10 ft") && why.Contains("now: Reading: p2") && why.Contains("= 12 ft"));
        var reopened = Readiness.Expire(rerun, t2);
        var again = Readiness.Open(reopened).Aggregate(reopened, (x, i) => Readiness.Accept(x, i, "12 ft confirmed by architect", t2));
        test("Defect 5.2 a new acceptance of the corrected conflict clears it", Readiness.Open(again).Length == 0 && Readiness.Open(reopened).Length == 1 && again.AcceptanceHistory.Count(e => e.Key == conflict.Key) == 3);

        // Unaffected approvals survive: a correction for another reading, and re-reading identical evidence.
        var other = accepted with { Corrections = [rule with { Line = "WALL HT 14'-0\"", At = new Pt(500, 500) }] };
        test("Defect 5.2 a correction for an unrelated reading does not touch the approval", Readiness.Open(other).Length == 0 && Readiness.Lapsed(other).Length == 0);
        test("Defect 5.2 re-reading the same drawing with no change keeps the approval", Readiness.Open(Mark(accepted, wall, [ten, nine])).Length == 0);
        // Other evidence the approval rests on.
        test("Defect 5.2 a different drawing file (checksum) makes it lapse", Readiness.Open(accepted with { DrawingSha = "AB" + new string('0', 62) }).Any(i => i.Key == conflict.Key));
        test("Defect 5.2 a scale change makes it lapse", Readiness.Open(accepted.Calibrate(2, new(new(0, 0), new(100, 0), 12))).Any(i => i.Key == conflict.Key));
        test("Defect 5.2 a moved wall makes it lapse", Readiness.Open(accepted with { Traces = accepted.Traces.Select(t => t.Id == wall ? t with { Points = [new(0, 0), new(120, 1)] } : t).ToArray() }).Any(i => i.Key == conflict.Key));
        test("Defect 5.2 removing the rule again restores nothing silently: the record of expiry stays", Readiness.Expire(corrected, t2) with { Corrections = [] } is var back && back.AcceptanceHistory.Any(e => e.Event == AcceptanceEvent.Expired) && Readiness.Open(back).Any(i => i.Key == conflict.Key));

        // Approvals made by 0.2.3.2: no readings recorded with the conflict, no basis on the acceptance.
        var legacy = accepted with
        {
            Traces = accepted.Traces.Select(t => t with { ConflictEvidence = null }).ToArray(), AcceptanceHistory = [],
            Accepted = accepted.Accepted.Select(a => new Acceptance(a.Key, a.Fingerprint, a.Note, a.Recorded)).ToArray()
        };
        legacy = legacy with { Accepted = Readiness.Issues(legacy).Where(i => i.CanAccept).Select(i => new Acceptance(i.Key, i.Fingerprint, "old", t0)).ToArray() };
        test("Defect 5.2 a 0.2.3.2 approval with no correction since still holds", Readiness.Open(legacy).Length == 0);
        test("Defect 5.2 a 0.2.3.2 approval holds with a rule recorded before it", Readiness.Open(legacy with { Corrections = [rule with { Recorded = t0.AddHours(-1) }] }).Length == 0);
        var legacyLapsed = legacy with { Corrections = [rule] };
        test("Defect 5.2 a 0.2.3.2 approval lapses once any rule is recorded after it", Readiness.Open(legacyLapsed).Select(i => i.Key).SequenceEqual([conflict.Key]));
        test("Defect 5.2 a 0.2.3.2 approval's expiry says details were not recorded", Readiness.Expire(legacyLapsed, t2).AcceptanceHistory.FirstOrDefault(e => e.Event == AcceptanceEvent.Expired)?.Reason.Contains("earlier version") == true);
        // Saved and reopened, everything above stays as it was.
        var round = System.Text.Json.JsonSerializer.Deserialize<Project>(System.Text.Json.JsonSerializer.Serialize(expired))!;
        test("Defect 5.2 evidence, basis and history survive saving", round.AcceptanceHistory.SequenceEqual(expired.AcceptanceHistory)
            && round.Accepted.Zip(expired.Accepted).All(x => x.First.Basis!.SequenceEqual(x.Second.Basis!)) && round.Traces.Single(t => t.Id == wall).ConflictEvidence == expired.Traces.Single(t => t.Id == wall).ConflictEvidence
            && Readiness.Open(round).Select(i => i.Key + i.Fingerprint).SequenceEqual(Readiness.Open(expired).Select(i => i.Key + i.Fingerprint)));
        test("Defect 5.2 the worked example keeps 451 sq ft, 16 sheets, $383.35", Documents.Sample(true).Calculate() is { Area.Installed: 451, Sheets: 16, Subtotal: 383.35m });
    }
}
