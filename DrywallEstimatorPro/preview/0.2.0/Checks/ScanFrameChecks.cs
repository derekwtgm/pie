namespace Drywall;

// A frame around the floor plan before a scan (Infrastructure/ScanFrames.cs), and what is asked before reviewed pages would be lost (Infrastructure/ScanReview.cs).
public static class ScanFrameChecks
{
    // A sheet 80 x 50 ft at 25 pixels to the foot, walls of two lines half a foot apart.
    const int Foot = 25, Wide = 80, High = 50;
    const double Unit = 1000.0 / Wide;   // page units per foot
    static readonly Calibration Scale = new(new(0, 0), new(1000, 0), Wide);
    static Pt Ft(double x, double y) => new(x * Unit, y * Unit);
    static ScanFrame Frame(double left, double top, double right, double bottom) => ScanFrames.Between(Ft(left, top), Ft(right, bottom), (double)High / Wide)!.Value;

    static Raster Sheet(byte paper = 255) => new([.. Enumerable.Range(0, Wide * High * Foot * Foot * 4).Select(i => i % 4 == 3 ? (byte)255 : paper)], Wide * Foot, High * Foot, (double)High / Wide);
    static void Fill(Raster r, double x, double y, double w, double h, byte ink = 0)
    {
        for (int v = (int)(y * Foot); v < Math.Min(r.Height, (int)(y * Foot) + Math.Max(3, (int)(h * Foot))); v++)
        for (int u = (int)(x * Foot); u < Math.Min(r.Width, (int)(x * Foot) + Math.Max(3, (int)(w * Foot))); u++)
            r.Pixels.AsSpan(4 * (v * r.Width + u), 3).Fill(ink);
    }
    static void Walls(Raster r, double left, double top, double right, double bottom)
    {
        foreach (double gap in new[] { 0, .5 })
        {
            Fill(r, left - gap, top - gap, right - left + 2 * gap, 0); Fill(r, left - gap, bottom + gap, right - left + 2 * gap, 0);
            Fill(r, left - gap, top - gap, 0, bottom - top + 2 * gap); Fill(r, right + gap, top - gap, 0, bottom - top + 2 * gap);
        }
    }
    // Two rooms side by side, 14 x 12 and 10 x 12 ft, and beside the plan two boxes of notes drawn like rooms.
    static Raster Plan(byte paper = 255)
    {
        var r = Sheet(paper);
        Walls(r, 6, 8, 20, 20); Walls(r, 20.5, 8, 30.5, 20);
        Walls(r, 50, 8, 62, 18); Walls(r, 36, 30, 46, 42);
        return r;
    }
    static string Shape(Space s) => string.Join(" ", s.Corners.Select(c => $"{c.X:R},{c.Y:R}"));
    static PageScan Scan(Raster r, params ScanFrame[] frames) => ScanFrames.Doubt(ScanRooms.Detect(ScanFrames.Only(r, frames), Scale), frames, Scale, r.Ratio);

    public static void Run(Action<string, bool> test)
    {
        Frames(test);
        Review(test);
    }

