namespace Drywall;

public record RoomCandidate(Pt[] Corners, int Support)
{
    public int[] Unconfirmed { get; init; } = [];
    // What to check before trusting the outline, in plain language. Null when
    // the walls found on the drawing agree with it.
    public string? Warning { get; init; }
    // Square feet of the smallest corner Find room left out as walled off, or 0.
    internal double LeftOut { get; init; }
    // Width and depth in feet of a strip beside the outline that may belong to the room, or 0.
    internal (double Width, double Depth) Strip { get; init; }
    // Feet of a side beside a corner where nothing is drawn, or 0.
    internal double Open { get; init; }
    // Whether the only warning is a hint from the room names or an open corner. A scan shows such an outline all the same and marks it.
    internal bool Hint { get; init; }
}

public static class RoomFinder
{
    // Cost of choosing, and of passing over, a wall line, a heavy single line,
    // a light line and a pale line that lies on a wall. An outline that passes over more than three wall lines
    // has left the room and is refused.
    static readonly double[] Choice = [0, 1, 1.5, 1], Skip = [3, .3, .1, 1];
    const double MaxCost = 9.5, Heavy = 1.5, Light = .4;
    // With a drawing scale walls are looked up along the whole side, so lines
    // passed over near the click count for less, and a side costs this much
    // times the share of its length that has no wall.
    const double Passed = .4, Bare = 6;
    // Refused as a room: closets with a rod or shelves are at least 1.5 ft deep
    // and 2.5 to 3 ft wide, so what is narrower in feet or smaller in square feet
    // is a floor tile, a duct or the inside of a wall.
    const double Narrowest = 1.5, Smallest = 4;
    // Hardly ever a room: a bathtub takes 12 to 14 sq ft and a shower 9 to 15. Some
    // closets are as small, so it is asked and not refused.
    const double Small = 15;
    // Cast parallel rays from the clicked point and record every ink line they
    // cross, not only the first. A line repeated at one position across many
    // rays is a candidate side. Walls are drawn as double lines or fills and
    // heavier than furniture, fixtures, dimension strings and labels, so the
    // outline is the combination of candidate sides, each covered by ink along
    // at least 60% of its length, that uses wall lines and passes over as few
    // wall lines as possible. Light lines are used only when no outline can be
    // made from heavy lines. Without a drawing scale every threshold is in
    // pixels of the rendered page.
    public static RoomCandidate Find(Raster image, Pt seed) => Outline(image, seed, null, null, false);

    // Outlines are taken to be the same room when their areas are this close. A
    // strip beside an outline is asked about when it is a larger part of it.
    const decimal Same = .15m;
    // Share of an outline on walls that it needs to be trusted: when only one
    // method finds it, when it is clearly better than what the other method finds,
    // when the heavy and the pale lines give different outlines, and to replace an
    // outline of the same size with sides that follow no wall.
    const double Alone = .8, Clear = .87, Divided = .92, Sound = .95;
    // Taken off that share to compare two outlines: a side that follows no wall,
    // a wall inside, and a wall inside as long as a room. The better one must lead by this much.
    const double WeakSide = .1, WallInside = .15, RoomInside = .3, Lead = .1;
    // A wall this long in feet inside an outline is the wall of another room.
    const double RoomLong = 8;
    // Tubs and showers drawn with a rim or curb look like walls and take up to
    // this many square feet of a corner. Closets are as small, so it is asked.
    const double Fixture = 25;
    // Part of a scanned room that a strip or a closet beside it takes before it is mentioned.
    const decimal Beside = .05m;

    // With the page calibration the thresholds are in feet, an outline with a
    // wall running across its inside is never returned, and the outline is
    // compared with the room Scan building finds at the same point. Whatever
    // still looks doubtful is put in the warning. Pass the result of a scan of
    // this page at this scale to save scanning again, and the words printed on
    // the page to tell bathrooms and closets from bedrooms, and its lines to tell
    // dimension lines from walls.
    public static RoomCandidate Find(Raster image, Pt seed, Calibration scale, List<Space>? spaces = null, IReadOnlyList<TextPiece>? words = null,
        PlanInk? ink = null) => Find(image, seed, scale, spaces, words, ink, null);

