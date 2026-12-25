namespace Drywall;

sealed partial class WallEvidence
{
    readonly byte[] pixels;
    readonly int limit;
    // Lines of tiles, floor boards, treads or shading: five or more in a row at one spacing.
    readonly ulong[] acrossRepeat, downRepeat;

    // Marks lines that are one of at least five at an equal distance, with
    // paper between them. Drawn at fractions of a pixel, so each may be one off.
    ulong[] Repeated(ulong[] ink, int lines, int words)
    {
        var found = new ulong[ink.Length];
        int near = Math.Max(4, (int)(Foot * .2)), far = (int)(Foot * 1.35);
        ulong Ink(int line, int i) => line < 0 || line >= lines ? 0 : ink[line * words + i];
        ulong Soft(int line, int i) => Ink(line - 1, i) | Ink(line, i) | Ink(line + 1, i);
        for (int i = 0; i < words; i++)
        for (int line = 0; line < lines; line++)
        {
            ulong start = ink[line * words + i];
            if (start == 0) continue;
            for (int d = near; d <= far && line + 4 * d - 4 < lines; d++)
            {
                ulong row = start & Ink(line + d, i);
                if (row == 0) continue;
                row &= Soft(line + 2 * d, i) & Soft(line + 3 * d, i) & Soft(line + 4 * d, i);
                if (row == 0) continue;
                // Paper halfway and at a third, or this is every second or third line of a closer row.
                for (int k = 0; k < 4; k++) row &= ~(Ink(line + k * d + d / 2, i) | (d < 3 * near ? 0 : Ink(line + k * d + d / 3, i)));
                if (row == 0) continue;
                for (int k = 0; k < 5; k++)
                for (int e = -1; e <= 1; e++)
                    if (line + k * d + e is >= 0 and var at && at < lines) found[at * words + i] |= row & ink[at * words + i];
            }
        }
        return found;
    }

    // One pixel, given along and across the lines of an axis.
    bool Dark(bool horizontal, int along, int line)
    {
        var (x, y) = horizontal ? (along, line) : (line, along);
        if (x < 0 || y < 0 || x >= width || y >= height) return false;
        int i = 4 * (y * width + x);
        return pixels[i] + pixels[i + 1] + pixels[i + 2] < limit;
    }
    double Ink(bool horizontal, int along, int line)
    {
        var (x, y) = horizontal ? (along, line) : (line, along);
        if (x < 0 || y < 0 || x >= width || y >= height) return 0;
        int i = 4 * (y * width + x);
        return Math.Max(0, limit + 153 - pixels[i] - pixels[i + 1] - pixels[i + 2]) / 765.0;
    }
    // Share of a stretch of one line, within a pixel or so of it, that is inked.
    double Inked(bool horizontal, int line, int from, int to, int near)
    {
        if (to < from) (from, to) = (to, from);
        int total = 0, on = 0;
        for (int at = from; at <= to; at++)
        {
            total++;
            for (int k = -near; k <= near; k++) if (Dark(horizontal, at, line + k)) { on++; break; }
        }
        return total == 0 ? 0 : (double)on / total;
    }
    bool Bit(ulong[] bits, int words, int line, int cell) =>
        line >= 0 && cell >= 0 && cell < words * 64 && (line + 1) * words <= bits.Length && (bits[line * words + (cell >> 6)] >> (cell & 63) & 1) != 0;
    // Share of a stretch on wall faces within a pixel or two of the line, and whether both its ends are.
    (double Share, bool Ends) Faced(bool horizontal, int line, int from, int to, int near)
    {
        var bits = horizontal ? acrossSide : downSide; int words = horizontal ? acrossWords : downWords;
        if (to < from) (from, to) = (to, from);
        int total = 0, on = 0; bool first = false, last = false;
        for (int c = (from + step - 1) / step; c * step <= to; c++)
        {
            total++; bool wall = false;
            for (int k = -near; k <= near && !wall; k++) wall = Bit(bits, words, line + k, c);
            if (wall) on++;
            if (total <= 2) first |= wall;
            last = wall;
        }
        return (total == 0 ? 0 : (double)on / total, first && last);
    }