    static void Frames(Action<string, bool> test)
    {
        double ratio = (double)High / Wide;
        test("Frame: a click without a drag, or a slip of the mouse, is no frame", ScanFrames.Between(new(300, 300), new(300, 300), ratio) == null && ScanFrames.Between(new(300, 300), new(314, 500), ratio) == null
            && ScanFrames.Between(new(300, 300), new(500, 290), ratio) == null && ScanFrames.Between(new(300, 300), new(320, 320), ratio) != null);
        test("Frame: every direction of the drag gives the same frame, cut off at the edges of the page", ScanFrames.Between(new(700, 90), new(100, 400), ratio) == new ScanFrame(100, 90, 700, 400) && ScanFrames.Between(new(-50, 900), new(1200, 100), ratio) == new ScanFrame(0, 100, 1000, 1000 * ratio));

        var sheet = Plan();
        var one = Frame(4, 6, 32.5, 22);
        var both = new[] { one, Frame(34, 28, 48, 44) };
        var cut = ScanFrames.Only(sheet, both);
        bool same = cut.Width == sheet.Width && cut.Height == sheet.Height && cut.Ratio == sheet.Ratio, white = true;
        for (int y = 0; y < sheet.Height; y++)
        for (int x = 0; x < sheet.Width; x++)
        {
            int i = 4 * (y * sheet.Width + x);
            if (ScanFrames.Inside(both, new(1000.0 * x / sheet.Width, 1000.0 * y / sheet.Width))) same &= cut.Pixels.AsSpan(i, 4).SequenceEqual(sheet.Pixels.AsSpan(i, 4));
            else white &= cut.Pixels.AsSpan(i, 4).IndexOfAnyExcept((byte)255) < 0;
        }
        test("Frame: inside every frame the picture is the page, in its place", same);
        test("Frame: outside the frames the picture is white", white);
        test("Frame: without a frame the page itself is scanned", ReferenceEquals(ScanFrames.Only(sheet, []), sheet));

        TextPiece[] words = [new("BEDROOM", Ft(12, 14), 8), new("NOTES", Ft(56, 12), 8), new("BATH", Ft(41, 36), 8)];
        PlanMark[] marks = [new("A", Ft(12, 14)), new("B", Ft(56, 12)), new("A", Ft(41, 36))];
        test("Frame: words outside the frames are left out", ScanFrames.Words(both, words)!.Select(w => w.Text).SequenceEqual(["BEDROOM", "BATH"]) && ScanFrames.Words([], words)!.Count == 3 && ScanFrames.Words(both, null) == null);
        test("Frame: opening marks outside the frames are left out", ScanFrames.Marks(both, marks).SequenceEqual([marks[0], marks[2]]) && ScanFrames.Marks([], marks).Length == 3);

        var whole = Scan(sheet);
        var framed = Scan(sheet, one);
        var twice = Scan(sheet, both);
        Space? At(PageScan s, double x, double y) => s.Rooms.SingleOrDefault(r => r.Contains(Ft(x, y)));
        test("Frame: the whole page gives the notes as rooms too", whole.Rooms.Count == 4 && At(whole, 56, 12) != null && At(whole, 41, 36) != null);
        test("Frame: only the rooms in the frame are left", framed.Rooms.Count == 2 && At(framed, 12, 14) != null && At(framed, 25, 14) != null);
        test("Frame: two frames on a page are scanned together", twice.Rooms.Count == 3 && At(twice, 12, 14) != null && At(twice, 41, 36) != null && At(twice, 56, 12) == null);
        test("Frame: the outlines are exactly those of the whole page", framed.Rooms.Concat(twice.Rooms).All(r => whole.Rooms.Any(w => Shape(w) == Shape(r) && w.Area == r.Area)));
        test("Frame: rooms inside the frame are not doubtful because of it", framed.Doubts.Concat(twice.Doubts).All(d => d?.Contains(ScanFrames.Cut) != true));

        // The frame goes through the 14 ft room, 5 ft from its left wall and along it, or through both rooms.
        foreach (var (name, frame) in new[] { ("upright", Frame(11, 6, 32.5, 22)), ("level", Frame(4, 6, 32.5, 15)) })
        foreach (byte paper in new byte[] { 255, 236, 205 })
        {
            var page = Plan(paper);
            var full = Scan(page);
            var part = Scan(page, frame);
            test($"Frame: a room cut by the {name} edge of a frame has no outline, or a doubtful one (paper {paper})", full.Rooms.Count == 4
                && part.Rooms.Select((r, i) => part.Doubts[i]?.StartsWith(ScanFrames.Cut) == true || full.Rooms.Any(w => Shape(w) == Shape(r))).All(ok => ok));
        }
        // The frame runs between the two lines of the outer wall: the room is still whole, but the app cannot know that.
        var tight = Scan(sheet, Frame(4, 6, 30.8, 22));
        test("Frame: a room whose outer wall is cut along is marked, the room beside it is not", tight.Rooms.Count == 2 && Shape(At(tight, 25, 14)!) == Shape(At(whole, 25, 14)!)
            && tight.Rooms.Zip(tight.Doubts).All(p => p.First.Contains(Ft(25, 14)) ? p.Second?.StartsWith(ScanFrames.Cut) == true : p.Second == null));
        // Dark ground beside a room: the strip of it that is left in the frame looks like a wall.
        var ground = Sheet();
        Walls(ground, 6, 8, 20, 20); Fill(ground, 20.5, 0, 10, 50, 40);
        var strip = Scan(ground, Frame(4, 6, 20.8, 22));
        test("Frame: a strip of dark ground at the frame does not change the room beside it", strip.Rooms.All(r => Scan(ground).Rooms.Any(w => Shape(w) == Shape(r))) && strip.Rooms.Count == 1);

        Pt[] room = [Ft(6, 8), Ft(20, 8), Ft(20, 20), Ft(6, 20)];
        bool Reaches(params ScanFrame[] f) => ScanFrames.Reaches(f, room, Scale, ratio);
        test("Frame: an outline that comes to the frame on any side reaches it", Reaches(Frame(4, 6, 20.3, 22)) && Reaches(Frame(5.7, 6, 22, 22)) && Reaches(Frame(4, 7.7, 22, 22)) && Reaches(Frame(4, 6, 22, 20.3)) && Reaches(Frame(10, 6, 22, 22)));
        test("Frame: an outline with its outer walls inside the frame does not", !Reaches(Frame(5.4, 7.4, 20.6, 20.6)) && !Reaches());
        test("Frame: a frame at the edge of the page, or covered by another one, cuts nothing off", !ScanFrames.Reaches([Frame(0, 0, 40, 30)], [Ft(0, 0), Ft(10, 0), Ft(10, 10), Ft(0, 10)], Scale, ratio)
            && !Reaches(Frame(4, 6, 14, 22), Frame(12, 6, 22, 22)) && Reaches(Frame(4, 6, 14, 22), Frame(15, 6, 22, 22)));
        var space = new Space(room, 168, []);
        var doubts = ScanFrames.Doubt(new([space, space with { Corners = [Ft(8, 10), Ft(12, 10), Ft(12, 14), Ft(8, 14)] }], [null, null], ["one side is open", "too small"], [false, false], []), [Frame(6, 6, 22, 22)], Scale, ratio).Doubts;
        test("Frame: the doubt comes before the others and only at the outlines at the frame", doubts[0] == ScanFrames.Cut + ", and one side is open" && doubts[1] == "too small");

        var memory = new FrameMemory();
        object drawing = new(), other = new();
        memory.Set(drawing, 3, both); memory.Set(drawing, 4, [one]); memory.Set(drawing, 4, []);
        test("Frame: frames are kept for each page of the open drawing", memory.Of(drawing, 3).SequenceEqual(both) && memory.Of(drawing, 4).Length == 0 && memory.Of(drawing, 5).Length == 0);
        bool foreign = memory.Of(other, 3).Length == 0;
        memory.Set(other, 1, [one]);
        test("Frame: another drawing has none of them, and they do not come back", foreign && memory.Of(other, 3).Length == 0 && memory.Of(drawing, 3).Length == 0);
    }