    // A scan clicks in many rooms of one page and prepares the plan and its walls once for all of them.
    internal static RoomCandidate Find(Raster image, Pt seed, Calibration scale, List<Space>? spaces, IReadOnlyList<TextPiece>? words, PlanInk? ink, ScanSheet? sheet)
    {
        var room = Compare(image, seed, scale, spaces, words, ink, sheet);
        double area = (double)Geometry.Measure(room.Corners, true, scale);
        var notes = new List<string>();
        if (room.Warning != null) notes.Add(room.Warning);
        else if (RoomWords.Two(words, room.Corners) is { } names)
            notes.Add($"\"{names.Wet}\" and \"{names.Living}\" are both printed inside this outline. It may cover more than one room.");
        string? hint = notes.Count > 0 ? null : Named(words, room.Corners, area)
            ?? (room.Open > 0 ? $"No wall was found along about {room.Open:N0} ft of one side, beside a corner. If the room goes on there, trace the room instead." : null);
        if (hint != null) notes.Add(hint);
        if (area < Small) notes.Add($"This outline is only {area:N0} sq ft. Check that it is a whole room and not a tub, a shower, a shaft or part of a room.");
        if (room.LeftOut is > 0 and <= Fixture)
            notes.Add($"A corner of about {room.LeftOut:N0} sq ft is left out. If that is a tub or shower and not a separate space, trace the room instead.");
        // A smaller strip changes the room less than the two methods may differ.
        double strip = room.Strip.Width * room.Strip.Depth;
        if (strip >= (double)Same * area)
            notes.Add($"A strip of about {strip:N0} sq ft beside one side is left out. If it is a tub or shower, a counter or shelves of this room, trace the room instead.");
        return room with { Warning = notes.Count == 0 ? null : string.Join(" ", notes), Hint = hint != null && notes.Count == 1 };
    }

    // What the room names say against an outline, or null.
    static string? Named(IReadOnlyList<TextPiece>? words, Pt[] corners, double area) =>
        RoomWords.WithCloset(words, corners) is { } both ? $"\"{both.Closet}\" and \"{both.Living}\" are both printed inside this outline. If the closet has walls of its own, trace the two separately."
        : RoomWords.TooLarge(words, corners, area) is { } small ? $"\"{small}\" is printed inside this outline, but {area:N0} sq ft is far more than such a room usually has. Check every edge against the plan."
        : RoomWords.Cut(words, corners) is { } cut ? $"One side of this outline runs through the room name \"{cut}\", so a part of the room may be left out. Check that side or trace the room."
        : null;

    // One outline and what speaks for it.
    sealed record Reading(RoomCandidate Room, decimal Area, double Share, double Inside)
    {
        public bool Quiet => Room.Warning == null;
        public double Value => Share - (Inside >= RoomLong ? RoomInside : Inside >= WallEvidence.LongInside ? WallInside : 0) - (Room.Unconfirmed.Length > 0 ? WeakSide : 0);
    }

    static Reading Read(WallEvidence walls, RoomCandidate outline, Pt click, Calibration scale, IReadOnlyList<TextPiece>? words, bool passages = false)
    {
        var whole = Whole(walls, outline, click, words, passages);
        decimal area;
        try { area = Geometry.Measure(whole.Corners, true, scale); }
        catch (ArgumentException)
        {
            // Moving a side made the outline cross itself, so it stays as it was found.
            whole = walls.Check(outline);
            area = (decimal)walls.Size(whole.Corners);
        }
        return new(whole, area, walls.Share(whole.Corners), walls.Inside(whole.Corners));
    }

    // Existing walls are often drawn in pale lines beside heavy new ones, and
    // finishes and furniture in pale lines beside heavy walls. So an outline is
    // looked for without and with the pale lines, and the walls decide.
    static (Reading? Heavy, Reading? Light, ArgumentException? Refusal) Both(Raster image, Pt seed, double foot, WallEvidence walls, Calibration scale, IReadOnlyList<TextPiece>? words)
    {
        ArgumentException? refusal = null;
        Reading? Try(bool pale)
        {
            try { return Read(walls, Outline(image, seed, foot, walls, pale), seed, scale, words, true); }
            catch (ArgumentException e) { refusal = e; return null; }
        }
        return (Try(false), Try(true), refusal);
    }

    static Reading? Better(Reading? heavy, Reading? light) => heavy == null || light != null && light.Value > heavy.Value ? light : heavy;

    // No need to ask when the walls speak clearly for the shown outline: the other
    // one is a tub or a shaft, or has less support and would not be trusted alone.
    static bool Settled(Reading shown, Reading rejected) => shown.Quiet && shown.Share >= Clear
        && (rejected.Area < (decimal)Small || (!rejected.Quiet || rejected.Share < Alone) && shown.Value - rejected.Value >= Lead);