    // A strip beyond one side of an outline that walls close on its other three
    // sides: a tub, a shower, a counter or shelves, unless the side is a wall.
    internal sealed record Strip(int Side, bool Horizontal, int Out, int From, int To, int Line, int Far, bool First, bool Last)
    {
        // Share of the front that is inked, and the longest gap in feet in the walls at its two ends.
        public double Front, GapFirst, GapLast;
        public double Width(double foot) => (To - From) / foot;
        public double Depth(double foot) => Math.Abs(Far - Line) / foot;
    }

    // Longest stretch without ink along a line, in pixels.
    int Gap(bool horizontal, int line, int from, int to, int near)
    {
        if (to < from) (from, to) = (to, from);
        int run = 0, longest = 0;
        for (int at = from; at <= to; at++)
        {
            bool on = false;
            for (int k = -near; k <= near && !on; k++) on = Dark(horizontal, at, line + k);
            longest = Math.Max(longest, run = on ? 0 : run + 1);
        }
        return longest;
    }

    // From a face outward: how thick its own stroke is, and how far off the next
    // line beside it runs, or 0. A solid wall is one thick stroke.
    (int Own, int Next, double Cover) Behind(bool horizontal, int line, int o, int from, int to, double least)
    {
        int own = 0, start = -Math.Max(1, (int)(Foot * .05));
        while (own < Foot * 1.35 && (own <= -start || Inked(horizontal, line + o * own, from, to, 0) >= .5)) own++;
        if (Inked(horizontal, line, from, to, 1) < .5) own = 0;
        for (int d = own + Math.Max(2, (int)(Foot * .08)); d <= Foot * 1.35; d++)
        {
            double cover = Inked(horizontal, line + o * d, from, to, 1);
            if (cover < least) continue;
            double next = Inked(horizontal, line + o * (d + 1), from, to, 1);
            return next > cover ? (own, d + 1, next) : (own, d, cover);
        }
        return (own, 0, 0);
    }

    double Mean(bool horizontal, int line0, int line1, int from, int to)
    {
        double sum = 0; int n = 0;
        for (int l = Math.Min(line0, line1); l <= Math.Max(line0, line1); l++)
            for (int x = from; x <= to; x += 3) { sum += Ink(horizontal, x, l); n++; }
        return n == 0 ? 0 : sum / n;
    }

