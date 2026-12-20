namespace Drywall;

// Coordinates use 1,000 units per page width. Both axes use the same scale.
public readonly record struct Pt(double X, double Y)
{
    public double Distance(Pt b) => Math.Sqrt((X - b.X) * (X - b.X) + (Y - b.Y) * (Y - b.Y));
    public void Check() => Rules.Require(X is >= 0 and <= 1000 && Y is >= 0 and <= 100000, "Point outside drawing.");
}
public record Calibration(Pt A, Pt B, decimal Feet)
{
    public decimal Factor
    {
        get
        {
            A.Check(); B.Check();
            Rules.Require(A.Distance(B) >= 0.1 && Feet is > 0 and <= 100000, "Use two distinct reference points and a positive length in feet.");
            return Feet / (decimal)A.Distance(B);
        }
    }
}

public static class Geometry
{
    static double Turn(Pt a, Pt b, Pt c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
    static bool Intersects(Pt a, Pt b, Pt c, Pt d)
    {
        if (Math.Max(a.X, b.X) < Math.Min(c.X, d.X) || Math.Max(c.X, d.X) < Math.Min(a.X, b.X) ||
           Math.Max(a.Y, b.Y) < Math.Min(c.Y, d.Y) || Math.Max(c.Y, d.Y) < Math.Min(a.Y, b.Y)) return false;
        return Turn(a, b, c) * Turn(a, b, d) <= 0 && Turn(c, d, a) * Turn(c, d, b) <= 0;
    }
    public static decimal Measure(Pt[] points, bool area, Calibration scale)
    {
        int n = points.Length;
        Rules.Require(n >= (area ? 3 : 2) && n <= 1000, area ? "Mark at least three corners (maximum 1,000)." : "Mark two to 1,000 points.");
        decimal f = scale.Factor;
        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            var a = points[i]; a.Check();
            if (!area && i == n - 1) break;
            var b = points[(i + 1) % n];
            Rules.Require(a.Distance(b) > 0.00001, "Remove the repeated point.");
            sum += area ? a.X * b.Y - b.X * a.Y : a.Distance(b);
            if (i > 0 || area)
            {
                var prev = points[(i + n - 1) % n];
                Rules.Require(Math.Abs(Turn(prev, a, b)) > 1e-8 || (a.X - prev.X) * (b.X - a.X) + (a.Y - prev.Y) * (b.Y - a.Y) >= 0,
                    "Trace doubles back. Undo the last point.");
            }
            for (int j = 0; j < i - 1; j++)
            {
                if (j == 0 && i == n - 1 && area) continue;
                if (!area && j == 0 && i == n - 2 && b == points[0]) continue;
                Rules.Require(!Intersects(points[j], points[j + 1], a, b), "Segments cross or overlap. Redraw the trace.");
            }
        }
        decimal result = area ? (decimal)Math.Abs(sum) * f * f / 2 : (decimal)sum * f;
        result = decimal.Round(result, 8, MidpointRounding.AwayFromZero);
        Rules.Require(result is > 0 and <= 1000000000, "Invalid dimensions. Check the scale and points.");
        return result;
    }
}
