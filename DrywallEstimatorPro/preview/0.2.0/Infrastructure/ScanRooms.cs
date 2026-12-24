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
// left, and takes the outline of Find room where that has nothing to warn about.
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
        Space? Sure(IEnumerable<Pt> clicks)
        {
            foreach (var click in clicks)
            {
                if (Look(click) is not { } found) continue;
                var room = new Space(found.Corners, Area(found.Corners), []);
                if (found.Warning != null || room.Area == 0 || RoomWords.Apart(words, room.Corners, foot) != null) return null;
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
        bool Clash(Space a, Space b) => Common(a, b) > Overlap * Math.Min(a.Area, b.Area);
        // Find room gives level and upright sides only, so a scanned room of the same size with slanted sides stays as it is.
        bool Slanted(Space room) => scanned.Any(s => RoomFinder.Agree(s.Area, room.Area) && Common(s, room) > Replaced * s.Area && AngledRoom.NeedsAngles(s.Corners));
        var rooms = new List<Space>();
        // No room twice: what overlaps an outline that is already there is left out.
        void Add(IEnumerable<Space?> found)
        {
            foreach (var room in found)
                if (room != null && !rooms.Any(r => Clash(r, room)) && !Slanted(room) && !RoomWords.Outdoors(words, room.Corners)) rooms.Add(room);
        }
        bool Free(Pt at) => !rooms.Any(r => r.Contains(at));
        Add(sheet.Each(scanned.Count, token, i => Sure(RoomFinder.Clicks(scanned[i]).Take(1))));
        // Where the scan has a room of the same size a click was tried already.
        var places = sheet.Enclosed(token).Where(p => Free(p.At) && !scanned.Any(s => s.Contains(p.At) && RoomFinder.Agree(s.Area, (decimal)p.Area))).ToArray();
        Add(sheet.Each(places.Length, token, i => Sure([places[i].At])));
        // A name in a title, a schedule or a note has no walls around it. A room may be open to one side.
        var names = (words ?? []).Where(w => RoomWords.Title(w.Text) && sheet.Walled(w.At) >= 3).ToArray();
        var left = names.Where(n => Free(n.At)).ToArray();
        Add(sheet.Each(left.Length, token, i => Sure(Beside(left[i], foot))));
        int sure = rooms.Count;
        // The scan keeps its outline where Find room has none that is sure.
        var gone = scanned.Where(s => rooms.Take(sure).Sum(r => Common(s, r)) > Replaced * s.Area).ToList();
        rooms.AddRange(scanned.Except(gone));
        var why = RoomFinder.Doubts(image, scale, rooms.Skip(sure).ToList(), token, words, ink, sheet);
        var all = rooms.Select((room, i) =>
        {
            if (i >= sure)
                return (Room: room, Note: null, Doubt: why[i - sure] ?? (rooms.Take(sure).Any(r => Clash(r, room)) ? "Find room gives another outline that runs across it or lies inside it" : null), Loose: false);
            var before = gone.Where(s => Clash(s, room)).MaxBy(s => Common(s, room));
            if (before != null && before.Corners.SequenceEqual(room.Corners)) return (before, null, null, false);
            bool loose = before == null;
            string note = before == null ? "Added by Find room." : $"{before.Area:N0}" == $"{room.Area:N0}" ? "Outline from Find room."
                : $"Outline from Find room. Scan building has {before.Area:N0} sq ft here.";
            if (before != null && before.Area - rooms.Sum(r => Common(before, r)) is var rest && rest > Unclaimed * before.Area) note += $" About {rest:N0} sq ft of that is in no outline now.";
            // Rooms cut through in a section have names and walls on four sides too.
            if (loose) note += RoomWords.Named(words, room.Corners) ? " Check that it is on the floor plan and not in a section."
                : " No room name was recognised in it, so check that it is a room and not a balcony, a roof or a detail.";
            return (Room: room with { Gaps = sheet.Openings(room.Corners, openings(room.Corners)) }, Note: (string?)note, Doubt: (string?)null, Loose: loose);
        }).OrderByDescending(r => r.Room.Area).ToArray();
        return new([.. all.Select(r => r.Room)], [.. all.Select(r => r.Note)], [.. all.Select(r => r.Doubt)], [.. all.Select(r => r.Loose)],
            [.. names.Where(n => Free(n.At))]) { Scanned = scanned };
    }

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
    static IEnumerable<Pt> Beside(TextPiece w, double foot)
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
    readonly ConcurrentDictionary<(int, int, int), Lazy<(Raster, WallEvidence)>> parts = [];
    // Most parts come out the same, and a picture of a page is large.
    readonly List<(int Paper, Raster Plan, Lazy<(Raster Plan, WallEvidence Walls)> Both)> plans = [];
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
        var (u, v) = coloured.Value ? ((int)(click.X / part), (int)(click.Y / part)) : (0, 0);
        var (plan, walls) = parts.GetOrAdd((paper, u, v), _ => new(() =>
        {
            var plan = PlanInk.Clean(image, coloured.Value ? new((u + .5) * part, (v + .5) * part) : click, foot, paper - 153, ink);
            Lazy<(Raster Plan, WallEvidence Walls)>? same;
            lock (plans)
            {
                same = plans.Where(p => p.Paper == paper && (p.Plan == plan || p.Plan.Pixels.AsSpan().SequenceEqual(plan.Pixels))).Select(p => p.Both).FirstOrDefault();
                if (same == null) plans.Add((paper, plan, same = new(() => (plan, new(plan, foot, paper)))));
            }
            return same.Value;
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