    internal List<Strip> Strips(Pt[] corners)
    {
        var found = new List<Strip>();
        double turn = Twice(corners);
        int reach = (int)(4.3 * Foot), least = (int)(.9 * Foot), near = Math.Max(1, (int)(Foot * .05));
        for (int i = 0; i < corners.Length; i++)
        {
            if (Place(corners, i) is not { } e || e.To - e.From < 2.2 * Foot) continue;
            var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
            // The outside is on the left hand of a walk around the room in the direction of the page's Y axis.
            int o = e.Horizontal ? (b.X > a.X) == turn > 0 ? -1 : 1 : (b.Y > a.Y) == turn > 0 ? 1 : -1;
            // Walls that run on from the side, square to it, for at least a foot.
            var faces = new List<(int First, int Last, int Depth)>();
            for (int x = e.From - (int)(.2 * Foot); x <= e.To + (int)(.2 * Foot); x++)
            {
                int depth = 0, on = 0, n = 0;
                for (int d = (int)(.45 * Foot) / step * step; d <= reach; d += step)
                {
                    n++;
                    if (Bit(e.Horizontal ? downSide : acrossSide, e.Horizontal ? downWords : acrossWords, x, (e.Line + o * d) / step)) on++;
                    if (on >= .85 * n) depth = d;
                    else if (n > 4 && on < .6 * n) break;
                }
                if (depth < least) continue;
                // Neighbouring pixels are one stroke.
                if (faces.Count > 0 && x - faces[^1].Last <= 2) faces[^1] = (faces[^1].First, x, Math.Max(faces[^1].Depth, depth));
                else faces.Add((x, x, depth));
            }
            // Of the lines near either end of the side the closest is its own wall; the rest are the other faces of it.
            foreach (int end in new[] { e.From, e.To })
            {
                int Off((int First, int Last, int Depth) face) => Math.Max(0, Math.Max(face.First - end, end - face.Last));
                var close = faces.Where(face => Off(face) <= .2 * Foot).OrderBy(Off).Skip(1).ToList();
                faces.RemoveAll(close.Contains);
            }
            var taken = new List<(int From, int To)>();
            for (int f = 0; f + 1 < faces.Count; f++)
            for (int g = faces.Count - 1; g > f; g--)
            {
                int x1 = faces[f].Last, x2 = faces[g].First;
                if (x2 - x1 < 2.2 * Foot || taken.Any(t => x1 < t.To && x2 > t.From)) continue;
                int far = -1, deepest = Math.Min(Math.Min(faces[f].Depth, faces[g].Depth) + (int)(.35 * Foot), reach);
                for (int d = least; d <= deepest && far < 0; d++)
                    if (Faced(e.Horizontal, e.Line + o * d, x1 + step, x2 - step, 1) is { Share: >= .9, Ends: true }) far = d;
                if (far < 0) continue;
                // A wall between the two that runs from the side to the far wall makes it two strips.
                if (Enumerable.Range(f + 1, g - f - 1).Any(m => faces[m].First - x1 > Foot && x2 - faces[m].Last > Foot
                    && Gap(!e.Horizontal, faces[m].First, e.Line + o * (int)(.5 * Foot), e.Line + o * (far - 2), near) < Foot * .15)) continue;
                taken.Add((x1, x2));
                var s = new Strip(i, e.Horizontal, o, x1, x2, e.Line, e.Line + o * far, Math.Abs(x1 - e.From) < .25 * Foot, Math.Abs(x2 - e.To) < .25 * Foot);
                int from = x1 + 3, to = x2 - 3;
                s.Front = Inked(s.Horizontal, s.Line, from, to, near);
                s.GapFirst = Gap(!s.Horizontal, x1, s.Line, s.Far, near) / Foot;
                s.GapLast = Gap(!s.Horizontal, x2, s.Line, s.Far, near) / Foot;
                found.Add(s);
            }
        }
        return found;
    }

    // How the wall along one line is drawn: how thick it is and how dark between its faces.
    (double Thick, double Tone, bool Whole) Build(bool horizontal, int line, int o, int from, int to)
    {
        var (own, next, cover) = Behind(horizontal, line, o, from, to, .5);
        int inset = Math.Min((int)(Foot * .5), (to - from) / 4);
        if (own > Foot * .2) return (own / Foot, Mean(horizontal, line, line + o * (own - 1), from + inset, to - inset), true);
        if (next == 0) return (0, 0, false);
        return (next / Foot, Mean(horizontal, line + o * (own + 1), line + o * (next - 2), from + inset, to - inset), cover >= .95);
    }

    // Whether the front of a strip is something standing against the walls and not
    // a wall itself. A wall breaks the faces of the walls it meets. The rim of a
    // tub or the edge of a counter is drawn from wall to wall without touching
    // them, and is not as thick or as dark as the walls of the room.
    bool Stands(Strip s, RoomUse use)
    {
        if (s.Front < .9 || s.GapFirst >= .12 || s.GapLast >= .12) return false;
        int o = s.Out, from = s.From + 3, to = s.To - 3;
        var front = Build(s.Horizontal, s.Line, o, from, to);
        // Short pieces of wall at the ends with nothing between them hold a closet door.
        if (front.Thick == 0) return !Stub(s, s.From, 1) && !Stub(s, s.To, -1);
        if (front.Thick < .2) return true;
        double tone = 1;
        foreach (var (at, side) in new[] { (s.From, -1), (s.To, 1) })
        {
            var wall = Build(!s.Horizontal, at, side, Math.Min(s.Line, s.Far) + 3, Math.Max(s.Line, s.Far) - 3);
            if (wall.Thick == 0) continue;
            if (use is not (RoomUse.Wet or RoomUse.Service) && front.Whole && Math.Abs(wall.Thick - front.Thick) < .07 && Math.Abs(wall.Tone - front.Tone) < .15) return false;
            tone = Math.Min(tone, wall.Tone);
        }
        return front.Tone < .12 || front.Tone < .6 * tone;
    }

