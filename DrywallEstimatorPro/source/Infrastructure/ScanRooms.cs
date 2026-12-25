using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;

namespace Drywall;

// The outlines of one page for the review, the largest first. Notes says where an outline of Find room
// comes from, Doubts what to check in an outline that looks wrong, both null otherwise. Loose tells which
// rooms were added where the scan had nothing: the user decides on each of them. Missed are the room names between
// walls that no outline holds.
public sealed record PageScan(List<Space> Rooms, string?[] Notes, string?[] Doubts, bool[] Loose, TextPiece[] Missed)
{
    // What Scan building found by itself.
    public List<Space> Scanned { get; init; } = [];
}

// Scan building follows whatever closes a room, Find room the walls around a click. Find room is right more
// often, but it needs a click and has a warning where the walls are not clear. So the scan of a page clicks
// in every room it found, in every other place with walls on four sides and beside every room name that is
// left, and takes the outline of Find room where that has nothing to warn about. Where only a printed name or an
// open corner speaks against it, it is taken and marked as doubtful.
public static class ScanRooms
{
    // So many more clicks in the same room must give the same area, within this share of it, out of so many tried.
    const int Agreeing = 2, Clicks = 4;
    const decimal Steady = .05m;
    // Outlines overlap when this share of the smaller one is in the other, and an outline of the scan is
    // replaced when this share of it is in outlines of Find room.
    const decimal Overlap = .1m, Replaced = .5m;
    // Walls between the new outlines take less than this share of the one they replace. More is mentioned.
    const decimal Unclaimed = .15m;

