using System.Security.Cryptography;
using Drywall;
using Microsoft.Data.Sqlite;

// 0.2.3.2: defect 5.3 (pre-export validation), defect 5.4 (ceiling types on the
// estimate) and the version 2 database upgrade.
static class ExportChecks
{
    static readonly Calibration Scale = ReliabilityChecks.Scale;
    static Project Job(params Trace[] traces) => new()
    {
        Name = "Export", Company = "Example Drywall", Customer = "Sample customer", Drawing = "job.pdf", Pages = 1,
        Scales = new() { [1] = Scale }, Terms = new(Tax: 0), Traces = traces
    };
    static async Task<int> Hits(string pdf, string text)
    {
        using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(pdf); f.CopyTo(s); });
        return (await doc.Search(text, CancellationToken.None)).Count;
    }
    static async Task<int> PageCount(string pdf)
    {
        using var doc = await Blueprint.Open(s => { using var f = File.OpenRead(pdf); f.CopyTo(s); });
        return doc.Count;
    }
    internal static object? Raw(string db, string sql)
    {
        using var c = new SqliteConnection("Data Source=" + db + ";Pooling=False;Mode=ReadOnly");
        c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = sql; return cmd.ExecuteScalar();
    }
    internal static void Write(string db, string sql)
    {
        using var c = new SqliteConnection("Data Source=" + db + ";Pooling=False");
        c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = sql; cmd.ExecuteNonQuery();
    }
    internal static string Rows(string db)
    {
        using var c = new SqliteConnection("Data Source=" + db + ";Pooling=False;Mode=ReadOnly");
        c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "SELECT id||name||customer||modified||data FROM projects ORDER BY id";
        using var rd = cmd.ExecuteReader(); var all = new System.Text.StringBuilder();
        while (rd.Read()) all.Append(rd.GetString(0)).Append('\n');
        return all.ToString();
    }

    public static async Task Run(Action<string, bool> test, Action<string, Action> reject, string folder)
    {
        string Pdf(string name) => Path.Combine(folder, name + "-" + Guid.NewGuid().ToString("N")[..8] + ".pdf");
        bool Has(Project p, string kind) => Readiness.Open(p).Any(i => i.Kind == kind);

        // ── 5.3 The reported case: a conflict was detected, yet a customer estimate went out at the old 8 ft. ──
        var wall = new Trace(Guid.NewGuid(), 1, false, [new(200, 150), new(680, 150), new(680, 510), new(200, 510), new(200, 150)], 8, 1, []);
        HeightNote Note(decimal feet, double x) => new(1, "Wall", feet, $"WALL HT {feet}'-0\"", "A-1") { At = new Pt(x, 300) };
        var clash = HeightResolver.Propose(wall, [wall], [Note(9, 300), Note(10, 500)], _ => null);
        var conflicted = HeightResolver.Mark(Job(wall), [clash]);
        var stuck = conflicted.Traces[0];
        test("5.3 wall conflict recorded and old 8 ft height kept", clash.Status == HeightStatus.Conflict && stuck.HeightStatus == HeightStatus.Conflict && stuck.Height == 8);
        test("5.3 readiness lists the height conflict", Has(conflicted, Readiness.HeightConflict));
        var blocked = Pdf("blocked");
        reject("5.3 customer estimate refused with an unresolved height conflict", () => Documents.Export(conflicted, blocked));
        test("5.3 refused export writes no file", !File.Exists(blocked));
        reject("5.3 quotation or contract revision refused with an unresolved conflict", () => Readiness.RequireCustomerReady(conflicted));
        var inside = Pdf("internal");
        Documents.Export(conflicted, inside, ExportPurpose.Internal);
        test("5.3 internal preliminary allowed and marked not for customer", await Hits(inside, "NOT FOR CUSTOMER") >= 2 && await Hits(inside, "Internal preliminary") >= 1);
        test("5.3 internal preliminary lists the open conflict", await Hits(inside, "Height conflict") == 1 && await PageCount(inside) == 2);

        // The 5.1 slope conflict takes the same path.
        var room = ReliabilityChecks.Room();
        var slopeNotes = new List<HeightNote> { new(1, "Slope", 0, "SLOPED CLG 4/12", "A-1") { Rise = 4, At = new Pt(300, 340) }, new(1, "Slope", 0, "SLOPED CLG 8/12", "A-1") { Rise = 8, At = new Pt(300, 380) } };
        var slope = HeightResolver.Propose(room, [room], slopeNotes, _ => null);
        var sloped = HeightResolver.Mark(Job(room), [slope]);
        test("5.3 conflicting slopes block a customer estimate", slope.Status == HeightStatus.Conflict && Has(sloped, Readiness.HeightConflict));
        reject("5.3 customer export refused for conflicting slopes", () => Documents.Export(sloped, Pdf("slope")));

        // Every height status that is not confirmed is listed.
        Project With(string? status, string? source = "Medium • Direct • p1 CLG", bool locked = false) =>
            Job(wall with { HeightStatus = status, HeightSource = source, Locked = locked });
        test("5.3 ambiguous room listed", Has(With(HeightStatus.Ambiguous), Readiness.Ambiguous));
        test("5.3 missing height listed", Has(With(HeightStatus.Missing), Readiness.MissingHeight));
        test("5.3 unconfirmed automatic height listed as unverified", Has(With(HeightStatus.Medium), Readiness.Unverified) && Has(With(HeightStatus.High), Readiness.Unverified));
        test("5.3 pre-0.2.3.1 automatic height without status listed as unverified", Has(With(null, "Direct • p1 CLG HT 9'-0\""), Readiness.Unverified));
        test("5.3 confirmed and locked height is ready", Readiness.Open(With(HeightStatus.Confirmed, locked: true)).Length == 0);
        test("5.3 manual height is ready", Readiness.Open(With(null, "Manual")).Length == 0);
        test("5.3 locked conflict is ready (contractor confirmed the value)", Readiness.Open(With(HeightStatus.Conflict, locked: true)).Length == 0);

        // Documented acceptance: stored with a note and tied to what it covered.
        var issue = Readiness.Open(conflicted).Single();
        reject("5.3 acceptance needs a written reason", () => Readiness.Accept(conflicted, issue, "  ", DateTimeOffset.UnixEpoch));
        var accepted = Readiness.Accept(conflicted, issue, "Site measured 8 ft on 12 Dec", DateTimeOffset.UnixEpoch);
        test("5.3 acceptance clears the item and records the note", Readiness.Open(accepted).Length == 0 && accepted.Accepted.Single() is { Note: "Site measured 8 ft on 12 Dec" } a && a.Key == issue.Key);
        var allowed = Pdf("accepted");
        Documents.Export(accepted, allowed);
        test("5.3 customer estimate allowed after documented acceptance", File.Exists(allowed) && await Hits(allowed, "NOT FOR CUSTOMER") == 0 && await PageCount(allowed) == 1);
        var raised = accepted with { Traces = [accepted.Traces[0] with { Height = 9 }] };
        test("5.3 acceptance lapses when the measurement changes", Has(raised, Readiness.HeightConflict) && Readiness.Lapsed(raised).Length == 1);
        var rescaled = accepted.Calibrate(1, Scale with { Feet = 16.5m });
        test("5.3 acceptance lapses when the page scale changes", Has(rescaled, Readiness.HeightConflict));
        test("5.3 acceptance lapses when the drawing changes", Has(accepted with { Drawing = "job-rev2.pdf" }, Readiness.HeightConflict));
        test("5.3 reviewing the measurement does not undo the acceptance", Readiness.Open(accepted with { Traces = [accepted.Traces[0] with { Reviewed = true }] }).Length == 0);
        var fixedUp = accepted with { Traces = [accepted.Traces[0] with { Height = 9, Locked = true, HeightStatus = HeightStatus.Confirmed }] };
        test("5.3 resolving the conflict clears it; the old acceptance is reported as lapsed", Readiness.Open(fixedUp).Length == 0 && Readiness.Lapsed(fixedUp).Length == 1);
        reject("5.3 an acceptance for a changed item is refused", () => Readiness.Accept(raised, issue, "old view", DateTimeOffset.UnixEpoch));
        var noTax = conflicted with { Terms = new() };
        var pricing = Readiness.Open(noTax).Single(i => i.Kind == Readiness.Pricing);
        reject("5.3 missing pricing cannot be accepted", () => Readiness.Accept(noTax, pricing, "later", DateTimeOffset.UnixEpoch));
        test("5.3 missing names listed as must-fix", Readiness.Open(Job(wall) with { Customer = "" }).Single().CanAccept == false);

        // Other items the brief lists.
        var ceiling = room with { Id = Guid.NewGuid() };
        var shifted = ceiling with { Id = Guid.NewGuid(), Points = ceiling.Points.Select(p => new Pt(p.X + 30, p.Y)).ToArray() };
        test("5.3 overlapping duplicate ceilings listed", Readiness.Open(Job(ceiling, shifted)).Count(i => i.Kind == Readiness.Duplicate) == 2);
        test("5.3 assembly reference missing on some surfaces listed", Has(Job(wall, ceiling with { AssemblyReference = "C1 / A-501" }), Readiness.Assembly));
        test("5.3 no assembly references at all is not flagged", !Has(Job(wall, ceiling), Readiness.Assembly));
        var finding = new OpeningFinding(1, new(300, 150), new(300, 140), 1, "Door", "D1", null, 3, 7, 0, true, false, "Schedule A-1");
        var loose = Job(wall) with { Findings = [finding] };
        test("5.3 scanned opening not placed is listed", Has(loose, Readiness.Openings));
        var placed = loose with { Traces = [wall with { Openings = [new(3, 7, 1) { Segment = 0, Offset = 1, Source = new(1, new(300, 150), "Strong", "Schedule A-1", 3, "D1") }] }] };
        test("5.3 placed opening is not listed", !Has(placed, Readiness.Openings));
        var two = Job(wall, room with { Page = 2 }) with { Pages = 2, Scales = new() { [1] = Scale, [2] = Scale with { Feet = 32 } } };
        test("5.3 different scales on measured pages listed", Has(two, Readiness.Scales));
        test("5.3 same scales not listed", !Has(two with { Scales = new() { [1] = Scale, [2] = Scale } }, Readiness.Scales));
        test("5.3 pages with no measurements listed", Readiness.Open(Job(wall) with { Pages = 5 }).Single(i => i.Kind == Readiness.Unmeasured).Message.Contains("pages 2–5"));
        var high = Job(room) with { Extras = new() { HighAbove = 10 } };
        test("5.3 ceilings the high work check cannot judge are listed", Has(high, Readiness.HighWork));
        var mixed = Job(wall, ceiling with { AssemblyReference = "C1" }, shifted) with { Pages = 3, Findings = [finding] };
        var keys = Readiness.Issues(mixed).Select(i => i.Key + i.Fingerprint).Order().ToArray();
        var rng = new Random(5320); bool sameIssues = true;
        for (int i = 0; i < 8; i++)
            sameIssues &= Readiness.Issues(mixed with { Traces = mixed.Traces.OrderBy(_ => rng.Next()).ToArray() }).Select(x => x.Key + x.Fingerprint).Order().SequenceEqual(keys);
        test("5.3 readiness items identical in any measurement order", sameIssues && keys.Length >= 5);

        // The worked example is ready as it stands and keeps its numbers.
        var worked = Documents.Sample(true) with { Terms = new(Tax: 0) };
        var we = worked.Calculate();
        test("5.3 worked example has no readiness items", Readiness.Issues(worked).Length == 0);
        test("Worked example still 451 sq ft, 16 sheets, $383.35", we.Area.Installed == 451 && we.Sheets == 16 && we.Subtotal == 383.35m);

        // ── 5.4 Ceiling types on the estimate ──
        test("5.4 worked example splits into walls 331 and flat ceilings 120",
            we.Surfaces.SequenceEqual([new SurfaceArea(SurfaceKind.Walls, 331), new SurfaceArea(SurfaceKind.Flat, 120)]));
        var slopeOnly = Job(room with { RisePer12 = 4, CeilingLevel = 9, Locked = true, HeightStatus = HeightStatus.Confirmed });
        var se = slopeOnly.Calculate();
        test("5.4 a 4/12 ceiling is reported as sloped, not flat", se.Surfaces.Single().Kind == SurfaceKind.Sloped && Math.Round(se.Surfaces.Single().Area, 2) == 202.39m);
        var slopePdf = Pdf("sloped");
        Documents.Export(slopeOnly, slopePdf);
        test("5.4 exported estimate says Sloped ceilings and never Flat ceilings", await Hits(slopePdf, "Sloped ceilings") == 1 && await Hits(slopePdf, "Flat ceilings") == 0);
        var lid = room with { Id = Guid.NewGuid() };
        var vault = CeilingTools.Vault(lid, Scale, 0, 8, 4, 8);
        var gables = CeilingTools.Gables(lid, Scale, 0, 8, 4, 8);
        var flatLid = room with { Id = Guid.NewGuid(), Points = room.Points.Select(p => new Pt(p.X, p.Y + 400)).ToArray() };
        var drop = CeilingTools.Drop(flatLid, 0, 1.5m);
        var cathedral = room with { Id = Guid.NewGuid(), Points = room.Points.Select(p => new Pt(p.X, p.Y + 800)).ToArray(), RisePer12 = 6, Surface = SurfaceKind.Cathedral };
        var soffit = room with { Id = Guid.NewGuid(), Points = [new(100, 1400), new(160, 1400), new(160, 1430), new(100, 1430)], Surface = SurfaceKind.Soffit };
        var bulkLid = room with { Id = Guid.NewGuid(), Points = [new(300, 1400), new(360, 1400), new(360, 1430), new(300, 1430)], Surface = SurfaceKind.Bulkhead };
        var farWall = wall with { Id = Guid.NewGuid(), Points = wall.Points.Select(p => new Pt(p.X, p.Y + 1000)).ToArray() };
        var all = Job([farWall, .. vault, .. gables, flatLid, drop, cathedral, soffit, bulkLid]);
        var ae = all.Calculate();
        string[] kinds = ae.Surfaces.Select(x => x.Kind).ToArray();
        test("5.4 vault tool planes reported as vaulted", kinds.Contains(SurfaceKind.Vaulted) && ae.Surfaces.Single(x => x.Kind == SurfaceKind.Vaulted).Area == vault.Sum(v => v.Quantify(Scale).Ceiling));
        test("5.4 gable faces reported as gable-end walls", ae.Surfaces.Single(x => x.Kind == SurfaceKind.Gable).Area == gables.Sum(g => g.Quantify(Scale).Net));
        test("5.4 bulkhead sides reported as vertical transitions", ae.Surfaces.Single(x => x.Kind == SurfaceKind.BulkheadSide).Area == drop.Quantify(Scale).Net);
        test("5.4 contractor-chosen cathedral, soffit and bulkhead underside kept apart",
            kinds.Contains(SurfaceKind.Cathedral) && kinds.Contains(SurfaceKind.Soffit) && kinds.Contains(SurfaceKind.Bulkhead) && kinds.Contains(SurfaceKind.Flat));
        test("5.4 surface subtotals add up exactly to the installed total", ae.Surfaces.Sum(x => x.Area) == ae.Area.Installed && kinds.Length == 8 && !kinds.Contains(SurfaceKind.Sloped));
        test("5.4 wall kinds add up to net walls and ceiling kinds to ceilings",
            ae.Surfaces.Where(x => SurfaceKind.WallKinds.Contains(x.Kind) && x.Kind != SurfaceKind.Specialty).Sum(x => x.Area) == ae.Area.Net);
        bool reconciles = true;
        for (int i = 0; i < 6; i++)
        {
            var e = (all with { Traces = all.Traces.OrderBy(_ => rng.Next()).ToArray() }).Calculate();
            reconciles &= e.Surfaces.SequenceEqual(ae.Surfaces) && e.Area == ae.Area;
        }
        test("5.4 split identical in any measurement order", reconciles);
        reject("5.4 a wall cannot be typed as a soffit", () => Job(wall with { Surface = SurfaceKind.Soffit }).Calculate());
        reject("5.4 an unknown surface type is refused", () => Job(room with { Surface = "Flat-ish" }).Calculate());
        var many = Pdf("many");
        Documents.Export(all with { Traces = all.Traces.Select(t => t with { Locked = true }).ToArray() }, many);
        test("5.4 more than four surface types get a breakdown page", await PageCount(many) == 2 && await Hits(many, "Cathedral ceilings") == 1 && await Hits(many, "Flat ceilings") == 1);
        var revision = Revision.Create(slopeOnly with { Address = "1 Main St" }, "Quotation", "Scope", "April", "Due", "Terms", "Review", 0);
        test("5.4 quotation revision lists sloped ceilings by type", revision.Html.Contains("Sloped ceilings: 202.39 sq ft") && !revision.Html.Contains("Flat ceilings"));
        var round = System.Text.Json.JsonSerializer.Deserialize<Project>(System.Text.Json.JsonSerializer.Serialize(all with { Accepted = accepted.Accepted }))!;
        test("5.4 surface types and acceptances survive saving", round.Calculate() == ae && round.Accepted.SequenceEqual(accepted.Accepted) && round.Traces.Count(t => t.Surface != null) == 3);

        // ── Database version 2: a real 0.2.0 database upgrades with its projects intact ──
        var fixture = Path.Combine(AppContext.BaseDirectory, "Projects-0.2.0.db");
        test("fixture is a 0.2.0 database (version 1, 3 projects)", (long)Raw(fixture, "PRAGMA user_version")! == 1 && (long)Raw(fixture, "SELECT count(*) FROM projects")! == 3);
        var originalRows = Rows(fixture);
        Guid fullId = Guid.Parse("11111111-1111-1111-1111-111111111111"), plainId = Guid.Parse("22222222-2222-2222-2222-222222222222"), bareId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var dir = Path.Combine(folder, "upgrade-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        var db = Path.Combine(dir, "projects.db"); File.Copy(fixture, db);
        var up = new Store(db);
        test("0.2.0 database upgraded from version 1 to 3", up.UpgradedFrom == 1 && (long)Raw(db, "PRAGMA user_version")! == Store.Version && Store.Version == 3);
        test("untouched version 1 copy kept before upgrading", up.UpgradeCopy != null && File.Exists(up.UpgradeCopy) && (long)Raw(up.UpgradeCopy, "PRAGMA user_version")! == 1 && Rows(up.UpgradeCopy) == originalRows);
        test("upgrade leaves every project row unchanged", Rows(db) == originalRows);
        test("all three 0.2.0 projects listed", up.List().Select(x => x.Id).Order().SequenceEqual(new[] { fullId, plainId, bareId }.Order()));
        var plain = up.Load(plainId).Calculate();
        test("upgraded 0.2.0 worked example: 451 sq ft, 16 sheets, $383.35", plain.Area.Installed == 451 && plain.Sheets == 16 && plain.Subtotal == 383.35m && plain.Total == 383.35m);
        var full = up.Load(fullId); var fq = full.Calculate();
        test("upgraded 0.2.0 richer project: 3 traces, 563.5 sq ft, 20 sheets", full.Traces.Length == 3 && fq.Area.Installed == 563.5m && fq.Sheets == 20);
        var bare = up.Load(bareId);
        test("upgraded 0.2.0 project without drawing keeps its details", bare.Customer == "Client Ltd" && bare.Contact == "555-0100" && bare.Address == "1 Main St" && bare.Pages == 0);
        using (var copy = new MemoryStream())
        {
            up.Extract(fullId, copy);
            test("upgraded 0.2.0 drawing passes its checksum", copy.Length == 36351 && Convert.ToHexString(SHA256.HashData(copy.ToArray())) == "DFFE79728C43FC38104908987FB55478B0A67E1273457F3CD8CC9CBB4204F779");
        }
        test("upgraded 0.2.0 projects have no acceptances and no typed surfaces", full.Accepted.Length == 0 && full.Traces.All(t => t.Surface == null));
        var again = new Store(db);
        test("second open does not upgrade or copy again", again.UpgradedFrom == 0 && again.UpgradeCopy == null && Directory.GetFiles(dir, "projects.db.before-*").Length == 1);
        var withDecision = full with { Accepted = [new("unmeasured", "ABC", "Elevations only", DateTimeOffset.UnixEpoch)], Traces = [full.Traces[0] with { Surface = full.Traces[0].Ceiling ? SurfaceKind.Soffit : SurfaceKind.Specialty }, .. full.Traces.Skip(1)] };
        again.Save(withDecision);
        var reread = new Store(db).Load(fullId);
        test("acceptances and surface types save and reopen", reread.Accepted.Single().Note == "Elevations only" && reread.Traces[0].Surface != null && reread.Calculate().Area == fq.Area);
        test("upgraded 0.2.0 projects have no correction rules", full.Corrections.Length == 0 && up.Load(plainId).Corrections.Length == 0 && bare.Corrections.Length == 0);
        test("upgraded 0.2.0 traces carry no height evidence", full.Traces.All(t => t.HeightEvidence == null && t.Evidence().Length == 0));
        // P6 evidence: an applied automatic height records file, page, position, reading and status, and survives saving.
        var evTrace = full.Traces.First();
        var mid = new Pt(evTrace.Points.Average(p => p.X), evTrace.Points.Average(p => p.Y));
        var evNote = Vertical.Read(evTrace.Page, [new TextPiece(evTrace.Ceiling ? "CLG HT 9'-0\"" : "WALL HT 9'-0\"", mid, 2)], "PLAN").Single() with { Method = OcrText.Method };
        var applied = HeightResolver.Apply(full, HeightResolver.ProposeAll(full, [evNote], _ => null).Where(x => x.Trace == evTrace.Id));
        var ev = applied.Traces.Single(t => t.Id == evTrace.Id).Evidence();
        test("applied height records file, page, position, reading and status", ev.Length == 1 && ev[0].File == full.Drawing && ev[0].Page == evTrace.Page && ev[0].At == mid
            && ev[0].Reading == OcrText.Method && ev[0].Status == HeightStatus.Low && ev[0].Value == 9m && ev[0].Line == evNote.Line);
        again.Save(applied);
        var evBack = new Store(db).Load(fullId).Traces.Single(t => t.Id == evTrace.Id);
        test("height evidence saves and reopens", evBack.Evidence().SequenceEqual(ev) && evBack.HeightEvidence == applied.Traces.Single(t => t.Id == evTrace.Id).HeightEvidence);
        test("a later manual edit stops old evidence applying", (evBack with { HeightSource = "Manual" }).Evidence().Length == 0);
        test("fixture file itself never modified", Rows(fixture) == originalRows && (long)Raw(fixture, "PRAGMA user_version")! == 1);

        var broken = Path.Combine(dir, "broken.db"); File.Copy(fixture, broken);
        Write(broken, "UPDATE projects SET data='{}' WHERE id='11111111-1111-1111-1111-111111111111'");
        var brokenRows = Rows(broken);
        reject("upgrade refuses a database with an unreadable project", () => new Store(broken));
        test("failed upgrade leaves the database at version 1 with rows identical", (long)Raw(broken, "PRAGMA user_version")! == 1 && Rows(broken) == brokenRows);

        var newer = Path.Combine(dir, "newer.db"); File.Copy(db, newer);
        Write(newer, "PRAGMA user_version=99");
        var newerRows = Rows(newer);
        reject("database from a newer version refused", () => new Store(newer));
        test("newer database left untouched", (long)Raw(newer, "PRAGMA user_version")! == 99 && Rows(newer) == newerRows);

        var target = Path.Combine(dir, "restored.db");
        var current = new Store(target);
        current.Save(new Project { Name = "Before restore" });
        var oldBackup = Path.Combine(dir, "from-0.2.0.depbackup"); File.Copy(fixture, oldBackup);
        Store.Restore(oldBackup, target);
        var restored = new Store(target);
        test("restoring a 0.2.0 backup upgrades it on the way in", restored.List().Count == 3 && restored.UpgradedFrom == 0 && (long)Raw(target, "PRAGMA user_version")! == 3
            && restored.Load(plainId).Calculate().Area.Installed == 451);
        test("restore leaves the 0.2.0 backup unchanged and no stray copies", Rows(oldBackup) == originalRows && !Directory.GetFiles(dir, "*.new*").Any());
        reject("restoring a backup from a newer version refused", () => Store.Restore(newer, target));

        // ── Database version 3: a real database saved by the published 0.2.3.2 code (version 2) ──
        var v2 = Path.Combine(AppContext.BaseDirectory, "Projects-0.2.3.2.db");
        Guid workedId = Guid.Parse("44444444-4444-4444-4444-444444444444"), clashId = Guid.Parse("77777777-7777-7777-7777-777777777777");
        test("fixture is a 0.2.3.2 database (version 2, 2 projects)", (long)Raw(v2, "PRAGMA user_version")! == 2 && (long)Raw(v2, "SELECT count(*) FROM projects")! == 2);
        var v2Rows = Rows(v2);
        var v2db = Path.Combine(dir, "from-0232.db"); File.Copy(v2, v2db);
        var up3 = new Store(v2db);
        test("0.2.3.2 database upgraded from version 2 to 3", up3.UpgradedFrom == 2 && (long)Raw(v2db, "PRAGMA user_version")! == 3);
        test("untouched version 2 copy kept before upgrading", up3.UpgradeCopy != null && (long)Raw(up3.UpgradeCopy, "PRAGMA user_version")! == 2 && Rows(up3.UpgradeCopy) == v2Rows);
        test("version 3 upgrade leaves every project row unchanged", Rows(v2db) == v2Rows);
        var w3 = up3.Load(workedId).Calculate();
        test("upgraded 0.2.3.2 worked example: 451 sq ft, 16 sheets, $383.35", w3.Area.Installed == 451 && w3.Sheets == 16 && w3.Subtotal == 383.35m);
        var clash3 = up3.Load(clashId);
        test("upgraded 0.2.3.2 project keeps its acceptance, correction and surface type", clash3.Accepted.Length == 1 && clash3.Accepted[0].Note == "Checked on site" && clash3.Accepted[0].Basis == null
            && clash3.Corrections.Length == 1 && clash3.Traces.Any(t => t.Surface == SurfaceKind.Soffit) && clash3.AcceptanceHistory.Length == 0);
        test("a 0.2.3.2 acceptance still holds after the upgrade", Readiness.Open(clash3).All(i => i.Kind != Readiness.HeightConflict) && Readiness.Lapsed(clash3).Length == 0);
        using (var copy = new MemoryStream()) { up3.Extract(clashId, copy); test("upgraded 0.2.3.2 drawing passes its checksum", copy.Length > 0); }
        var hist = Readiness.Expire(clash3 with { Corrections = [.. clash3.Corrections, new Correction(Corrections.Ignore, "WALL HT 10'-0\"", null, null, null, null, "Wrong sheet", DateTimeOffset.UnixEpoch.AddDays(3))] }, DateTimeOffset.UnixEpoch.AddDays(4));
        new Store(v2db).Save(hist);
        var hist3 = new Store(v2db).Load(clashId);
        test("acceptance history saves and reopens in version 3", hist3.AcceptanceHistory.SequenceEqual(hist.AcceptanceHistory) && hist3.AcceptanceHistory.Length == 1 && hist3.AcceptanceHistory[0].Event == AcceptanceEvent.Expired && hist3.Accepted.Length == 0);
        var bad3 = Path.Combine(dir, "bad-0232.db"); File.Copy(v2, bad3);
        Write(bad3, "UPDATE projects SET data='{}' WHERE id='77777777-7777-7777-7777-777777777777'");
        var bad3Rows = Rows(bad3);
        reject("version 3 upgrade refuses a database with an unreadable project", () => new Store(bad3));
        test("failed version 3 upgrade leaves the database at version 2 with rows identical", (long)Raw(bad3, "PRAGMA user_version")! == 2 && Rows(bad3) == bad3Rows);
        test("0.2.3.2 fixture file itself never modified", Rows(v2) == v2Rows && (long)Raw(v2, "PRAGMA user_version")! == 2);

        // ── Project files of the test builds 0.2.1 and 0.4.0 (11 December 2026), written by the real test builds ──
        // Every expected figure was calculated by the 0.4.0 test build itself when it wrote the file.
        static Guid Test(int n) => Guid.Parse($"{n:00000000}-0000-4000-8000-000000000000");
        static string Whole(string file) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
        bool Sheet(Store store, Guid job) { using var pdf = new MemoryStream(); store.Extract(job, pdf); return pdf.Length == 36351; }
        var made = Path.Combine(AppContext.BaseDirectory, "Projects-0.4.0-test.db"); var madeWas = Whole(made); var madeRows = Rows(made);
        var t4 = Path.Combine(dir, "from-040.db"); File.Copy(made, t4);
        var from4 = new Store(t4); var jobs4 = from4.List();
        test("0.4.0 test file: five jobs with several PDFs, in the other layout", (long)Raw(made, "SELECT count(*) FROM projects")! == 5 && (long)Raw(made, "SELECT count(*) FROM drawings")! == 6 && (long)Raw(made, "PRAGMA user_version")! == Store.Version);
        test("0.4.0 test file: an untouched copy is kept first", from4.UpgradeCopy != null && Rows(from4.UpgradeCopy) == madeRows && (long)Raw(from4.UpgradeCopy, "SELECT count(*) FROM drawings")! == 6);
        var room4 = from4.Load(Test(1)); var r4 = room4.Calculate();
        test("0.4.0 test file: worked example 451 sq ft, 16 sheets, $383.35", r4.Area.Installed == 451 && r4.Sheets == 16 && r4.Subtotal == 383.35m && room4.Drawing == "Practice.pdf" && Sheet(from4, Test(1)));
        var house4 = from4.Load(Test(2)); var h4 = house4.Calculate();
        test("0.4.0 test file: a metric job on a revised PDF keeps its areas, sheets and prices", Math.Round(h4.Area.Net, 6) == 477.76378m && h4.Area.Ceiling == 1244.16m && h4.Sheets == 41 && h4.Subtotal == 1960.16m && h4.Total == 2214.98m);
        test("0.4.0 test file: the revision in use and both scales are kept, with the customer's details", house4.Drawing == "House rev B.pdf" && house4.Pages == 2 && house4.Scales.Keys.Order().SequenceEqual([1, 2]) && Sheet(from4, Test(2))
            && house4.Customer == "Client Ltd" && house4.Contact == "555-0100" && house4.Address == "1 Main St" && house4.Traces.Select(t => t.Id).SequenceEqual([Test(201), Test(202), Test(203)]));
        test("0.4.0 test file: production per person becomes production of the crew", house4.Profile == new Profile(3, 7502, 10501, .9m) && room4.Profile == new Profile());
        var two4 = jobs4.Where(j => j.Name.StartsWith("Two buildings")).OrderBy(j => j.Name).Select(j => from4.Load(j.Id)).ToArray();
        test("0.4.0 test file: a job with two PDFs becomes one job per PDF", two4.Length == 2 && two4[0].Id == Test(3) && two4[1].Id != Test(3) && two4[0].Name == "Two buildings • North.pdf" && two4[1].Name == "Two buildings • South.pdf"
            && two4[0].Drawing == "North.pdf" && two4[1].Drawing == "South.pdf" && two4.All(p => Sheet(from4, p.Id)));
        test("0.4.0 test file: the two jobs together have the area and price of the old one", two4.Sum(p => p.Calculate().Area.Installed) == 1700 && two4.Sum(p => p.Calculate().Total) == 1517.25m && two4[0].Traces.Single().Id == Test(301) && two4[1].Traces.Length == 2);
        var bare4 = from4.Load(Test(5));
        test("0.4.0 test file: a job without a PDF keeps its details", bare4.Pages == 0 && bare4.Drawing == null && bare4.Customer == "Client B" && bare4.Address == "2 Main St" && bare4.Terms.Tax == 5);
        test("0.4.0 test file: a job with two scales on one page is not taken over, and said so by name", jobs4.Count == 5 && jobs4.All(j => j.Id != Test(4))
            && from4.UpgradeNotes.Single(n => n.Contains("Detail sheet")).Contains("page 1 of Details.pdf has a separate scale for a part of the page"));
        test("0.4.0 test file: the notes say how many jobs came over and which was divided", from4.UpgradeNotes[0].Contains("4 of 5 jobs") && from4.UpgradeNotes.Any(n => n.Contains("\"Two buildings\" had 2 PDFs and is now 2 jobs")));
        from4.Save(house4 with { Contact = "555-0199" }); from4.Save(new Project { Name = "New job" });
        var twice4 = new Store(t4);
        test("0.4.0 test file: jobs can be saved, and the next start changes and says nothing", twice4.Load(Test(2)).Contact == "555-0199" && twice4.List().Count == 6 && twice4.UpgradeNotes.Length == 0 && twice4.UpgradeCopy == null);
        var odd = Path.Combine(dir, "odd-040.db"); File.Copy(made, odd); Write(odd, $"UPDATE projects SET data='[]' WHERE id='{Test(5)}'"); var oddRows = Rows(odd);
        try { _ = new Store(odd); test("0.4.0 test file: an unreadable job stops the change", false); }
        catch (Exception) { test("0.4.0 test file: an unreadable job stops the change and leaves the file as it was", Rows(odd) == oddRows && (long)Raw(odd, "SELECT count(*) FROM drawings")! == 6); }
        var back4 = Path.Combine(dir, "from-0.4.0.depbackup"); File.Copy(made, back4);
        Store.Restore(back4, target, out var said4); var over4 = new Store(target);
        test("0.4.0 test file: its backup can be restored, with the same notes", over4.List().Count == 5 && over4.Load(Test(1)).Calculate().Subtotal == 383.35m && said4.SequenceEqual(from4.UpgradeNotes) && Whole(back4) == madeWas);
        test("0.4.0 fixture file itself never modified", Whole(made) == madeWas);

        // 0.2.1 kept one PDF per job. 0.2.3.4 to 0.2.3.6 opened such a file and marked it version 3, but could not save into it.
        var made2 = Path.Combine(AppContext.BaseDirectory, "Projects-0.2.1-test.db"); var made2Was = Whole(made2);
        foreach (bool opened in new[] { false, true })
        {
            var t2 = Path.Combine(dir, $"from-021-{opened}.db"); File.Copy(made2, t2);
            if (opened) Write(t2, "PRAGMA user_version=3");
            string what = opened ? "0.2.1 test file already opened by 0.2.3.6" : "0.2.1 test file";
            var from2 = new Store(t2); var old2 = from2.Load(workedId); var q2 = old2.Calculate();
            test($"{what}: areas, sheets and prices as before", q2.Area.Installed == 411 && q2.Sheets == 10 && q2.Subtotal == 468.93m && q2.Total == 529.89m && Sheet(from2, workedId));
            test($"{what}: production per person becomes production of the crew", old2.Profile == new Profile(4, 10000, 14000));
            from2.Save(old2 with { Contact = "555-0123" });
            test($"{what}: jobs can be saved again", new Store(t2).Load(workedId).Contact == "555-0123" && from2.List().Count == 2 && from2.UpgradeNotes[0].Contains("2 of 2 jobs"));
        }
        test("0.2.1 fixture file itself never modified", Whole(made2) == made2Was);
        test("other project files get no such notes", up.UpgradeNotes.Length == 0 && up3.UpgradeNotes.Length == 0 && again.UpgradeNotes.Length == 0);
    }
}