    // Smaller than any bedroom: building codes ask for 70 sq ft or more.
    const double Bedroom = 70;

    // Whether a strip has the size of a tub or a shower, 2.5 ft or more wide and 2 ft or more deep, while the walls at both its ends run on
    // past the front without a break and most of the front is thinner than any wall. A short piece of wall in that front
    // may hold the glass of a shower as well as the door of a closet, so it is asked about where the room is too
    // small for a bedroom.
    bool Bay(Strip s, double w, double d) => w >= 2.5 && d >= 2 && s.Front >= .9 && s.GapFirst < .12 && s.GapLast < .12
        && Build(s.Horizontal, s.Line, s.Out, s.From + 3, s.To - 3) is { Thick: < .28, Tone: < .5 };

    // A second line at the thickness of a wall beside one end of the front that does not run on to its middle.
    bool Stub(Strip s, int end, int inward)
    {
        int third = (s.To - s.From) / 3, near = Math.Max(1, (int)(Foot * .05));
        for (int d = (int)(Foot * .2); d <= Foot * .8; d++)
        for (int k = -1; k <= 1; k += 2)
        {
            int line = s.Line + s.Out * k * d;
            if (Inked(s.Horizontal, line, end + inward * 3, end + inward * (int)(Foot * .3), 1) >= .9
                && Inked(s.Horizontal, line, s.From + third, s.To - third, near) < .3) return true;
        }
        return false;
    }

    // Fronts of strips an outline was moved past, with what is drawn within a wall thickness behind them.
    readonly HashSet<(bool Horizontal, int Low, int High, int From, int To)> moved = [];

    // Bathtubs, shower trays, counters and shelves have one or two lines from
    // wall to wall in front, which look like the wall of a smaller room. The side
    // of the outline that stops there is moved to the wall behind. Closets are
    // built the same way in front of a bedroom but are not part of it, so where
    // nothing says which it is the strip is left out and its size is returned.
    public (Pt[] Corners, double Width, double Depth) Complete(Pt[] corners, IReadOnlyList<TextPiece>? words)
    {
        double width = 0, depth = 0;
        for (int round = 0; round < 3; round++)
        {
            var use = RoomWords.Use(words, corners);
            if (use == RoomUse.Living) break;
            Pt[]? larger = null;
            (width, depth) = (0, 0);
            foreach (var s in Strips(corners))
            {
                double w = s.Width(Foot), d = s.Depth(Foot);
                bool whole = s.First && s.Last;
                if (d < 1.2 || !Stands(s, use))
                {
                    if (whole && Bay(s, w, d) && (use == RoomUse.Wet || use == RoomUse.Unknown && Size(corners) < Bedroom) && w * d > width * depth) (width, depth) = (w, d);
                    continue;
                }
                // A bedroom is wider than this, so what fills the end of a narrower room is no closet of it.
                if (whole && (w <= 6.6 || d < 1.8 || use != RoomUse.Unknown) || use == RoomUse.Wet && w >= 2.5)
                {
                    larger = Moved(corners, s.Side, s.Horizontal, s.From, s.To, s.Far, s.First, s.Last);
                    int behind = s.Line + s.Out * (int)(.8 * Foot), before = s.Line - s.Out * Math.Max(2, (int)(.1 * Foot));
                    moved.Add((s.Horizontal, Math.Min(behind, before), Math.Max(behind, before), s.From, s.To));
                    break;
                }
                if (w * d > width * depth) (width, depth) = (w, d);
            }
            if (larger == null) break;
            corners = larger;
        }
        return (corners, width, depth);
    }