    static RoomCandidate Compare(Raster image, Pt seed, Calibration scale, List<Space>? spaces, IReadOnlyList<TextPiece>? words, PlanInk? ink, ScanSheet? sheet)
    {
        double foot = Scale(image, scale);
        int paper = Paper(image, seed);
        Raster plan;
        WallEvidence walls;
        if (sheet != null) (plan, walls) = sheet.At(seed, paper);
        else
        {
            plan = PlanInk.Clean(image, seed, foot, paper - 153, ink);
            walls = new WallEvidence(plan, foot, paper);
        }
        var (heavy, light, refusal) = Both(plan, seed, foot, walls, scale, words);
        if (plan != image && sheet == null && Better(heavy, light) is not { Quiet: true })
        {
            // Where lines were taken off and what is left is not clear, the outline with them may still follow the walls better.
            var raw = Both(image, seed, foot, walls, scale, words);
            (heavy, light) = (Better(heavy, raw.Heavy), Better(light, raw.Light));
        }
        var found = Better(heavy, light);
        bool divided = heavy == null || light == null || !Agree(heavy.Area, light.Area);
        Space? space = null;
        try { space = (spaces ?? BuildingScan.Detect(image, scale)).Where(s => s.Contains(seed)).OrderBy(s => s.Area).FirstOrDefault(); }
        catch (ArgumentException) { /* Find room stands on its own where the page cannot be scanned. */ }
        var scan = space == null ? null : Read(walls, new(space.Corners, walls.Weakest(space.Corners)), seed, scale, words, true);
        // What Check finds is kept behind the main warning.
        RoomCandidate Warn(Reading shown, string warning) =>
            shown.Room with { Warning = shown.Quiet ? warning : warning + " " + shown.Room.Warning };
        if (found == null)
            return scan == null ? throw refusal! : scan.Quiet && scan.Share >= Alone ? scan.Room
                : Warn(scan, "No clear rectangle around the click. This is the outline Scan building finds here. Check every edge.");
        // A larger outline with the wall of another room inside is several rooms
        // run together and says nothing about this one.
        bool joined = scan != null && scan.Inside >= RoomLong && scan.Area > found.Area && !Agree(found.Area, scan.Area);
        if (scan == null || joined)
        {
            string none = joined ? "Scan building only finds a larger outline here with a wall inside it" : "Scan building finds no room here to compare with";
            if (found.Share < Alone) return found.Quiet ? Warn(found, $"{none}, and parts of this outline do not follow walls. Check every edge.") : found.Room;
            if (!divided || found.Share >= Divided || !found.Quiet) return found.Room;
            var other = found == heavy ? light : heavy;
            return Warn(found, other == null ? $"{none}, and parts of this outline do not follow walls. Check every edge."
                : $"Other lines here give an outline of {other.Area:N0} sq ft instead of {found.Area:N0} sq ft (shown). Check every edge against the plan.");
        }
        // The two are the same room. The scan's outline is shown only when it follows the walls and the other does not.
        if (Agree(found.Area, scan.Area)) return !found.Quiet && scan.Quiet && scan.Share >= Sound ? scan.Room : found.Room;
        // The scan follows the walls around the whole room, Find room only the lines
        // near the click, so the scan is shown unless the walls speak clearly against
        // it. A tub or a shaft is not chosen over a room.
        bool useScan = found.Area < (decimal)Small != scan.Area < (decimal)Small ? found.Area < scan.Area : scan.Value >= found.Value - Lead;
        var (shown, rejected) = useScan ? (scan, found) : (found, scan);
        // Find room stops at the lines near the click, in a bathroom often at the tub or shower. A scanned outline with room for one more is not passed over in silence.
        bool bath = !useScan && RoomWords.Bathroom(words, shown.Room.Corners) && rejected.Area > shown.Area && rejected.Area - shown.Area <= (decimal)Fixture;
        if (Settled(shown, rejected))
            return !bath ? shown.Room : Warn(shown, $"Scan building has {rejected.Area - shown.Area:N0} sq ft more for this bathroom. If a tub, a shower or another part of the room is left out here, trace the room instead.");
        return Warn(shown, $"Two ways of finding this room disagree: {shown.Area:N0} sq ft (shown) and {rejected.Area:N0} sq ft. Check every edge against the plan.");
    }

