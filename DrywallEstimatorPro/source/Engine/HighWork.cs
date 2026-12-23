namespace Drywall;

// How the optional high work allowance is charged. Exactly one method applies to a job, and
// each surface is counted at most once, so the premium can never be added twice. Every amount
// is entered by the contractor: none is assumed.
public static class HighWork
{
    public const string Whole = "Whole surface", Above = "Area above the height", Fixed = "Fixed amount", Percent = "Percentage";
    public static readonly string[] All = [Whole, Above, Fixed, Percent];
    public static string Mode(JobCosts e) => e.HighMode ?? Whole;

    public static void Validate(JobCosts e)
    {
        var mode = Mode(e);
        Rules.Require(All.Contains(mode), "Choose a high work method.");
        Rules.Rate(e.HighRate, "High work rate");
        Rules.Rate(e.HighFixed, "High work fixed amount");
        Rules.Require(e.HighPercent is null or > 0 and <= 100, "Enter a high work percentage between 0 and 100.");
        // One method at a time: amounts belonging to another method are refused, not added.
        Rules.Require(e.HighRate == null || mode is Whole or Above, "A per sq ft high work rate is used only with the whole surface or area above the height methods.");
        Rules.Require(e.HighFixed == null || mode == Fixed, "A fixed high work amount is used only with the fixed amount method.");
        Rules.Require(e.HighPercent == null || mode == Percent, "A high work percentage is used only with the percentage method.");
        bool charged = e.HighRate != null || e.HighFixed != null || e.HighPercent != null;
        Rules.Require(!charged || e.HighAbove is > 0 and <= 500, "Enter the height above which the high work allowance applies.");
    }

    // The premium itself. finishRate is the Level 4 selling rate from Board & pricing, not the
    // internal labour cost; the percentage is taken on it (plus the hanging rate, when entered).
    // Overhead and markup or margin are then added on top, as on every direct cost.
    public static decimal Cost(JobCosts e, decimal highArea, decimal finishRate) => Mode(e) switch
    {
        Fixed => highArea > 0 ? Estimate.Money(e.HighFixed ?? 0) : 0,
        Percent => Estimate.Money(highArea * (finishRate + (e.HangingRate ?? 0)) * (e.HighPercent ?? 0) / 100),
        _ => Estimate.Money((e.HighRate ?? 0) * highArea)
    };

    // A bulkhead or soffit side with no recorded level: how high it hangs is not known.
    public static bool Unplaced(Trace t) => !t.Ceiling && t.CeilingLevel == null &&
        (SurfaceKind.Of(t) == SurfaceKind.BulkheadSide || t.HeightSource == "Manual bulkhead side");

    // Wall area above a height, from the wall's own geometry: each segment's top line (sloped
    // on a profiled wall) is cut at the height, and openings deduct only their part above it.
    // Jamb returns are not included. Gable faces stand on their eave (CeilingLevel).
    public static decimal WallAbove(Trace t, Calibration scale, decimal height)
    {
        Rules.Require(!t.Ceiling, "Walls only.");
        // Measured from the face's own base: a threshold below the base never adds the empty space under it.
        decimal floor = t.CeilingLevel ?? 0, h = Math.Max(0, height - floor);
        decimal area = 0;
        if (t.Tops == null) area = t.Quantify(scale).Length * Math.Max(0, t.Height - h);
        else
            for (int i = 0; i < t.Points.Length - 1; i++)
                area += t.SegmentFeet(i, scale) * Strip(t.At(i), t.At(i + 1), h);
        area *= t.Sides;
        foreach (var o in t.Openings.Where(o => o.AreaPerOpening() >= o.DeductMinimum))
            area -= OpeningAbove(o, h) * o.Count * t.Sides;
        // Never more than the face itself.
        return decimal.Round(Math.Clamp(area, 0, Math.Max(0, t.Quantify(scale).Net)), 8);
    }

    // Mean depth above h of a straight top line from a to b, per unit length.
    static decimal Strip(decimal a, decimal b, decimal h)
    {
        if (a <= h && b <= h) return 0;
        if (a >= h && b >= h) return (a + b) / 2 - h;
        decimal top = Math.Max(a, b), low = Math.Min(a, b);
        return (top - h) * (top - h) / (2 * (top - low));
    }

    // Part of one opening above h (measured from the wall base).
    static decimal OpeningAbove(Opening o, decimal h)
    {
        decimal sill = o.Sill, head = o.Sill + o.Height;
        if (h >= head) return 0;
        if (o.Shape != OpeningShape.RoundHead) return o.Width * (head - Math.Max(sill, h));
        decimal r = o.Width / 2, spring = head - r;
        decimal rect = o.Width * Math.Max(0, spring - Math.Max(sill, h));
        double d = (double)Math.Max(0, h - spring), rr = (double)r;
        // Circular segment above a chord at distance d from the centre (the whole half disc when d = 0).
        double arch = d >= rr ? 0 : rr * rr * Math.Acos(d / rr) - d * Math.Sqrt(rr * rr - d * d);
        return rect + (decimal)arch;
    }
}
