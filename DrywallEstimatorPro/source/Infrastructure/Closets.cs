namespace Drywall;

// Closets built into a room. Their front is mostly door, so too little of it is
// wall to be a side of the room. What shows them is a short piece of wall beside
// the door that stands on the wall of the room, in line with the end of the
// closet's own side wall or with a second such piece.
sealed partial class WallEvidence
{
    // In feet, from the wall behind to the front: hangers need two, and the front wall adds less than one.
    const double ClosetDepth = 1.9, ClosetDeepest = 3.1, ClosetWidth = 2.2, ClosetWidest = 9;
    // Square feet a room keeps without its closets. A smaller one is a bathroom,
    // where a tub or a shower stands between the same short walls.
    const double LeastRoom = 60;
    // Fronts of closets that were left out, as sides of an outline. They count as walls, doors included.
    readonly HashSet<(bool, int, int, int)> fronts = [];

    // Back is the side of the outline the closet stands against. First and Last say
    // whether it reaches the ends of that side.
    internal sealed record Closet(int Side, bool Horizontal, int From, int To, int Back, int Front, bool First, bool Last);

    // Leaves out the closets of an outline. Returns the size in square feet of
    // one that may be a tub or a shower, or 0. The click stays inside the room.
    public (Pt[] Corners, double Asked) WithoutClosets(Pt[] corners, Pt click, RoomUse use)
    {
        double asked = 0;
        if (use is RoomUse.Wet or RoomUse.Service) return (corners, 0);
        for (int round = 0; round < 3; round++)
        {
            double area = Size(corners);
            var next = Closets(corners).Select(c => (Closet: c, Corners: Moved(corners, c.Side, c.Horizontal, c.From, c.To, c.Front, c.First, c.Last), Size: (double)(c.To - c.From) * Math.Abs(c.Front - c.Back) / (Foot * Foot)))
                .Where(c => c.Size < area - LeastRoom && Math.Abs(area - c.Size - Size(c.Corners)) < .02 * area && new Space(c.Corners, 0, []).Contains(click))
                .OrderByDescending(c => c.Size).FirstOrDefault();
            if (next.Closet is not { } closet) break;
            corners = next.Corners;
            sides.Clear();   // measured before these fronts were known
            for (int i = 0; i < corners.Length; i++)
                if (Place(corners, i) is { } e && (e.Horizontal == closet.Horizontal ? Math.Abs(e.Line - closet.Front) <= 1
                    : (Math.Abs(e.Line - closet.From) <= 1 || Math.Abs(e.Line - closet.To) <= 1) && Math.Max(Math.Abs(e.From - closet.Front), Math.Abs(e.To - closet.Front)) <= Math.Abs(closet.Front - closet.Back) + 2 && Math.Min(Math.Abs(e.From - closet.Front), Math.Abs(e.To - closet.Front)) <= 1))
                    fronts.Add((e.Horizontal, e.Line, e.From, e.To));
            // The size of a bathtub between two walls, in a room with no name to say what it is.
            double width = (closet.To - closet.From) / Foot, depth = Math.Abs(closet.Front - closet.Back) / Foot;
            if (use == RoomUse.Unknown && width is > 4.5 and < 5.7 && depth > 2.2) asked = asked == 0 ? next.Size : Math.Min(asked, next.Size);
        }
        return (corners, asked);
    }

    // Square feet of the smallest corner left out of an outline that may be a
    // tub, a shower or a duct, or 0. A bedroom has none of them, and where the
    // corner has a door it is a closet or another room, unless this is a bathroom.
    public double Doubtful(Pt[] corners, double smallest, RoomUse use)
    {
        if (smallest == 0 || use == RoomUse.Living) return 0;
        double unit = width / 1000.0, least = 0, turn = Twice(corners);
        int n = corners.Length;
        for (int i = 0; i < n; i++)
        {
            var (a, b, c) = (corners[(i + n - 1) % n], corners[i], corners[(i + 1) % n]);
            // Where a corner is left out the outline turns the other way.
            if (((b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X)) * turn >= 0) continue;
            double size = Math.Abs(a.X - c.X) * Math.Abs(a.Y - c.Y) * unit * unit / (Foot * Foot);
            bool door = new[] { (i + n - 1) % n, i }.Any(k => Place(corners, k) is { } e && Along(e.Horizontal, e.Line, e.From, e.To).Bare * step >= 1.75 * Foot);
            if (size >= smallest - 1 && (!door || use == RoomUse.Wet) && (least == 0 || size < least)) least = size;
        }
        return least;
    }

    // Square feet of an outline.
    public double Size(Pt[] corners) => Math.Abs(Twice(corners)) / 2 * Math.Pow(width / 1000.0 / Foot, 2);

    // Twice the area in page units, above zero for an outline drawn clockwise on the page.
    static double Twice(Pt[] corners)
    {
        double sum = 0;
        for (int i = 0; i < corners.Length; i++) { var (a, b) = (corners[i], corners[(i + 1) % corners.Length]); sum += a.X * b.Y - b.X * a.Y; }
        return sum;
    }