    // An outline with the tubs, counters and shelves along its walls and, when asked, the passage to its door, and without
    // its closets, checked against the walls.
    static RoomCandidate Whole(WallEvidence walls, RoomCandidate room, Pt click, IReadOnlyList<TextPiece>? words, bool passages)
    {
        var (corners, width, depth) = walls.Complete(room.Corners, words);
        if (passages) corners = walls.WithPassages(corners, RoomWords.Use(words, corners));
        double left = walls.Doubtful(corners, room.LeftOut, RoomWords.Use(words, corners));
        (corners, double asked) = walls.WithoutClosets(corners, click, RoomWords.Use(words, corners));
        if (asked > 0 && (left == 0 || asked < left)) left = asked;
        return walls.Check(corners == room.Corners ? room : room with { Corners = corners, Support = walls.Weakest(corners) }) with { Strip = (width, depth), LeftOut = left, Open = walls.Open(corners) };
    }

    // For each room of a scan the reason to doubt its outline, in plain
    // language, or null. The outline is held against the walls on the drawing
    // and against what Find room gives for a click inside it.
    public static string?[] Doubts(Raster image, Calibration scale, List<Space> spaces, CancellationToken token = default, IReadOnlyList<TextPiece>? words = null) =>
        Doubts(image, scale, spaces, token, words, null, null);

    internal static string?[] Doubts(Raster image, Calibration scale, List<Space> spaces, CancellationToken token, IReadOnlyList<TextPiece>? words, PlanInk? ink, ScanSheet? sheet)
    {
        if (spaces.Count == 0) return [];
        double foot = Scale(image, scale);
        sheet ??= new(image, scale, ink);
        return sheet.Each(spaces.Count, token, n =>
        {
            var space = spaces[n];
            token.ThrowIfCancellationRequested();
            var clicks = Clicks(space);
            if (clicks.Length == 0) return "it is too thin to check";
            var (plan, walls) = sheet.At(clicks[0], Paper(image, clicks[0]));
            var room = walls.Check(new(space.Corners, 0));
            // The outline as Find room would show it, with a tub it stops at and without a closet it takes in.
            var whole = Read(walls, new(space.Corners, 0), clicks[0], scale, words);
            double share = walls.Share(space.Corners);
            var reasons = new List<string>();
            if (whole.Inside >= WallEvidence.LongInside) reasons.Add($"a wall about {whole.Inside:N0} ft long runs inside it, so it may be more than one room");
            if (room.Unconfirmed.Length > 0) reasons.Add($"{room.Unconfirmed.Length} of its {space.Corners.Length} sides {(room.Unconfirmed.Length == 1 ? "does" : "do")} not follow a wall");
            if (RoomWords.Apart(words, space.Corners, 1 / (double)scale.Factor) is { } names) reasons.Add($"\"{names.First}\" and \"{names.Second}\" are both printed inside it, so it may be more than one room");
            else if (RoomWords.WithCloset(words, space.Corners) is { } both) reasons.Add($"\"{both.Closet}\" and \"{both.Living}\" are both printed inside it, so it may take in a closet with walls of its own");
            else if (RoomWords.TooLarge(words, space.Corners, (double)space.Area) is { } small) reasons.Add($"\"{small}\" is printed inside it, but {space.Area:N0} sq ft is far more than such a room usually has");
            else if (RoomWords.Cut(words, space.Corners) is { } cut) reasons.Add($"one side runs through the room name \"{cut}\", so a part of the room may be left out");
            else if (reasons.Count == 0 && walls.Open(space.Corners) is > 0 and var open) reasons.Add($"no wall was found along about {open:N0} ft of one side, beside a corner, so the room may go on there");
            if (reasons.Count == 0 && share < WallEvidence.LeastShare) reasons.Add("much of its outline does not follow walls");
            if (space.Area < (decimal)Small) reasons.Add($"it is only {space.Area:N0} sq ft, which may be a tub, a shower or a shaft");
            decimal more = whole.Area - space.Area;
            if (Math.Abs(more) > Beside * space.Area)
                reasons.Add(more > 0 ? $"a strip of about {more:N0} sq ft beside it is left out, which may be a tub or shower, a counter or shelves" : $"about {-more:N0} sq ft of it may be a closet");
            Reading? found = null;
            foreach (var click in clicks.Take(3))
            {
                var (heavy, light, _) = Both(plan, click, foot, walls, scale, words);
                if ((found = Better(heavy, light)) != null) break;   // the next point may be clear of the lettering
            }
            if (found == null) { if (reasons.Count == 0 && share < Alone) reasons.Add("Find room gets no clear outline here and parts of this one do not follow walls"); }
            else if (!Agree(found.Area, space.Area) && (reasons.Count > 0 || !Settled(whole, found)))
                reasons.Add($"Find room gives {found.Area:N0} sq ft here instead of {space.Area:N0}");
            else if (reasons.Count == 0 && found.Room.LeftOut is > 0 and <= Fixture)
                reasons.Add($"a corner of about {found.Room.LeftOut:N0} sq ft is left out, which may be a tub or shower");
            return reasons.Count == 0 ? null : string.Join("; ", reasons);
        });
    }