    // The outline with part of one side moved to another line, outward for a strip and inward for a closet.
    Pt[] Moved(Pt[] corners, int side, bool horizontal, int from, int to, int line, bool first, bool last)
    {
        double unit = width / 1000.0;
        int j = (side + 1) % corners.Length;
        var (a, b) = (corners[side], corners[j]);
        bool forward = horizontal ? b.X > a.X : b.Y > a.Y;
        double Along(Pt p) => horizontal ? p.X : p.Y;
        double old = horizontal ? a.Y : a.X, far = (line + .5) / unit;
        Pt At(double along, double across) => horizontal ? new(along, across) : new(across, along);
        var (p, q) = forward ? ((from + .5) / unit, (to + .5) / unit) : ((to + .5) / unit, (from + .5) / unit);
        if (!forward) (first, last) = (last, first);
        var bay = new List<Pt>();
        if (first) bay.Add(At(Along(a), far)); else bay.AddRange([a, At(p, old), At(p, far)]);
        if (last) bay.Add(At(Along(b), far)); else bay.AddRange([At(q, far), At(q, old), b]);
        var result = new List<Pt>();
        for (int k = 0; k < corners.Length; k++) { if (k == side) result.AddRange(bay); else if (k != j) result.Add(corners[k]); }
        return Tidy(result);
    }

    // Without points that repeat or lie on the line between their neighbours.
    Pt[] Tidy(List<Pt> points)
    {
        double near = 500.0 / width;
        for (int i = 0; i < points.Count && points.Count > 4;)
        {
            var (a, b, c) = (points[(i + points.Count - 1) % points.Count], points[i], points[(i + 1) % points.Count]);
            bool flat = Math.Abs(a.X - b.X) < near && Math.Abs(b.X - c.X) < near || Math.Abs(a.Y - b.Y) < near && Math.Abs(b.Y - c.Y) < near;
            if (!flat && a.Distance(b) >= near) { i++; continue; }
            points.RemoveAt(i);
            i = Math.Max(0, i - 1);
        }
        return points.ToArray();
    }

    // Beside a closet or a bathroom a bedroom often runs on to its door as a passage 2.2 to 5.5 ft wide.
    // Where a side stops short of a corner, with nothing drawn across the opening, not even the stub that
    // holds a door frame, while the wall round the corner runs straight on, the outline is taken
    // on to the wall at the end of the passage.
    internal Pt[] WithPassages(Pt[] corners, RoomUse use)
    {
        for (int round = 0; round < 2; round++)
        {
            Pt[]? larger = null;
            for (int i = 0; i < corners.Length && larger == null; i++)
                larger = Passage(corners, i, true, use) ?? Passage(corners, i, false, use);
            if (larger == null) break;
            corners = larger;
        }
        return corners;
    }

    // Feet along one side, from a corner that points out of the room, where no wall is drawn and not even the stub that holds a door frame, or 0.
    // The room may run on there to its door. Up to 3 ft may be the door itself.
    internal double Open(Pt[] corners)
    {
        double unit = width / 1000.0, longest = 0;
        int n = corners.Length, band = (int)Math.Max(2, Foot * .2);
        int Feet(double feet) => (int)(feet * Foot);
        for (int side = 0; side < n; side++)
        foreach (bool first in new[] { true, false })
        {
            Pt corner = corners[first ? side : (side + 1) % n], other = corners[first ? (side + 1) % n : side], next = corners[first ? (side + n - 1) % n : (side + 2) % n];
            if (Place(corners, side) is not { } e || ends.Any(m => m == (e.Horizontal, e.Line, e.From, e.To))) continue;
            bool level = e.Horizontal;
            int near = (int)((level ? corner.X : corner.Y) * unit), turn = Math.Sign(level ? other.X - corner.X : other.Y - corner.Y), o = -Math.Sign(level ? next.Y - corner.Y : next.X - corner.X);
            Pt beyond = level ? new(corner.X + turn * Foot / unit, corner.Y + o * Foot / unit) : new(corner.X + o * Foot / unit, corner.Y + turn * Foot / unit);
            if (turn == 0 || o == 0 || new Space(corners, 0, []).Contains(beyond)) continue;
            int bare = 0;
            for (int d = Feet(.15); d < e.To - e.From; d += step)
            {
                bool wall = false;
                for (int k = -band; k <= band && !wall; k++) wall = Bit(level ? acrossSide : downSide, level ? acrossWords : downWords, e.Line + k, (near + turn * d) / step);
                if (wall) break;
                bare = d;
            }
            if (bare < Feet(Door)) continue;
            // Lettering or a line may stand in the opening, but nothing along most of it.
            bool open = true;
            for (int d = -Feet(.1); d <= Feet(.5) && open; d++)
                open = Inked(level, e.Line + o * d, near + turn * Feet(.15), near + turn * (bare - Feet(.2)), 1) <= .6 && Inked(level, e.Line + o * d, near + turn * Feet(.15), near + turn * Feet(.4), 1) <= .7;
            if (open) longest = Math.Max(longest, bare / Foot);
        }
        return longest;
    }