    // A short piece of wall that starts at a wall face and runs along a line: two
    // faces or a fill a partition thick, with nothing behind it but the closet.
    // Returns the line of its face towards the room, or null.
    int? Piece(bool horizontal, int line, int post, int along, int back)
    {
        int from = post + along * Math.Max(2, (int)(Foot * .08)), to = post + along * Math.Max(4, (int)(Foot * .3));
        bool Ink(int at) => Inked(horizontal, at, from, to, 0) >= .9;
        for (int off = 0; off <= Foot * .15; off++)
        foreach (int sign in new[] { 1, -1 })
        {
            int face = line + sign * off;
            if (!Ink(face)) continue;
            while (Ink(face - back)) face -= back;
            for (int d = (int)(Foot * .62); d >= Foot * .24; d--)
            {
                if (!Ink(face + back * d)) continue;
                int first = d + Math.Max(2, (int)(Foot * .1)), last = d + (int)(Foot * .6);
                if (Enumerable.Range(first, last - first + 1).Count(k => Ink(face + back * k)) > .35 * (last - first + 1)) break;
                return face;
            }
        }
        return null;
    }

    List<Closet> Closets(Pt[] corners)
    {
        var found = new List<Closet>();
        int n = corners.Length;
        double turn = Twice(corners);
        for (int i = 0; i < n; i++)
        {
            if (Place(corners, i) is not { } e || e.To - e.From < ClosetWidth * Foot) continue;
            var (a, b) = (corners[i], corners[(i + 1) % n]);
            int back = e.Horizontal ? (b.X > a.X) == turn > 0 ? -1 : 1 : (b.Y > a.Y) == turn > 0 ? 1 : -1, into = -back;
            // How far in feet the outline runs into the room from either end of this side.
            double Run(int k, int j)
            {
                var (p, q) = (corners[(k + n) % n], corners[(j + n) % n]);
                return (e.Horizontal ? q.Y - p.Y : q.X - p.X) * width / 1000.0 * into / Foot;
            }
            bool forward = e.Horizontal ? b.X > a.X : b.Y > a.Y;
            var (first, last) = forward ? (Run(i, i - 1), Run(i + 1, i + 2)) : (Run(i + 1, i + 2), Run(i, i - 1));
            // What a closet may stand between: the walls at the ends of this side, and
            // short walls that stand on it, with the line where they stop.
            var posts = new List<(int Low, int High, int? End)>();
            if (first >= ClosetDepth) posts.Add((e.From, e.From, null));
            posts.AddRange(Returns(e.Horizontal, e.Line, into, e.From, e.To));
            if (last >= ClosetDepth) posts.Add((e.To, e.To, null));
            for (int p = 0; p < posts.Count; p++)
            for (int q = p + 1; q < posts.Count; q++)
            {
                var (left, right) = (posts[p], posts[q]);
                if (right.Low - left.High < ClosetWidth * Foot || right.Low - left.High > ClosetWidest * Foot) continue;
                if (Front(e.Horizontal, e.Line, into, left, right) is not int front || Math.Abs(front - e.Line) is var depth && (depth < ClosetDepth * Foot || depth > ClosetDeepest * Foot)) continue;
                found.Add(new(i, e.Horizontal, left.End == null ? left.High : left.Low, right.End == null ? right.Low : right.High, e.Line, front, left.End == null, right.End == null));
            }
        }
        return found;
    }

    // Walls that stand on a side and stop two or three feet into the room.
    IEnumerable<(int Low, int High, int? End)> Returns(bool horizontal, int line, int into, int from, int to)
    {
        var bits = horizontal ? down : across;
        int words = horizontal ? downWords : acrossWords;
        var faces = new List<int>();
        for (int x = from + (int)(.8 * Foot); x <= to - (int)(.8 * Foot); x++)
        {
            int on = 0, depth = 0;
            for (int k = 1; k <= 20; k++)
            {
                if (Bit(bits, words, x, line / step + into * k)) { on++; if (on >= .8 * k) depth = k; }
                else if (k > 4 && on < .55 * k) break;
            }
            if (depth * step >= 1.3 * Foot && depth * step <= 3.6 * Foot) faces.Add(x);
        }
        for (int k = 0, j; k < faces.Count; k = j + 1)
        {
            for (j = k; j + 1 < faces.Count && faces[j + 1] - faces[k] <= .62 * Foot;) j++;
            int end = Math.Max(Stop(faces[k]), Stop(faces[j]));
            yield return (faces[k], faces[j], line + into * end);
        }
        // How far from the side the ink of one face goes on.
        int Stop(int x)
        {
            int at = (int)(1.2 * Foot), clear = (int)Math.Max(2, Foot * .12);
            while (at < 4 * Foot && Enumerable.Range(0, clear).Any(q => Inked(!horizontal, x, line + into * (at + q), line + into * (at + q), 1) > 0)) at++;
            return at - 1;
        }
    }

    // The front of a closet between two posts, on its face towards the room.
    int? Front(bool horizontal, int back, int into, (int Low, int High, int? End) left, (int Low, int High, int? End) right)
    {
        if (left.End is int l && right.End is int r)
        {
            // Nothing but the door between two walls that stop on one line. A line from one to the other is a counter.
            int third = (right.Low - left.High) / 3, inset = (int)(Foot * .6);
            return Math.Abs(l - r) <= Foot * .15 && !Enumerable.Range(-(int)(Foot * .1), inset + (int)(Foot * .1)).Any(k => Inked(horizontal, l - into * k, left.High + third, right.Low - third, 0) >= .9) ? l : null;
        }
        if (left.End is int x) return Piece(horizontal, x, right.Low, -1, -into) == null ? null : x;
        if (right.End is int y) return Piece(horizontal, y, left.High, 1, -into) == null ? null : y;
        for (int d = (int)(ClosetDepth * Foot); d <= ClosetDeepest * Foot; d++)
            if (Piece(horizontal, back + into * d, left.High, 1, -into) is int one && Piece(horizontal, one, right.Low, -1, -into) is int two && Math.Abs(one - two) <= Foot * .1) return one;
        return null;
    }
}