    internal static bool Agree(decimal a, decimal b) => Math.Abs(a - b) <= Same * Math.Min(a, b);

    internal static double Scale(Raster image, Calibration scale)
    {
        double foot = image.Width / (1000 * (double)scale.Factor);
        // Below five pixels per foot a wall is about two pixels thick and cannot be told from a line.
        Rules.Require(foot >= 5, "Check calibration. The plan needs at least 5 pixels per foot.");
        return foot;
    }

    // Points well inside a room, the one furthest from its sides first.
    internal static Pt[] Clicks(Space space)
    {
        var p = space.Corners;
        double left = p.Min(c => c.X), top = p.Min(c => c.Y), across = p.Max(c => c.X) - left, down = p.Max(c => c.Y) - top;
        double Reach(Pt at) => Enumerable.Range(0, p.Length).Min(i =>
        {
            var (a, b) = (p[i], p[(i + 1) % p.Length]);
            double dx = b.X - a.X, dy = b.Y - a.Y;
            double t = Math.Clamp(((at.X - a.X) * dx + (at.Y - a.Y) * dy) / (dx * dx + dy * dy), 0, 1);
            return at.Distance(new(a.X + t * dx, a.Y + t * dy));
        });
        return Enumerable.Range(1, 9).SelectMany(i => Enumerable.Range(1, 9).Select(j => new Pt(left + across * i / 10, top + down * j / 10)))
            .Where(space.Contains).OrderByDescending(Reach).ToArray();
    }

    // The lightest pixel within a hairline's reach of the click, so a click on a line still gives the paper.
    static int Paper(Raster image, Pt seed)
    {
        int w = image.Width, h = image.Height;
        int x = (int)(seed.X * w / 1000), y = (int)(seed.Y * h / (1000 * image.Ratio));
        int reach = Math.Max(2, w / 1000), paper = 600;
        for (int v = Math.Max(0, y - reach); v <= Math.Min(h - 1, y + reach); v++)
        for (int u = Math.Max(0, x - reach); u <= Math.Min(w - 1, x + reach); u++)
        {
            int i = 4 * (v * w + u);
            paper = Math.Max(paper, image.Pixels[i] + image.Pixels[i + 1] + image.Pixels[i + 2]);
        }
        return paper;
    }