    public static PageScan Detect(Raster image, Calibration scale, IReadOnlyList<TextPiece>? words = null, PlanInk? ink = null,
        CancellationToken token = default, bool fineLines = false, bool diagonals = false, IProgress<string>? progress = null)
    {
        var scanned = BuildingScan.Detect(image, scale, token, fineLines, diagonals, out var openings);
        var sheet = new ScanSheet(image, scale, ink, progress);
        double foot = 1 / (double)scale.Factor;   // in page units
        RoomCandidate? Look(Pt at)
        {
            token.ThrowIfCancellationRequested();
            try { return RoomFinder.Find(image, at, scale, scanned, words, ink, sheet); }
            catch (ArgumentException) { return null; }
        }
        decimal Area(Pt[] corners)
        {
            try { return Geometry.Measure(corners, true, scale); }
            catch (ArgumentException) { return 0; }
        }
        // The outline of the first click that gives one, or null unless nothing speaks against it and other clicks in it give the same.
        // One with a warning goes to its place in the second list.
        Space? Sure(IEnumerable<Pt> clicks, ref (Space Room, string Doubt)? warned)
        {
            foreach (var click in clicks)
            {
                if (Look(click) is not { } found) continue;
                var room = new Space(found.Corners, Area(found.Corners), []);
                if (found.Warning != null && room.Area > 0) warned = (room, Unsure(found));
                if (found.Warning != null && !found.Hint || room.Area == 0 || RoomWords.Apart(words, room.Corners, foot) != null) return null;
                int same = 0, other = 0;
                foreach (var again in Spread(room, click).Take(Clicks))
                {
                    // A click on lettering or a fixture may give nothing, which says nothing about the room.
                    if (Look(again) is not { } second) continue;
                    if (Math.Abs(Area(second.Corners) - room.Area) <= Steady * room.Area) same++; else other++;
                    if (same == Agreeing || other > 1) break;
                }
                return same == Agreeing ? room : null;
            }
            return null;
        }
        decimal Common(Space a, Space b) => Footprints.Intersection(a.Corners, b.Corners, scale);
        bool Clash(Space a, Space b) => ScanRooms.Clash(a, b, scale);
        // Find room gives level and upright sides only, so a scanned room of the same size with slanted sides stays as it is.
        bool Slanted(Space room) => scanned.Any(s => RoomFinder.Agree(s.Area, room.Area) && Common(s, room) > Replaced * s.Area && AngledRoom.NeedsAngles(s.Corners));
        var rooms = new List<Space>();
        // No room twice: what overlaps an outline that is already there is left out.
        void Add(IEnumerable<Space?> found)
        {
            foreach (var room in found)
                if (room != null && !rooms.Any(r => Clash(r, room)) && !Slanted(room) && !RoomWords.Outdoors(words, room.Corners) && !sheet.Margin(room.Corners)) rooms.Add(room);
        }
        bool Free(Pt at) => !rooms.Any(r => r.Contains(at));
        var unsure = new List<(Space Room, string Doubt)?>();
        void Try(int count, Func<int, IEnumerable<Pt>> clicks)
        {
            var warned = new (Space, string)?[count];
            Add(sheet.Each(count, token, i => Sure(clicks(i), ref warned[i])));
            unsure.AddRange(warned);
        }
        Try(scanned.Count, i => RoomFinder.Clicks(scanned[i]).Take(1));
        // Where the scan has a room of the same size a click was tried already.
        var places = sheet.Enclosed(token).Where(p => Free(p.At) && !scanned.Any(s => s.Contains(p.At) && RoomFinder.Agree(s.Area, (decimal)p.Area))).ToArray();
        Try(places.Length, i => [places[i].At]);
        // A name in a title, a schedule or a note has no walls around it. A room may be open to one side.
        var names = (words ?? []).Where(w => RoomWords.Title(w.Text) && sheet.Walled(w.At) >= 3).ToArray();
        var left = names.Where(n => Free(n.At)).ToArray();
        Try(left.Length, i => Around(left[i], foot));
        int sure = rooms.Count;
        // The scan keeps its outline where Find room has none that is sure.
        var gone = scanned.Where(s => rooms.Take(sure).Sum(r => Common(s, r)) > Replaced * s.Area).ToList();
        rooms.AddRange(scanned.Except(gone));
        // Where a room is named on the plan and nothing has an outline for it, one that Find room warns about is better than none.
        // It is marked, so the user decides on it.
        int kept = rooms.Count;
        var doubted = new List<string>();
        foreach (var (room, doubt) in unsure.OfType<(Space Room, string Doubt)>())
        {
            Add(names.Any(n => Free(n.At) && room.Contains(n.At)) ? [room] : []);
            if (rooms.Count > kept + doubted.Count) doubted.Add(doubt);
        }
        var why = RoomFinder.Doubts(image, scale, rooms.Skip(sure).Take(kept - sure).ToList(), token, words, ink, sheet);
        Space Open(Space room) => room with { Gaps = sheet.Openings(room.Corners, openings(room.Corners)) };
        var all = rooms.Select((room, i) =>
        {
            if (i >= kept) return (Room: Open(room), Note: (string?)"Added by Find room. Check that it is on the floor plan and not in a section.", Doubt: (string?)doubted[i - kept], Loose: true);
            if (i >= sure)
                return (Room: room, Note: null, Doubt: sheet.Margin(room.Corners) ? Beside : why[i - sure] ?? Crossed(room, rooms.Take(sure), scale), Loose: false);
            var before = gone.Where(s => Clash(s, room)).MaxBy(s => Common(s, room));
            // Where the scan has several outlines in one of Find room it follows a wall that Find room does not.
            var parts = scanned.Where(s => Common(s, room) > Replaced * s.Area).Select(s => $"{s.Area:N0}").ToArray();
            string? split = parts.Length < 2 ? null : $"Scan building has {parts.Length} outlines here, of {string.Join(", ", parts[..^1])} and {parts[^1]} sq ft, so it may be more than one room";
            // What Find room asks about a room that it is sure of otherwise.
            split ??= unsure.OfType<(Space Room, string Doubt)>().FirstOrDefault(u => ReferenceEquals(u.Room, room)).Doubt;
            if (before != null && before.Corners.SequenceEqual(room.Corners)) return (before, null, split, false);
            bool loose = before == null;
            string note = before == null ? "Added by Find room." : $"{before.Area:N0}" == $"{room.Area:N0}" ? "Outline from Find room."
                : $"Outline from Find room. Scan building has {before.Area:N0} sq ft here.";
            if (before != null && before.Area - rooms.Sum(r => Common(before, r)) is var rest && rest > Unclaimed * before.Area)
            {
                note += $" About {rest:N0} sq ft of that is in no outline now.";
                // With no other room in the scanned outline, nothing says that what is left belongs to another one. Another doubt comes after it.
                if (!rooms.Any(r => r != room && Clash(before, r)))
                    split = $"about {rest:N0} sq ft of the outline of Scan building is in no outline now, so a part of this room may be missing" + (split == null ? "" : $". {split}");
            }
            // Rooms cut through in a section have names and walls on four sides too.
            if (loose) note += RoomWords.Named(words, room.Corners) ? " Check that it is on the floor plan and not in a section."
                : " No room name was recognised in it, so check that it is a room and not a balcony, a roof or a detail.";
            return (Room: Open(room), Note: (string?)note, Doubt: split, Loose: loose);
        }).OrderByDescending(r => r.Room.Area).ToArray();
        return new([.. all.Select(r => r.Room)], [.. all.Select(r => r.Note)], [.. all.Select(r => r.Doubt)], [.. all.Select(r => r.Loose)],
            [.. names.Where(n => Free(n.At))]) { Scanned = scanned };
    }

