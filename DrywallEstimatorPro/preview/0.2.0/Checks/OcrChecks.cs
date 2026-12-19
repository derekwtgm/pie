using System.Text;
using Drywall;

// 0.2.3.2 OCR in automatic heights. The Windows recognizer itself only runs on Windows
// (smoke test); these checks cover everything around it with recorded recognizer output.
static class OcrChecks
{
    // A valid PDF whose pages carry no text at all, like a scanned sheet with its image removed.
    static byte[] BlankPdf(int pages)
    {
        var objects = new List<string> { "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [" + string.Join(" ", Enumerable.Range(0, pages).Select(i => $"{3 + i} 0 R")) + $"] /Count {pages} >>" };
        for (int i = 0; i < pages; i++) objects.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 1224 792] >>");
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (int i = 0; i < objects.Count; i++) { offsets.Add(pdf.Length); pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
        int xref = pdf.Length;
        pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) pdf.Append($"{o:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    public static async Task Run(Action<string, bool> test)
    {
        // Recorded output of the Windows script: left, top, width, height, text in image pixels.
        const string output = "1200\t800\t240\t40\tCLG HT 9’-O”\n" +
                              "1200\t860\t200\t40\tCLG HT 9'-0\"\n" +   // the same note again where two tiles overlap
                              "bad line\n" +
                              "10\t10\t-5\t40\tNEGATIVE\n" +
                              "3000.5\t2000\t300\t36\tKITCHEN\n";
        var lines = OcrText.Parse(output);
        test("OCR output parsed, malformed lines ignored", lines.Count == 3);
        test("OCR typographic quotes and O-for-zero cleaned", OcrText.Clean("CLG HT 9’-O”") == "CLG HT 9'-0\"" && OcrText.Clean("DOOR TO") == "DOOR TO");
        var pieces = OcrText.Pieces(lines, 4000);
        test("OCR pixels converted to page units", pieces.Count == 3 && Math.Abs(pieces[0].At.X - 330) < 0.01 && Math.Abs(pieces[0].At.Y - 205) < 0.01 && Math.Abs(pieces[0].Size - 10) < 0.01);
        var near = OcrText.Pieces([new("CLG HT 9'-0\"", 1200, 800, 240, 40), new("CLG HT 9'-0\"", 1202, 801, 240, 40)], 4000);
        test("OCR duplicate from tile overlap kept once", near.Count == 1);
        var shuffled = OcrText.Pieces(lines.AsEnumerable().Reverse(), 4000);
        test("OCR piece order independent of engine order", shuffled.SequenceEqual(pieces));

        // Through Heights: a PDF with no text gets its pages from the OCR delegate.
        var bytes = BlankPdf(2);
        using var doc = await Blueprint.Open(s => s.Write(bytes));
        var plain = await doc.Heights(null, default);
        test("Pages without text are skipped when no OCR is given", plain.Skipped.SequenceEqual([1, 2]) && plain.Notes.Count == 0 && plain.Ocr.Count == 0);
        var asked = new List<int>();
        var scan = await doc.Heights(null, default, (p, _) =>
        {
            asked.Add(p);
            return Task.FromResult(p == 1 ? OcrText.Pieces(OcrText.Parse("1200\t800\t240\t40\tCLG HT 9’-O”\n"), 4000) : new List<TextPiece>());
        });
        test("OCR asked only for pages without text", asked.SequenceEqual([1, 2]));
        test("OCR page read; empty OCR page still skipped", scan.Ocr.SequenceEqual([1]) && scan.Skipped.SequenceEqual([2]));
        var note = scan.Notes.SingleOrDefault();
        test("OCR note read as a 9 ft ceiling marked OCR", note is { Surface: "Ceiling", Feet: 9m, Method: OcrText.Method } && note.ToString().Contains("read by OCR"));
        test("OCR note keeps its page position", note?.At is Pt at && Math.Abs(at.X - 330) < 1 && Math.Abs(at.Y - 205) < 1);

        // Confidence: OCR alone is Low; it never makes a text note look independently confirmed.
        var room = ReliabilityChecks.Room(true);
        var centre = new Pt(room.Points.Average(p => p.X), room.Points.Average(p => p.Y));
        var textNote = Vertical.Read(1, [new TextPiece("CLG HT 9'-0\"", centre, 2)], "REFLECTED CEILING PLAN").Single();
        var ocrNote = textNote with { Method = OcrText.Method };
        var alone = HeightResolver.Propose(room, [room], [ocrNote], _ => null);
        test("OCR-only height is Low and says to check digits", alone is { Status: HeightStatus.Low, Feet: 9m } && alone.Explanation.Contains("OCR") && alone.Method.Contains("OCR"));
        test("OCR-only height starts unticked (Low is not pre-ticked)", alone.Status is not (HeightStatus.High or HeightStatus.Medium));
        // A second sheet naming the room normally raises the height to High (control below).
        var named = room with { ScannedRoom = "BEDROOM 2" };
        string? Storey(int page) => page is 1 or 2 ? "LEVEL 2" : null;
        var schedule = Vertical.Read(2, "BEDROOM 2 9'-0\" CLG").Single() with { Level = "LEVEL 2" };
        test("Second text sheet agreeing gives High (control)", HeightResolver.Propose(named, [named], [textNote, schedule], Storey).Status == HeightStatus.High);
        test("Second sheet read by OCR does not raise to High", HeightResolver.Propose(named, [named], [textNote, schedule with { Method = OcrText.Method }], Storey).Status == HeightStatus.Medium);
        var disagree = HeightResolver.Propose(named, [named], [textNote, schedule with { Feet = 8, Method = OcrText.Method }], Storey);
        test("OCR reading that disagrees with text is a conflict", disagree.Status == HeightStatus.Conflict && disagree.Feet == null);
        var text = HeightResolver.Propose(room, [room], [textNote], _ => null);
        test("Text-only height unchanged by OCR rules", text.Status == HeightStatus.Medium && !text.Explanation.Contains("OCR"));
    }
}
