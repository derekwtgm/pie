namespace Drywall;

public record Layout(decimal Horizontal, decimal Vertical)
{
    public decimal Fewest => Math.Min(Horizontal, Vertical);
    public static Layout Compare(decimal run, decimal height, Board board)
    {
        board.Validate();
        Rules.Require(run > 0 && height > 0, "Check wall dimensions.");
        // Each course consumes full sheets plus a tail. Reuse straight end
        // offcuts of the same length in later courses on this segment.
        static decimal Count(decimal distance, decimal depth, decimal length, decimal width)
        {
            var courses = decimal.Ceiling(depth / width);
            var full = decimal.Floor(distance / length);
            var tail = distance % length;
            if (tail == 0) return full * courses;
            return full * courses + decimal.Ceiling(courses / decimal.Floor(length / tail));
        }
        return new(Count(run, height, board.Length, board.Width), Count(height, run, board.Length, board.Width));
    }
}

public record WallOrder(Board Product, decimal Separate, decimal Pooled)
{
    // Pool full-width end cuts using best-fit decreasing, preserving the chosen
    // orientation per segment. No credit for opening cutouts or ripped strips.
    public static WallOrder[] Plan(Project project)
    {
        var t = project.Terms;
        var standard = new Board("Project default", t.Width, t.Length, t.SheetCost);
        var groups = new Dictionary<Board, List<(decimal Run, decimal Height)>>();
        foreach (var wall in project.Traces.Where(x => !x.Ceiling))
        {
            var ids = wall.Sides == 2 ? wall.FaceA.Concat(wall.FaceB) : wall.FaceA;
            foreach (int id in ids)
            {
                var product = id == 0 ? standard : project.Catalogue[id - 1];
                if (!groups.TryGetValue(product, out var items)) groups[product] = items = [];
                for (int i = 0; i < wall.Points.Length - 1; i++)
                    items.Add((wall.SegmentFeet(i, project.Scales[wall.Page]), Math.Max(wall.At(i),wall.At(i+1))));
            }
        }
        var result = new List<WallOrder>();
        foreach (var (board, items) in groups)
        {
            decimal separate = 0, full = 0;
            var ends = new List<decimal>();
            foreach (var (run, height) in items)
            {
                var plan = Layout.Compare(run, height, board);
                separate += plan.Fewest;
                bool horizontal = plan.Horizontal <= plan.Vertical;
                decimal length = horizontal ? run : height;
                decimal courses = decimal.Ceiling((horizontal ? height : run) / board.Width);
                full += courses * decimal.Floor(length / board.Length);
                decimal tail = length % board.Length;
                if (tail == 0) continue;
                Rules.Require(ends.Count + courses <= 100000, "Too many cuts for the layout preview. Check scale.");
                ends.AddRange(Enumerable.Repeat(tail, (int)courses));
            }
            var available = new SortedSet<(decimal Space, int Id)>();
            int opened = 0;
            foreach (decimal tail in ends.OrderDescending())
            {
                var fit = available.GetViewBetween((tail, 0), (board.Length, int.MaxValue));
                var piece = fit.Min;
                if (piece.Id == 0) piece = (board.Length, ++opened);
                else available.Remove(piece);
                if (piece.Space > tail) available.Add((piece.Space - tail, piece.Id));
            }
            result.Add(new(board, separate, Math.Min(separate, full + opened)));
        }
        return result.ToArray();
    }
}