    // Boxes of the title block have four sides and lettering like a room.
    public const string Beside = "it lies at the edge of the sheet, where the title block and the notes usually are";

    // The warning of Find room as the reason of a doubt. The review does not draw single sides in orange.
    static string Unsure(RoomCandidate found) => "Find room is not sure of it: " + found.Warning!.Replace(WallEvidence.Orange,
        $"{found.Unconfirmed.Length} of its {found.Corners.Length} sides {(found.Unconfirmed.Length == 1 ? "does" : "do")} not follow a wall.").TrimEnd('.');

    static bool Clash(Space a, Space b, Calibration scale) => Footprints.Intersection(a.Corners, b.Corners, scale) > Overlap * Math.Min(a.Area, b.Area);

    // Why a scanned outline is doubtful next to the ones taken from Find room, or null.
    public static string? Crossed(Space scanned, IEnumerable<Space> found, Calibration scale) =>
        found.Any(f => Clash(f, scanned, scale)) ? "Find room gives another outline that runs across it or lies inside it" : null;

    // Points in a room, each as far as possible from the ones before.
    static IEnumerable<Pt> Spread(Space room, Pt first)
    {
        var all = RoomFinder.Clicks(room).ToList();
        var used = new List<Pt> { first };
        // Close to a side a click may land on a fixture or a counter.
        all = all.Take(all.Count / 2 + 1).ToList();
        while (all.Count > 0)
        {
            var next = all.MaxBy(p => used.Min(u => u.Distance(p)))!;
            all.Remove(next); used.Add(next);
            yield return next;
        }
    }

    // Clear paper beside a name. Rooms are clicked there because lettering stops the rays.
    static IEnumerable<Pt> Around(TextPiece w, double foot)
    {
        double x = w.W / 2 + foot, y = Math.Max(w.H, w.Size) / 2 + foot;
        return [w.At, new(w.At.X, w.At.Y + y), new(w.At.X, w.At.Y - y), new(w.At.X + x, w.At.Y), new(w.At.X - x, w.At.Y)];
    }
}