    static RoomSelection Room(int page, string name) => new(page, name, new([], 100, []), 8, 0, 0, []);
    static RoomEdit Fresh(string name) => new(false, name, 0, 0, "8", null, false, []);
    static PageEdits Page(params RoomEdit[] rooms) => new(rooms, false);

    static void Review(Action<string, bool> test)
    {
        static string Labels(ScanQuestion? q) => q == null ? "none" : string.Join(" | ", q.Answers.Select(a => a.Label));
        static string Ways(ScanQuestion? q) => q == null ? "none" : string.Join(" ", q.Answers.Select(a => a.Way));
        // Pages 1 and 2 with one and two rooms, page 4 not looked at.
        ScanReview Reviewed(params int[] replaced)
        {
            var r = new ScanReview([1, 2, 4], replaced);
            r.Open(1, Page(Fresh("A"))); r.Accept(1, Page(Fresh("A") with { Take = true }), [Room(1, "A")]);
            r.Open(2, Page(Fresh("B"), Fresh("C"))); r.Accept(2, Page(Fresh("B") with { Take = true }, Fresh("C") with { Take = true }), [Room(2, "B"), Room(2, "C")]);
            return r;
        }
        var fresh = new ScanReview([1, 2], []);
        fresh.Open(1, Page(Fresh("A"))); fresh.Leave(1, Page(Fresh("A")) with { Row = 0, Place = 200 });
        test("Leaving a scan: no question while nothing was selected or changed", fresh.Leaving(1) == null && fresh.Stopping(2) == null && fresh.Failed(2, "x") == null && fresh.Finish("s", "t") == null);

        var opening = new Opening(3, 7, 1);
        var changes = new (string Name, PageEdits Edits)[]
        {
            ("a tick", Page(Fresh("A") with { Take = true })), ("a name", Page(Fresh("B"))), ("a wall board", Page(Fresh("A") with { Wall = 1 })), ("a ceiling board", Page(Fresh("A") with { Ceiling = 1 })),
            ("a height", Page(Fresh("A") with { Height = "9" })), ("a red line", Page(Fresh("A") with { Checked = true })), ("gaps that were looked at", Page(Fresh("A") with { Seen = true })),
            ("an opening", Page(Fresh("A") with { Openings = [opening] })), ("the mirror tick", Page(Fresh("A")) with { Mirror = true })
        };
        foreach (var (name, edits) in changes)
        {
            var r = new ScanReview([1, 2], []);
            r.Open(1, Page(Fresh("A"))); r.Leave(1, edits);
            var q = r.Leaving(1);
            test($"Leaving a scan: {name} changed in the open review is not lost without a question", Labels(q) == "Back to the review | Throw everything away" && Ways(q) == "Stay Drop" && q!.Text == "You changed page 1. Nothing of it is saved yet.");
        }
        test("Leaving a scan: the same openings typed again are no change", Page(Fresh("A") with { Openings = [opening] }).Same(Page(Fresh("A") with { Openings = [new(3, 7, 1)] })) && !Page(Fresh("A") with { Openings = [opening] }).Same(Page(Fresh("A") with { Openings = [new(3, 6, 1)] })));

        var two = Reviewed();
        two.Open(4, Page(Fresh("D")));
        var leave = two.Leaving(4);
        test("Leaving a scan: reviewed pages are offered to be saved, and staying comes first", Labels(leave) == "Back to the review | Save the 2 reviewed pages | Throw everything away" && Ways(leave) == "Stay Save Drop");
        test("Leaving a scan: the question says what is ready and what is left out", leave!.Text == "Pages 1 and 2 are reviewed, with 3 rooms selected. Nothing of it is saved yet.\n\nSaving now leaves out page 4: Continue was not pressed there.");
        test("Leaving a scan: Esc while a page is scanned", Labels(Reviewed().Stopping(4)) == "Go on scanning | Save the 2 reviewed pages | Throw everything away" && Reviewed().Stopping(4)!.Text.StartsWith("The scan of page 4 was stopped.\n\n"));
        var failed = Reviewed().Failed(4, "Unable to load this page.");
        test("Leaving a scan: a page that cannot be scanned does not lose the others", Labels(failed) == "Go on without page 4 | Save the 2 reviewed pages | Throw everything away" && failed!.Text.StartsWith("Page 4 could not be scanned: Unable to load this page.\n\nPages 1 and 2 are reviewed"));
        test("Leaving a scan: a reviewed page that cannot be shown again stays", Labels(Reviewed().Failed(2, "x")).StartsWith("Try page 2 again | ") && Reviewed().Failed(2, "x")!.Text.StartsWith("Page 2 could not be shown: x\n\n"));
        const string replaces = "Saving replaces every earlier scan of the reviewed pages, with everything you changed in it.";
        test("Leaving a scan: every question that can save says that earlier scans of those pages go", new[] { Reviewed(2).Leaving(2), Reviewed(2).Stopping(4), Reviewed(2).Failed(4, "x"), Reviewed(2).Finish("s", "t") }.All(q => q!.Text.Contains(replaces))
            && !Reviewed(4, 7).Leaving(2)!.Text.Contains(replaces) && !Reviewed(4, 7).Finish("s", "t")!.Text.Contains(replaces));

        var none = Reviewed(); none.Accept(2, Page(Fresh("B"), Fresh("C")), []);
        test("Leaving a scan: a page without a selected room is not counted", none.Ready.SequenceEqual([1]) && Labels(none.Leaving(2)).Contains("Save the reviewed page |") && none.Leaving(2)!.Text.StartsWith("Page 1 is reviewed, with 1 room selected."));

        var back = Reviewed();
        test("Going back: to the page reviewed before, not from the first", back.Before(4) == 2 && back.Before(2) == 1 && back.Before(1) == null && back.Last == 2);
        var skipped = new ScanReview([1, 2, 4], []);
        skipped.Open(1, Page(Fresh("A"))); skipped.Skip(2);
        test("Going back: over a page without rooms", skipped.Before(4) == 1);
        skipped.Accept(1, Page(Fresh("A")), [Room(1, "A")]); skipped.Skip(4);
        bool done = skipped.Unfinished.Length == 0;
        skipped.Open(4, Page(Fresh("D")));
        test("Going back: a page that could be scanned after all counts again", done && skipped.Unfinished.SequenceEqual([4]));
        var edits4 = Page(Fresh("D") with { Name = "DEN", Height = "9.5", Checked = true, Openings = [opening] }) with { Row = 0, Place = 340 };
        back.Open(4, Page(Fresh("D"))); back.Leave(4, edits4);
        back.Open(2, Page(Fresh("B"), Fresh("C")));
        test("Going back: a page is given back as it was left, also one that was not finished", ReferenceEquals(back.Edits(4), edits4) && back.Edits(2)!.Rooms.All(x => x.Take) && back.Edits(4) is { Row: 0, Place: 340 });
        test("Going back: rooms of a finished page stay ready while it is open again", back.Leaving(2)!.Answers.Any(a => a.Label == "Save the 2 reviewed pages") && back.Selected.Length == 3);
        back.Leave(2, Page(Fresh("B") with { Take = true }, Fresh("C")));
        test("Going back: a change that Continue has not confirmed is not said to be saved", back.Leaving(2)!.Text.EndsWith("Saving now leaves out page 4: Continue was not pressed there.\nPage 2 would be saved as it was when you pressed Continue, without your later changes.") && back.Selected.Length == 3);
        back.Accept(2, back.Edits(2)!, [Room(2, "B")]);
        test("Going back: Continue takes the new choice in place of the old one", back.Selected.Select(x => x.Name).SequenceEqual(["A", "B"]) && !back.Leaving(4)!.Text.Contains("later changes"));

        var late = Reviewed(); late.Skip(4);
        late.Accept(2, Page(Fresh("B"), Fresh("C")), []);
        bool silent = !late.Leaving(2)!.Text.Contains("leaves out") && late.LeftOut.Length == 0;
        late.Leave(2, Page(Fresh("B") with { Take = true }, Fresh("C")));
        test("Going back: rooms ticked on a page that Continue left without any are not lost unsaid", silent && late.Leaving(2)!.Text.EndsWith("Saving now leaves out page 2: no room was selected there when you pressed Continue.") && late.Ready.SequenceEqual([1]));
        test("Going back: the status line after saving names such a page and an unfinished one", late.LeftOut.SequenceEqual([2]) && back.LeftOut.SequenceEqual([4]));

        test("Going back: a page where no room was found is named before an early save, and is not said to be left out", late.Leaving(2)!.Text.Contains("\n\nPage 4 has no room to save: none was found there, or the page could not be scanned.\nSaving now leaves out page 2:")
            && !back.Leaving(4)!.Text.Contains("no room to save"));

        var end = Reviewed(); end.Skip(4);
        test("Last question: going back is the safe answer, and nothing is left out", Labels(end.Finish("lines", "totals")) == "Back to the review | Save the 2 reviewed pages | Throw everything away" && end.Finish("lines", "totals")!.Text == "lines\n\ntotals" && end.Unfinished.Length == 0 && end.Last == 2);
        test("Last question: only there is saving the green button, in all others it is the safe answer", end.Finish("lines", "totals") is { Main: 1 } green && green.Answers[1].Way == ScanWay.Save
            && new[] { late.Leaving(2), back.Leaving(4), back.Stopping(4), back.Failed(4, "why") }.All(q => q is { Main: 0 } && q.Answers[0].Way == ScanWay.Stay));
        var empty = new ScanReview([1], []);
        empty.Open(1, Page(Fresh("A"))); empty.Accept(1, Page(Fresh("A") with { Height = "10" }), []);
        test("Last question: changes without a selected room are not lost without a question", Labels(empty.Finish("lines", "")) == "Back to the review | End without saving" && empty.Finish("lines", "")!.Text.StartsWith("lines\n\nNo room is selected"));
        test("Page names in a sentence", ScanReview.Name([3]) == "page 3" && ScanReview.Name([1, 2, 4]) == "pages 1, 2 and 4");
    }
}
