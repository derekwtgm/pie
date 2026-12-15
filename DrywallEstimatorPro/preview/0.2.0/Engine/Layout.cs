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