    static RoomCandidate Outline(Raster image, Pt seed, double? known, WallEvidence? walls, bool pale)
    {
        int w = image.Width, h = image.Height;
        int x = (int)(seed.X * w / 1000), y = (int)(seed.Y * h / (1000 * image.Ratio));
        int Sum(int u, int v)
        {
            int i = 4 * (v * w + u);
            return image.Pixels[i] + image.Pixels[i + 1] + image.Pixels[i + 2];
        }
        bool Dark(int u, int v) => Sum(u, v) < 510;
        Rules.Require(x > 0 && x < w - 1 && y > 0 && y < h - 1, "Click an empty part of the room.");
        if (Dark(x, y))
        {
            // A click on a hairline (dimension or grid line) moves to the clear pixel beside it.
            int reach = Math.Max(2, w / 1000);
            var clear = Enumerable.Range(1, reach).SelectMany(d => new[] { (x + d, y), (x - d, y), (x, y + d), (x, y - d) })
                .Where(p => p.Item1 > 0 && p.Item1 < w - 1 && p.Item2 > 0 && p.Item2 < h - 1 && !Dark(p.Item1, p.Item2)).Take(1).ToArray();
            Rules.Require(clear.Length == 1, "Click an empty part of the room.");
            (x, y) = clear[0];
        }
        // Ink is measured against the paper colour at the click, so tinted
        // rooms and grey wall fills are handled like black on white.
        int paper = Math.Max(Sum(x, y), 600);
        double Ink(int u, int v) => Math.Max(0, paper - Sum(u, v)) / 765.0;
        bool Mark(int u, int v) => Ink(u, v) > .2;
        int tolerance = Math.Max(2, w / 1500);
        int widest = Math.Max(8, w / 40);
        // Without a scale these two suit a 1/4" plan, about 30 pixels per foot.
        int pair = known is double p ? (int)Math.Max(4, p * .8) : Math.Max(6, w / 200);
        double spread = known is double d ? d * .4 : Math.Max(1, w / 300);
        // Heavy lines first; light lines only where the drawing has no heavy
        // lines near the click.
        var found = Choose(Heavy);
        if (found is not { } f0 || f0.Cost > MaxCost) found = Choose(Light);
        if (found is { } f1 && f1.Cost > MaxCost) found = null;
        Rules.Require(found != null, "No consistent rectangular boundary. Try a clear patch or trace manually.");
        var (l, r, t, b, k, _) = found!.Value;
        var (l2, r2, t2, b2) = (Face(false, l, 1, t, b), Face(false, r, -1, t, b), Face(true, t, 1, l, r), Face(true, b, -1, l, r));
        if (r2 - l2 >= 12 && b2 - t2 >= 12)
        {
            (l, r, t, b) = (l2, r2, t2, b2);
            k = Math.Min(Math.Min(Support(false, l, t, b), Support(false, r, t, b)), Math.Min(Support(true, t, l, r), Support(true, b, l, r)));
        }
        // The sides may have been the far faces of the walls around a duct.
        if (known is double u)
            Rules.Require(Math.Min(r - l, b - t) >= Narrowest * u && (double)(r - l) * (b - t) >= Smallest * u * u, "What is around the click is too small for a room. Click in the room itself or trace it manually.");
        // Corners walled off from the room are left out, which makes an L of an L-shaped room.
        var shape = new List<(int X, int Y)>();
        var cut = new List<(int Left, int Top, int Right, int Bottom)>();
        foreach (var (cx, cy, ox, oy) in new[] { (l, t, r, b), (r, t, l, b), (r, b, l, t), (l, b, r, t) })
        {
            if (walls?.Corner(cx, cy, ox, oy, x, y) is not { } n) { shape.Add((cx, cy)); continue; }
            var area = (Left: Math.Min(cx, n.X), Top: Math.Min(cy, n.Y), Right: Math.Max(cx, n.X), Bottom: Math.Max(cy, n.Y));
            // The room must still be 2.5 ft wide between two of them.
            double gap = 2.5 * walls.Foot;
            if (cut.Any(c => area.Left - gap < c.Right && area.Right + gap > c.Left && area.Top - gap < c.Bottom && area.Bottom + gap > c.Top))
            { shape.Add((cx, cy)); continue; }
            cut.Add(area);
            // Clockwise from the top left: the first and third corners are reached along an upright side.
            shape.AddRange(cx == l == (cy == t) ? [(cx, n.Y), n, (n.X, cy)] : [(n.X, cy), n, (cx, n.Y)]);
        }
        // The share of ink stated for every edge holds for the new edges too, doors included.
        if (cut.Count > 0)
            k = shape.Select((a, i) => (A: a, B: shape[(i + 1) % shape.Count])).Min(e => e.A.Y == e.B.Y
                ? Support(true, e.A.Y, Math.Min(e.A.X, e.B.X), Math.Max(e.A.X, e.B.X))
                : Support(false, e.A.X, Math.Min(e.A.Y, e.B.Y), Math.Max(e.A.Y, e.B.Y)));
        return new(shape.Select(q => new Pt((q.X + .5) * 1000 / w, (q.Y + .5) * 1000 * image.Ratio / h)).ToArray(), k)
        { LeftOut = cut.Count == 0 ? 0 : cut.Min(c => (double)(c.Right - c.Left) * (c.Bottom - c.Top)) / (walls!.Foot * walls.Foot) };

        // Move a side to the face of its wall nearest the room: to a separate
        // face line just inside the chosen line (a window or a double wall), or
        // to the dark outline of a grey filled wall. A uniform stroke keeps its
        // centre.
        int Face(bool horizontal, int line, int inward, int from, int to)
        {
            int band = Math.Max(3, pair * 3 / 5);
            int size = horizontal ? h : w;
            (int Cover, double Ink) Profile(int at)
            {
                int covered = 0; double ink = 0;
                for (int i = 0; i < 100; i++)
                {
                    int along = from + (int)((to - from) * (i + .5) / 100);
                    double v = horizontal ? Ink(along, at) : Ink(at, along);
                    if (v > .2) covered++;
                    ink += v;
                }
                return (covered, ink / 100);
            }
            var cover = new int[2 * band + 1];
            var ink = new double[2 * band + 1];
            for (int o = -band; o <= band; o++)
            {
                int at = line - inward * o;
                if (at < 0 || at >= size) continue;
                (cover[o + band], ink[o + band]) = Profile(at);
            }
            int first = Array.FindIndex(cover, c => c >= 60);
            if (first < 0) return line;
            int last = first;
            while (last + 1 < cover.Length && cover[last + 1] >= 60) last++;
            // With a scale, ink over two inches thick is a solid wall, not a stroke: take its inside edge.
            int Position(int a, int c) => line - inward * ((known is double f && c - a + 1 > f / 6 ? a : (a + c) / 2) - band);
            if (last < band) return Position(first, last);
            double peak = 0;
            for (int i = first; i <= last; i++) peak = Math.Max(peak, ink[i]);
            int edge = first;
            while (edge + 1 <= last && ink[edge + 1] >= peak / 2) edge++;
            if (edge >= last) return known == null ? line : Position(first, last);
            double rest = 0;
            for (int i = edge + 1; i <= last; i++) rest += ink[i];
            rest /= last - edge;
            return rest < peak / 2 && ink[first] >= peak / 2 ? Position(first, edge) : line;
        }

        // Ink lines crossed by one ray, in order of distance from the start:
        // centre, total ink weight (pixels of full black) and whether a second
        // line or a solid fill backs it within a wall thickness.
        List<(int Pos, double Weight, bool Wall)> Crossings(bool horizontal, int cross, int step, int limit)
        {
            var runs = new List<(int Start, int End, double Weight)>();
            int size = horizontal ? w : h;
            int pos = horizontal ? x : y;
            int end = Math.Clamp(pos + step * limit, 0, size - 1);
            while (pos != end)
            {
                int u = horizontal ? pos : cross, v = horizontal ? cross : pos;
                if (!Mark(u, v)) { pos += step; continue; }
                int start = pos;
                double weight = 0;
                while (pos != end && Mark(horizontal ? pos : cross, horizontal ? cross : pos))
                {
                    weight += Ink(horizontal ? pos : cross, horizontal ? cross : pos);
                    pos += step;
                }
                runs.Add((start, pos - step, weight));
                if (Math.Abs(pos - start) > widest) break;
            }
            var found = new List<(int, double, bool)>();
            for (int i = 0; i < runs.Count; i++)
            {
                var r = runs[i];
                int length = Math.Abs(r.End - r.Start) + 1;
                bool solid = length > widest || r.Weight >= 3.5;
                bool backed = i + 1 < runs.Count && Math.Abs(runs[i + 1].Start - r.End) <= pair && runs[i + 1].Weight >= Light;
                found.Add((length > widest ? r.Start : (r.Start + r.End) / 2, r.Weight, solid || backed));
            }
            return found;
        }

        // Positions where at least a quarter of the rays cross a line, nearest
        // first. Class 0 is a wall line (backed by a second face or a fill),
        // 1 a heavy single line, 2 a light line, 3 a pale line on a wall.
        List<(int Pos, int Kind)> Lines(bool horizontal, int step, double weight)
        {
            const int rays = 25;
            int limit = Math.Max(w, h);
            var hits = new List<(int Pos, int Ray, bool Wall, double Weight)>();
            int counted = 0;
            for (int k = 0; k < rays; k++)
            {
                int cross = (horizontal ? y : x) + (int)Math.Round((k - rays / 2) * spread);
                if (cross <= 0 || cross >= (horizontal ? h : w) - 1) continue;
                counted++;
                foreach (var c in Crossings(horizontal, cross, step, limit))
                    if (c.Weight >= weight || pale && c.Weight >= Light && walls?.On(!horizontal, c.Pos, cross) == true) hits.Add((c.Pos, k, c.Wall, c.Weight));
            }
            int origin = horizontal ? x : y;
            var lines = new List<(int Pos, int Kind)>();
            foreach (var group in Cluster(hits.OrderBy(t => Math.Abs(t.Pos - origin)).ToList()))
            {
                int count = group.Select(t => t.Ray).Distinct().Count();
                if (count < Math.Max(4, counted / 4)) continue;
                int at = (int)Math.Round(group.Average(t => t.Pos));
                if ((step < 0 ? at >= origin : at <= origin) || lines.Any(l => l.Pos == at)) continue;
                int kind = group.Count(t => t.Wall) * 2 >= group.Count ? 0 : group.Average(t => t.Weight) >= 1.5 ? 1 : 2;
                if (weight == Heavy && group.Average(t => t.Weight) < Heavy) kind = 3;
                lines.Add((at, kind));
            }
            return lines.OrderBy(l => Math.Abs(l.Pos - origin)).Take(10).ToList();
        }

        IEnumerable<List<(int Pos, int Ray, bool Wall, double Weight)>> Cluster(List<(int Pos, int Ray, bool Wall, double Weight)> hits)
        {
            var used = new bool[hits.Count];
            for (int i = 0; i < hits.Count; i++)
            {
                if (used[i]) continue;
                var group = new List<(int Pos, int Ray, bool Wall, double Weight)>();
                for (int j = i; j < hits.Count; j++)
                    if (!used[j] && Math.Abs(hits[j].Pos - hits[i].Pos) <= tolerance) { used[j] = true; group.Add(hits[j]); }
                yield return group;
            }
        }

        int Support(bool horizontal, int line, int from, int to)
        {
            int supported = 0;
            for (int i = 0; i < 100; i++)
            {
                int along = from + (int)((to - from) * (i + .5) / 100);
                for (int j = Math.Max(0, line - tolerance); j <= Math.Min((horizontal ? h : w) - 1, line + tolerance); j++)
                {
                    if (!(horizontal ? Mark(along, j) : Mark(j, along))) continue;
                    supported++;
                    break;
                }
            }
            return supported;
        }

        // Try the nearest few lines on each side together. A valid outline has
        // ink along at least 60% of every side. Prefer outlines whose sides are
        // wall lines (backed by a second face or a fill) and that do not pass
        // over a wall line, which would mean leaving the room. Lighter lines
        // passed over are furniture, fixtures, labels or dimension strings.
        (int Left, int Right, int Top, int Bottom, int Support, double Cost)? Choose(double weight)
        {
            var sides = new[] { Lines(true, -1, weight), Lines(true, 1, weight), Lines(false, -1, weight), Lines(false, 1, weight) };
            if (sides.Any(s => s.Count == 0)) return null;
            var cache = new Dictionary<(int, int, int, int), int>();
            int Cached(int side, int line, int from, int to)
            {
                if (!cache.TryGetValue((side, line, from, to), out int value))
                    cache[(side, line, from, to)] = value = Support(side >= 2, line, from, to);
                return value;
            }
            double Cost(int side, int index)
            {
                double cost = Choice[sides[side][index].Kind];
                for (int i = 0; i < index; i++) cost += Skip[sides[side][i].Kind];
                return cost;
            }
            (int, int, int, int, int, double)? best = null;
            double lowest = double.MaxValue;
            // The narrowest closets are 18 inches deep. Floor tiles and ducts are smaller.
            int narrow = known is double q ? (int)Math.Max(12, q * Narrowest) : 12;
            for (int a = 0; a < sides[0].Count; a++)
            for (int b = 0; b < sides[1].Count; b++)
            {
                int left = sides[0][a].Pos, right = sides[1][b].Pos;
                if (right - left < narrow) continue;
                for (int c = 0; c < sides[2].Count; c++)
                for (int d = 0; d < sides[3].Count; d++)
                {
                    int top = sides[2][c].Pos, bottom = sides[3][d].Pos;
                    if (bottom - top < narrow || known is double z && (double)(right - left) * (bottom - top) < Smallest * z * z) continue;
                    double cost = Cost(0, a) + Cost(1, b) + Cost(2, c) + Cost(3, d);
                    if (walls != null) cost *= Passed;
                    if (cost >= lowest) continue;
                    int support = Math.Min(Math.Min(Cached(0, left, top, bottom), Cached(1, right, top, bottom)),
                        Math.Min(Cached(2, top, left, right), Cached(3, bottom, left, right)));
                    if (support < 60) continue;
                    if (walls != null)
                    {
                        cost += Bare * (4 - walls.Side(false, left, top, bottom) - walls.Side(false, right, top, bottom)
                            - walls.Side(true, top, left, right) - walls.Side(true, bottom, left, right));
                        if (cost >= lowest || walls.Crossed(left, right, top, bottom)) continue;
                    }
                    lowest = cost;
                    best = (left, right, top, bottom, support, cost);
                }
            }
            return best;
        }
    }
}
