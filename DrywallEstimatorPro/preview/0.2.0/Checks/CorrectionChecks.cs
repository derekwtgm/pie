using Drywall;

// 0.2.3.2 local correction rules (P9): reviewable, per project, never shared automatically.
static class CorrectionChecks
{
    static readonly DateTimeOffset When = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    public static void Run(Action<string, bool> test, Action<string, Action> reject)
    {
        var door = Vertical.Read(17, [new TextPiece("SECOND FLOOR", new(729, 400), 4), new TextPiece("6'-8\"", new(729, 406), 4)], "ELEVATION").Single();
        var other = door with { At = new Pt(235, 484) };
        var ceiling = Vertical.Read(3, [new TextPiece("CLG HT 9'-0\"", new(300, 300), 4)], "RCP").Single() with { Method = OcrText.Method };
        var tagged = Vertical.Read(5, "GWB-1 2700").SingleOrDefault();
        test("P9 fixture readings", door.Surface == "Level" && ceiling.Feet == 9 && tagged is { Tag: "GWB-1" });
        var untagged = Vertical.Meaning(tagged!, null, new Dictionary<string, string>());

        var one = new Correction(Corrections.Ignore, door.Line, 17, door.At, null, null, "door height, not a level", When);
        var (kept, log) = Corrections.Apply([door, other, ceiling], [one]);
        test("P9 ignore one reading removes only that reading", kept.Count == 2 && kept.Contains(other) && kept.Contains(ceiling));
        test("P9 log says how many readings each rule changed", log.Single().Contains("1 reading") && log.Single().Contains("door height"));
        var all = one with { Page = null, At = null };
        test("P9 ignore anywhere in the project removes every match", Corrections.Apply([door, other, ceiling], [all]).Notes.SequenceEqual([ceiling]));

        var fix = new Correction(Corrections.Value, ceiling.Line, 3, ceiling.At, 8.5m, null, "OCR read 8 as 9", When);
        var fixedNote = Corrections.Apply([ceiling], [fix]).Notes.Single();
        test("P9 corrected value used and marked", fixedNote is { Feet: 8.5m, Method: OcrText.Method } && fixedNote.Corrected!.Contains("OCR read 8 as 9") && fixedNote.ToString().Contains("corrected by contractor"));
        var room = ReliabilityChecks.Room(true) with { Page = 3 };
        var proposal = HeightResolver.Propose(room, [room], [fixedNote with { At = new Pt(440, 330) }], _ => null);
        test("P9 contractor-corrected OCR reading no longer capped at Low", proposal is { Feet: 8.5m, Status: HeightStatus.Medium });

        test("P9 untagged code noted as missing from legend", untagged.Unit!.Contains(Vertical.NoLegend) && untagged.Surface != "Ceiling");
        var meaning = new Correction(Corrections.Tag, "GWB-1", null, null, null, "Gypsum", "GWB-1 is gypsum board per spec 09 21 16", When);
        var meant = Corrections.Apply([untagged], [meaning]).Notes.Single();
        test("P9 tag meaning makes the code a gypsum ceiling", meant is { Surface: "Ceiling", Corrected: not null } && meant.Unit?.Contains(Vertical.NoLegend) != true && meant.Legend!.StartsWith("contractor:"));
        var act = meaning with { Meaning = "Acoustic", Note = "ACT" };
        test("P9 tag meaning acoustic keeps it out of drywall", Corrections.Apply([untagged], [act]).Notes.Single().Surface == "Acoustic");

        test("P9 first matching rule wins, rules applied in their listed order", Corrections.Apply([door], [one, all with { Kind = Corrections.Value, Feet = 9, Note = "x" }]).Notes.Count == 0);
        test("P9 no rules changes nothing", Corrections.Apply([door, ceiling], []).Notes.SequenceEqual([door, ceiling]));
        reject("P9 correction without a reason refused", () => Corrections.Apply([door], [one with { Note = " " }]));
        reject("P9 value correction without a height refused", () => Corrections.Apply([door], [fix with { Feet = null }]));
        reject("P9 tag correction with an unknown meaning refused", () => Corrections.Apply([door], [meaning with { Meaning = "Paint" }]));
        reject("P9 unknown kind refused", () => Corrections.Apply([door], [one with { Kind = "Learn" }]));

        // Per project only: rules live on the project, so another project's readings are untouched.
        var a = new Project { Name = "A" } with { Corrections = [all] };
        var b = new Project { Name = "B" };
        test("P9 rules belong to one project", a.Corrections.Length == 1 && b.Corrections.Length == 0 && Corrections.Apply([door], b.Corrections).Notes.Single() == door);
        var json = System.Text.Json.JsonSerializer.Serialize(a);
        test("P9 rules save and reload with the project", System.Text.Json.JsonSerializer.Deserialize<Project>(json)!.Corrections.SequenceEqual(a.Corrections));
        reject("P9 project with an invalid rule does not calculate", () => (a with { Corrections = [one with { Note = "" }] }).Calculate());
    }
}