// The plan without dimension lines and mark-ups and the walls on it, prepared once for the clicks of a scan.
sealed class ScanSheet(Raster image, Calibration scale, PlanInk? ink, IProgress<string>? progress = null)
{
    // Up to four rooms at a time. Each result keeps its place, so the order of the work does not matter.
    public T[] Each<T>(int count, CancellationToken token, Func<int, T> work, bool quick = false)
    {
        var result = new T[count];
        int done = 0;
        try
        {
            Parallel.For(0, count, new() { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 1, 4), CancellationToken = token }, i =>
            {
                result[i] = work(i);
                if (!quick) progress?.Report($"{Interlocked.Increment(ref done)} of {count}");
            });
        }
        // The user sees the message of what went wrong, not that several rooms were worked on.
        catch (AggregateException e) { ExceptionDispatchInfo.Capture(e.InnerExceptions[0]).Throw(); }
        return result;
    }

    readonly double foot = RoomFinder.Scale(image, scale);
    // The colours of the page for a level of paper, those that only mark up the plan in one part of it, and the page without them.
    // Most parts leave out the same colours, and a picture of a page is large, so each picture is made once.
    readonly ConcurrentDictionary<int, Lazy<byte[]?>> colours = [];
    readonly ConcurrentDictionary<(int, int, int), Lazy<int>> parts = [];
    readonly ConcurrentDictionary<(int, int), Lazy<(Raster Plan, WallEvidence Walls)>> plans = [];
    // Feet across a part of the page whose clicks share one judgement of the colours.
    const double Part = 40;
    // Mark-ups are told by their colour around the click, so a black and white page is one part.
    readonly Lazy<bool> coloured = new(() =>
    {
        var p = image.Pixels;
        for (int i = 0; i < p.Length; i += 4)
            if (Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])) - Math.Min(p[i], Math.Min(p[i + 1], p[i + 2])) >= 40) return true;
        return false;
    });

    // Where the strips for the title block and the notes begin at the right and at the lower edge of the sheet, in page units.
    readonly Lazy<(double Right, double Bottom)> strips = new(() => (Strip(image, false), Strip(image, true)));
    // Whether an outline lies in one of them. Four units are a tenth of an inch on a sheet 24 inches wide.
    public bool Margin(Pt[] corners) => corners.All(c => c.X >= strips.Value.Right - 4) || corners.All(c => c.Y >= strips.Value.Bottom - 4);

    // A strip begins at a line in the last quarter of the sheet that is as long as the longest one, which is the frame of the sheet.
    static double Strip(Raster image, bool level)
    {
        int across = level ? image.Height : image.Width, along = level ? image.Width : image.Height, side = level ? 4 * image.Width : 4, gap = Math.Max(2, along / 500);
        double unit = image.Width / 1000.0;
        var pixels = image.Pixels;
        bool Ink(int p) => pixels[p] + pixels[p + 1] + pixels[p + 2] < 600;
        // The longest stroke on each line, with the small gaps of a drawn line and one pixel to either side.
        int[] start = new int[across], last = Enumerable.Repeat(int.MinValue / 2, across).ToArray(), from = new int[across], to = new int[across];
        for (int y = 0, p = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++, p += 4)
            {
                var (line, at) = level ? (y, x) : (x, y);
                if (line == 0 || line == across - 1 || !(Ink(p) || Ink(p - side) || Ink(p + side))) continue;
                if (at - last[line] > gap) start[line] = at;
                last[line] = at;
                if (at - start[line] > to[line] - from[line]) (from[line], to[line]) = (start[line], at);
            }
        // The edges of the picture are no lines of the drawing.
        var lines = Enumerable.Range(across / 200, across - across / 100).Where(l => to[l] - from[l] >= .75 * along).ToArray();
        if (lines.Length == 0) return double.MaxValue;
        int frame = lines.MaxBy(l => to[l] - from[l]);
        // Lines of the grid may be as long as each other, but walls and dimension lines run across them. Hardly any stroke crosses the edge of a title block.
        int Crossing(int line)
        {
            int count = 0, reach = (int)(4 * unit);
            bool before = false;
            for (int at = from[line]; at <= to[line]; at++)
            {
                bool now = true;
                for (int l = Math.Max(0, line - reach); now && l <= Math.Min(across - 1, line + reach); l++)
                    now = Ink(4 * (level ? l * image.Width + at : at * image.Width + l));
                if (now && !before) count++;
                before = now;
            }
            return count;
        }
        var first = lines.Where(l => l >= .75 * across && Math.Abs(from[l] - from[frame]) <= 15 * unit && Math.Abs(to[l] - to[frame]) <= 15 * unit)
            .Where(l => Crossing(l) <= 10).Take(1).ToArray();
        return first.Length == 0 ? double.MaxValue : first[0] / unit;
    }

    // The walls of the whole page as it is, to see where rooms may be.
    readonly Lazy<WallEvidence> page = new(() => new(image, RoomFinder.Scale(image, scale), 765));

    // How many of the four directions from a point end at a wall.
    public int Walled(Pt at) => page.Value.Around(at).Count(d => d > 0);

    // One point in the middle of each place with walls on all four sides, and the square feet between them.
    public List<(Pt At, double Area)> Enclosed(CancellationToken token)
    {
        double unit = image.Width / 1000.0, grid = 2 * foot / unit;
        int across = (int)(1000 / grid), down = (int)(1000 * image.Ratio / grid);
        var rows = Each(down, token, j => Enumerable.Range(0, across).Select(i => new Pt((i + .5) * grid, (j + .5) * grid))
            .Select(p => (At: p, Walls: page.Value.Around(p))).Where(p => p.Walls.All(d => d > 0)).ToArray(), true);
        int Round(double v) => (int)Math.Round(v * unit / foot);
        var found = new List<(double Left, double Right, double Top, double Bottom)>();
        var spots = new List<(Pt At, double Area)>();
        foreach (var g in rows.SelectMany(r => r).GroupBy(p => (Round(p.At.X - p.Walls[0]), Round(p.At.X + p.Walls[1]), Round(p.At.Y - p.Walls[2]), Round(p.At.Y + p.Walls[3])))
            .Where(g => g.Count() >= 4).OrderByDescending(g => g.Count()))
        {
            var a = g.First();
            var box = (Left: a.At.X - a.Walls[0], Right: a.At.X + a.Walls[1], Top: a.At.Y - a.Walls[2], Bottom: a.At.Y + a.Walls[3]);
            double Size((double Left, double Right, double Top, double Bottom) b) => Math.Max(0, b.Right - b.Left) * Math.Max(0, b.Bottom - b.Top);
            if (found.Any(f => Size((Math.Max(f.Left, box.Left), Math.Min(f.Right, box.Right), Math.Max(f.Top, box.Top), Math.Min(f.Bottom, box.Bottom))) > .5 * Math.Min(Size(f), Size(box)))) continue;
            found.Add(box);
            var middle = new Pt((box.Left + box.Right) / 2, (box.Top + box.Bottom) / 2);
            spots.Add((g.MinBy(p => p.At.Distance(middle)).At, Size(box) * unit * unit / (foot * foot)));
        }
        return spots;
    }

    // The scan does not see pale and thin walls that Find room follows. Only what is no wall for either is an opening.
    public Gap[] Openings(Pt[] corners, Gap[] gaps) => [.. gaps.SelectMany(g => page.Value.Bare(corners, g))];

    public (Raster Plan, WallEvidence Walls) At(Pt click, int paper)
    {
        // Small differences of the paper come from picture compression.
        paper = (paper + 23) / 24 * 24;
        double part = Part * foot * 1000 / image.Width;
        var (u, v) = ((int)(click.X / part), (int)(click.Y / part));
        var page = coloured.Value ? colours.GetOrAdd(paper, _ => new(() => PlanInk.Colours(image, foot, paper - 153))).Value : null;
        int over = page == null ? 0 : parts.GetOrAdd((paper, u, v), _ => new(() => PlanInk.MarkUps(image, page, new((u + .5) * part, (v + .5) * part), foot))).Value;
        var (plan, walls) = plans.GetOrAdd((paper, over), _ => new(() =>
        {
            var plan = PlanInk.Clean(image, foot, paper - 153, ink, page, over);
            return (plan, new(plan, foot, paper));
        })).Value;
        // What one click moves must not reach the next, or the outlines would depend on the order.
        return (plan, new(walls));
    }
}

