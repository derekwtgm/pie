namespace Drywall;

// 0.2.3.3 §8: OCR correction candidates reach the reader as unconfirmed suggestions, keep the raw text,
// and are never proposed automatically.
public static class OcrCandidateChecks
{
    public static void Run(Action<string, bool> test)
    {
        var at = new Pt(300, 300);
        HeightCollector.PageRead Ocr(params string[] lines) =>
            HeightCollector.Read(1, lines.Select((l, i) => new TextPiece(l, at with { Y = at.Y + 6 * i }, 2)).ToList(), string.Join("\n", lines), OcrText.Method);
        if (Environment.GetEnvironmentVariable("DEP_CAND") == "1")
            foreach (var s in new[] { "TIO PLATE 8'6", "CLG 9-O", "CLG HT 9'-0\"", "T/O PLATE 8'-6\"", "CEILING 8'6", "IJ/S JOIST 9'-0\"", "CLG 9'0" })
                Console.WriteLine($"CAND {s} -> " + string.Join(" | ", Ocr(s).Notes.Select(n => $"{n.Surface} {n.Feet} {n.Method} {n.Line}")));
        var tio = Ocr("TIO PLATE 8'6");
        var sug = tio.Notes.Where(n => n.Method == OcrText.Suggested).ToArray();
        test("OCR candidate: \"TIO PLATE 8'6\" is offered as an 8.5 ft plate suggestion", sug.Any(n => n.Feet == 8.5m && n.Surface == "Plate"));
        test("OCR candidate keeps the raw OCR text and says why", sug.All(n => n.Line.Contains("OCR read \"TIO PLATE 8'6\"") && n.Line.Contains("T/O")));
        test("OCR candidate is not offered where the raw text already reads", Ocr("T/O PLATE 8'-6\"").Notes.All(n => n.Method == OcrText.Method));
        var clg = Ocr("CEILING 8'6");
        test("OCR text the reader already accepts (\"CEILING 8'6\") gives one reading, not a duplicate candidate", clg.Notes.Count(n => n.Feet == 8.5m) == 1 && clg.Notes.All(n => n.Method == OcrText.Method));
        test("OCR candidate: \"CLG 9-O\" is offered as a 9 ft ceiling suggestion", Ocr("CLG 9-O").Notes.Single() is { Surface: "Ceiling", Feet: 9m, Method: OcrText.Suggested });
        test("OCR candidate: \"IJ/S JOIST 9'-0\"\" is offered as U/S structure", Ocr("IJ/S JOIST 9'-0\"").Notes.Single() is { Surface: "Structure", Method: OcrText.Suggested } u && u.Line.StartsWith("U/S JOIST"));
        var embedded = HeightCollector.Read(1, [new TextPiece("TIO PLATE 8'6", at, 2)], "TIO PLATE 8'6", null);
        test("No OCR candidates on embedded PDF text", embedded.Notes.All(n => n.Method != OcrText.Suggested));
        // Never proposed: a ceiling whose only source is a suggestion stays without a height source.
        // Positive control: the same note read as plain OCR text is proposed, so this check can fail.
        var room = new Trace(Guid.NewGuid(), 1, true, [new(200, 200), new(400, 200), new(400, 400), new(200, 400)], 0, 1, []);
        var job = new Project { Name = "OCR", Drawing = "a.pdf", Pages = 1 }.Calibrate(1, new(new(0, 0), new(100, 0), 10)).Add(room);
        var clgNote = Ocr("CLG 9-O").Notes.Single();
        var asRead = HeightResolver.ProposeAll(job, [clgNote with { Method = OcrText.Method }], _ => null).Single();
        var asSuggested = HeightResolver.ProposeAll(job, [clgNote], _ => null).Single();
        test("OCR control: the same ceiling note read as OCR text is proposed (9 ft)", asRead.Sources.Length > 0 && asRead.Status != HeightStatus.Missing);
        test("OCR candidates are never proposed automatically", asSuggested.Status == HeightStatus.Missing && asSuggested.Sources.Length == 0
            && HeightResolver.Apply(job, [asSuggested]).Traces.Single().CeilingLevel == null);
        var cleaned = OcrText.Corrected([new TextPiece("TIO PLATE 9-O", at, 2), new TextPiece("ROOM 101", at, 2)]);
        test("OCR correction list changes only lines with a candidate and records the raw text",
            cleaned.Lines[1].Text == "ROOM 101" && cleaned.Changed.Single().Value.Raw == "TIO PLATE 9-O" && cleaned.Lines[0].Text == "T/O PLATE 9'-0\"");
    }
}