    // Ends of passages, which may be all door.
    readonly HashSet<(bool, int, int, int)> ends = [];

    // The outline with the passage at the first or the last corner of a side, or null.
    Pt[]? Passage(Pt[] corners, int side, bool first, RoomUse use)
    {
        int n = corners.Length, start = first ? side : (side + 1) % n;
        Pt corner = corners[start], other = corners[first ? (side + 1) % n : side], next = corners[first ? (side + n - 1) % n : (side + 2) % n];
        if (Place(corners, side) is not { } e || Place(corners, first ? (side + n - 1) % n : (side + 1) % n) is not { } round || round.Horizontal == e.Horizontal) return null;
        bool level = e.Horizontal;
        double unit = width / 1000.0;
        double Along(Pt p) => (level ? p.X : p.Y) * unit;
        double Across(Pt p) => (level ? p.Y : p.X) * unit;
        int line = e.Line, near = (int)Along(corner), turn = Math.Sign(Along(other) - near), o = -Math.Sign(Across(next) - Across(corner));
        int Feet(double feet) => (int)(feet * Foot);
        if (turn == 0 || o == 0) return null;
        // The corner points out of the room, or the passage would lie inside it.
        Pt Point(double along, double across) => level ? new(along / unit, across / unit) : new(across / unit, along / unit);
        if (new Space(corners, 0, []).Contains(Point(near + turn * Foot, line + o * Foot))) return null;
        // The other wall of the passage, where the side begins.
        int far = 0, widest = Math.Min(Feet(5.5), e.To - e.From - Feet(2));
        for (int w = Feet(2.2); w <= widest && far == 0; w++)
            if (Inked(!level, near + turn * w, line + o * Feet(.1), line + o * Feet(.6), 0) >= .9) far = near + turn * w;
        if (far == 0) return null;
        for (int d = -Feet(.1); d <= Feet(.5); d++)
        {
            int at = line + o * d;
            if (Inked(level, at, near + turn * Feet(.15), far - turn * Feet(.2), 1) <= .25 && Inked(level, at, near + turn * Feet(.15), near + turn * Feet(.4), 1) <= .5) continue;
            // An extension or grid line, often dashed, runs on through the wall round the corner and has no second face.
            if (Inked(level, at, near - turn * Feet(.6), near - turn * Feet(1.6), 1) < .4 || Faced(level, at, near + turn * Feet(.15), far - turn * Feet(.2), 1).Share > .2) return null;
        }
        for (int d = Feet(1.5); d <= Feet(7.5); d++)
        {
            int end = line + o * d;
            // The wall at the end has the door in it. It is known by going on behind one of the two side walls.
            if (Faced(level, end, far + turn * Feet(.6), far + turn * Feet(2.1), 1).Share < .8 && Faced(level, end, near - turn * Feet(.6), near - turn * Feet(2.1), 1).Share < .8) continue;
            if (Inked(level, end, near + turn * Feet(.1), far - turn * Feet(.1), 1) < .05) continue;
            // A bathroom may open off the passage to a bedroom, so that wall may have a door.
            if (Faced(!level, near, line, end, Feet(.25)).Share < .8 || (use == RoomUse.Wet ? Faced(!level, far, line, end, 2).Share < .8
                : !Follows(!level, far, Math.Min(line, end), Math.Max(line, end), .4))) return null;
            ends.Add((level, end, Math.Min(near, far), Math.Max(near, far)));
            Pt[] passage = [Point(near + .5, end + .5), Point(far + .5, end + .5), Point(far + .5, line + .5)];
            return [.. corners.Take(start), .. first ? passage : passage.Reverse(), .. corners.Skip(start + 1)];
        }
        return null;
    }
}