sealed partial class WallEvidence
{
    // Page units from a point to the nearest wall face to the left, right, up and down, 0 where there is none within reach.
    internal double[] Around(Pt at)
    {
        double unit = width / 1000.0;
        int x = (int)(at.X * unit), y = (int)(at.Y * unit), reach = (int)(35 * Foot);
        double To(bool level, int way)
        {
            for (int d = 1; d < reach; d++)
            {
                int line = (level ? y : x) + way * d;
                if (line < 0 || line >= (level ? height : width)) return 0;
                if (Bit(level ? across : down, level ? acrossWords : downWords, line, (level ? x : y) / step)) return d / unit;
            }
            return 0;
        }
        return [To(false, -1), To(false, 1), To(true, -1), To(true, 1)];
    }

    // The parts of an opening at least as wide as the narrowest one of the scan where no wall is drawn.
    internal IEnumerable<Gap> Bare(Pt[] corners, Gap gap)
    {
        if (Place(corners, gap.Edge) is not { } e) return [gap];
        double unit = width / 1000.0, from = (e.Horizontal ? corners[gap.Edge].X : corners[gap.Edge].Y) * unit;
        int way = Math.Abs(from - e.From) <= Math.Abs(from - e.To) ? 1 : -1, cells = (int)((double)gap.Width * 4);
        // Quarter feet along the opening, from the corner the side starts at.
        var wall = Enumerable.Range(0, cells).Select(i => (int)(from + way * ((double)gap.Offset + (i + .5) / 4) * Foot))
            .Select(at => Along(e.Horizontal, e.Line, at - step, at + step, true).Walls > 0).ToArray();
        if (!wall.Contains(true)) return [gap];
        var left = new List<Gap>();
        for (int i = 0; i < cells; i++)
        {
            int start = i;
            while (i < cells && !wall[i]) i++;
            if (i - start >= 6) left.Add(gap with { Offset = gap.Offset + start / 4m, Width = (i - start) / 4m });
        }
        return left;
    }

    // The same walls, without what was moved or left out for another outline.
    internal WallEvidence(WallEvidence page)
    {
        (step, width, height, acrossWords, downWords, Foot) = (page.step, page.width, page.height, page.acrossWords, page.downWords, page.Foot);
        (across, down, acrossSide, downSide) = (page.across, page.down, page.acrossSide, page.downSide);
        (acrossInner, downInner, acrossPale, downPale) = (page.acrossInner, page.downInner, page.acrossPale, page.downPale);
        (pixels, limit, acrossRepeat, downRepeat) = (page.pixels, page.limit, page.acrossRepeat, page.downRepeat);
    }
}
