namespace Drywall;

public static class Rules
{
    public static void Require(bool ok, string message)
    {
        if (!ok) throw new ArgumentException(message);
    }
    public static void Rate(decimal? value, string label) =>
        Require(value is null or >= 0 and <= 1000000, label + " must be between 0 and 1,000,000.");
}
public record OpeningSource(int Page, Pt Center, string Confidence, string Evidence, decimal GapWidth, string? ScheduleRow);
public enum OpeningShape { Rectangle, RoundHead, FullHeight }
public record Opening(decimal Width, decimal Height, int Count)
{
    public OpeningShape Shape { get; init; }
    public decimal AreaPerOpening() => Shape==OpeningShape.RoundHead
        ? Width*(Height-Width/2)+(decimal)Math.PI*Width*Width/8
        : Width*Height;
    public decimal ReturnLength() => (BottomReturn?Width:0) + (Shape switch
    {
        OpeningShape.RoundHead=>2*(Height-Width/2)+(decimal)Math.PI*Width/2,
        OpeningShape.FullHeight=>2*Height,
        _=>2*Height+Width
    });
    public OpeningSource? Source { get; init; }
    public decimal DeductMinimum { get; init; }
    public decimal ReturnDepth { get; init; }
    public bool BottomReturn { get; init; }
    public int? Segment { get; init; }
    public decimal Offset { get; init; }
    public decimal Sill { get; init; }
}
// One drawing note behind a value: file, page, position (page units), how it was read
// (text embedded in the PDF or OCR), the confidence given, and the note text itself.
public record SourceRef(string? File, int Page, Pt? At, string Reading, string Status, string Surface, decimal Value, string Line)
{
    // Set when a project correction rule changed this reading (database version 3). Left out of
    // the saved record when empty, so evidence stored by earlier versions keeps its fingerprint.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Corrected { get; init; }
}
public record SourceEvidence(string For, SourceRef[] Items)
{
    public virtual bool Equals(SourceEvidence? other) => other is not null && For == other.For && Items.SequenceEqual(other.Items);
    public override int GetHashCode() => HashCode.Combine(For, Items.Length);
}
public record Trace(Guid Id, int Page, bool Ceiling, Pt[] Points, decimal Height, int Sides, Opening[] Openings)
{
    public decimal[]? Tops { get; init; }
    public decimal? CeilingLevel { get; init; }
    public string? HeightSource { get; init; }
    // Where an automatic or picked height came from. It applies only while HeightSource is
    // still the source it was recorded for: any later manual edit leaves it unused.
    public SourceEvidence? HeightEvidence { get; init; }
    // The readings behind an open conflict or ambiguity, recorded when it is flagged
    // (database version 3), so an acceptance is tied to exactly what disagreed.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SourceEvidence? ConflictEvidence { get; init; }
    public SourceRef[] Evidence() => HeightEvidence is { } e && e.For == HeightSource ? e.Items : [];
    // Review status of the height (HeightStatus constants). Null on traces saved before 0.2.3.1.
    public string? HeightStatus { get; init; }
    // Contractor-confirmed height. Automatic proposals never change a locked trace.
    public bool Locked { get; init; }
    public decimal At(int i)=>Tops?[i]??Height;
    public Pt? ArcThrough { get; init; }
    public WallArc? Arc()
    {
        if (ArcThrough is not Pt via) return null;
        Rules.Require(!Ceiling && Points.Length==2 && Sides==1,
            "Measure each curved wall face separately using its start, bend and end.");
        return WallArc.Through(Points[0],via,Points[1]);
    }
    public bool Reviewed { get; init; }
    public string? AssemblyReference { get; init; }
    public decimal RisePer12 { get; init; }
    public string? ScannedRoom { get; init; }
    // SurfaceKind chosen by the contractor. Null: decided from the geometry (SurfaceKind.Of).
    public string? Surface { get; init; }
    public int[] FaceA { get; init; } = [0];
    public int[] FaceB { get; init; } = [0];
    public decimal SegmentFeet(int index, Calibration scale) =>
        Arc()?.Feet(scale) ?? decimal.Round((decimal)Points[index].Distance(Points[index + 1]) * scale.Factor, 8, MidpointRounding.AwayFromZero);

    void ValidateLocations(Calibration scale)
    {
        List<Opening> placed = [];
        foreach (var opening in Openings)
        {
            if (opening.Segment is not int index) continue;
            Rules.Require(index >= 0 && index < Points.Length - 1 && opening.Count == 1,
                "Choose one segment and place one opening at a time.");
            Rules.Require(opening.Offset >= 0 && opening.Offset <= SegmentFeet(index, scale) - opening.Width,
                $"Opening extends beyond segment {index + 1}. Check its offset and width.");
            decimal limit=Height;
            if(Tops!=null)
            {
                var length=SegmentFeet(index,scale);
                decimal Top(decimal x)=>At(index)+(At(index+1)-At(index))*x/length;
                limit=Math.Min(Top(opening.Offset),Top(opening.Offset+opening.Width));
            }
            Rules.Require(opening.Sill >= 0 && opening.Sill <= limit - opening.Height,
                "Check sill height. The opening must fit below the top of the wall.");
            foreach (var other in placed)
            {
                if (other.Segment != index) continue;
                bool separate = other.Offset + other.Width <= opening.Offset || opening.Offset + opening.Width <= other.Offset
                    || other.Sill + other.Height <= opening.Sill || opening.Sill + opening.Height <= other.Sill;
                Rules.Require(separate, $"Openings overlap on segment {index + 1}.");
            }
            placed.Add(opening);
        }
    }

    public Measure Quantify(Calibration scale)
    {
        var qty = Arc()?.Feet(scale) ?? Geometry.Measure(Points, Ceiling, scale);
        if (Ceiling)
        {
            Rules.Require(Openings.Length == 0, "Attach openings to a wall.");
            Rules.Require(RisePer12 is >=0 and <=120,"Use a rise between 0 and 120 per 12 horizontal units.");
            double slope=(double)RisePer12/12;
            return new(0, 0, 0, decimal.Round(qty*(decimal)Math.Sqrt(1+slope*slope),8));
        }
        Rules.Require(Height is > 0 and <= 500 && Sides is 1 or 2, "Set the wall height and choose one or two faces.");
        decimal returns = 0, gross = qty * Height * Sides, deduction = 0;
        if(Tops!=null)
        {
            Rules.Require(Tops.Length==Points.Length && Tops.All(h=>h>=0 && h<=500) && Tops.Max()==Height,
                "Enter one height per vertex. The maximum must match the run height.");
            gross=0;
            for(int i=0;i<Points.Length-1;i++)
            {
                Rules.Require(At(i)+At(i+1)>0,"Zero-height segment.");
                gross+=SegmentFeet(i,scale)*(At(i)+At(i+1))/2*Sides;
            }
            Rules.Require(Openings.All(o=>o.Segment!=null && o.Shape!=OpeningShape.FullHeight),
                "Place openings individually on a variable wall. Split full-height gaps into separate runs.");
        }
        foreach (var o in Openings)
        {
            Rules.Require(o.Width > 0 && o.Width <= qty && o.Height > 0 && o.Height <= Height && o.Count is > 0 and <= 10000,
                "Check opening width, height and count against this wall run.");
            Rules.Require(o.DeductMinimum is >=0 and <=1000000 && o.ReturnDepth is >=0 and <=10,"Check minimum deduction and return depth.");
            Rules.Require(Enum.IsDefined(o.Shape) && (o.Shape!=OpeningShape.RoundHead || o.Height>=o.Width/2),
                "A semicircular arch needs at least half the opening width in height.");
            Rules.Require(o.Shape!=OpeningShape.FullHeight || (o.Height==Height && o.Sill==0),
                "A full-height opening must run from floor to wall top.");
            returns += o.ReturnDepth * o.ReturnLength() * o.Count;
            if(o.AreaPerOpening() >= o.DeductMinimum) deduction += o.AreaPerOpening() * o.Count * Sides;
        }
        Rules.Require(deduction <= gross, "Openings exceed the wall area.");
        ValidateLocations(scale);
        return new(qty, gross, deduction, 0) { Returns = returns };
    }
}
public record Measure(decimal Length, decimal Gross, decimal Deduction, decimal Ceiling)
{
    public decimal Returns { get; init; }
    public decimal Net => Gross - Deduction + Returns;
    public decimal Installed => Net + Ceiling;
    public static Measure operator +(Measure a, Measure b) => new(a.Length + b.Length, a.Gross + b.Gross, a.Deduction + b.Deduction, a.Ceiling + b.Ceiling) { Returns = a.Returns + b.Returns };
}
public enum Pricing { FinishRate, TargetMargin, Markup }
public record Profile(int Crew = 2, int Low = 12000, int High = 18000, decimal FinishRate = 0.85m);
public record Terms(decimal Width = 4, decimal Length = 8, decimal Waste = 10,
    decimal? SheetCost = null, decimal? LabourCost = null, decimal Overhead = 0, decimal Profit = 0,
    decimal? Tax = null, Pricing Method = Pricing.FinishRate, bool Supply = false)
{
    public void Validate()
    {
        Rules.Require(Width is >= 1 and <= 20 && Length is >= 1 and <= 50, "Check board size in feet.");
        Rules.Require(Waste is >= 0 and <= 100 && Overhead is >= 0 and <= 1000 && Profit is >= 0 and <= 1000
            && Tax is null or >= 0 and <= 100 && Enum.IsDefined(Method), "Check percentages and pricing method.");
        Rules.Require(Method != Pricing.TargetMargin || Profit < 100, "Target margin must be below 100%.");
        Rules.Require(Method != Pricing.FinishRate || !Supply, "The Level 4 rate excludes all materials.");
        Rules.Rate(LabourCost, "Labour cost"); Rules.Rate(SheetCost, "Board cost");
    }
}
public record Project
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "";
    public string Customer { get; init; } = "";
    public string Contact { get; init; } = "";
    public string Address { get; init; } = "";
    public string Company { get; init; } = "";
    public string? Drawing { get; init; }
    public int Pages { get; init; }
    public Dictionary<int, Calibration> Scales { get; init; } = new();
    public FinishProfile Finishing { get; init; } = new();
    public JobCosts Extras { get; init; } = new();
    public Approval[] Approvals { get; init; } = [];
    public Revision[] Revisions { get; init; } = [];
    public Board[] Catalogue { get; init; } = [];
    public OpeningFinding[] Findings { get; init; }=[];
    public Trace[] Traces { get; init; } = [];
    public Terms Terms { get; init; } = new();
    public Profile Profile { get; init; } = new();
    // Documented contractor decisions for open readiness items (database version 2).
    public Acceptance[] Accepted { get; init; } = [];
    // Reading corrections for this project only (P9). Never shared with other projects automatically.
    public Correction[] Corrections { get; init; } = [];
    // SHA-256 of the imported PDF (database version 3). Empty for drawings imported earlier.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? DrawingSha { get; init; }
    // Every acceptance made, replaced or expired, with the reason it expired (database version 3).
    public AcceptanceEvent[] AcceptanceHistory { get; init; } = [];
    public Project Add(Trace t) => this with { Traces = [.. Traces, t] };
    public Project Calibrate(int page, Calibration scale) => this with { Scales = new(Scales) { [page] = scale }, Findings=Findings.Where(x=>x.Page!=page).ToArray(), Traces=Traces.Select(t=>t.Page==page?t with {Reviewed=false}:t).ToArray() };
    public Estimate Calculate()
    {
        Rules.Require(Id != Guid.Empty && !string.IsNullOrWhiteSpace(Name), "Enter the project name.");
        Rules.Require(Pages >= 0 && (Pages == 0) == (Drawing == null), "Check the drawing page count.");
        foreach (var (page, scale) in Scales)
        {
            Rules.Require(page >= 1 && page <= Pages, "Invalid calibration page.");
            _ = scale.Factor;
        }
        Terms.Validate();
        foreach (var c in Corrections) Drywall.Corrections.Validate(c);
        var takeoff = new Takeoff();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Project default" };
        foreach (var board in Catalogue)
        {
            board.Validate();
            Rules.Require(names.Add(board.Name.Trim()), "Use a distinct product name for each board size.");
        }
        Measure total = new(0, 0, 0, 0);
        decimal high = 0;
        int unchecked_ = 0, sides = 0;
        HashSet<Guid> seen = new();
        HashSet<string> shapes = new();
        Dictionary<string, decimal> surfaces = new();
        foreach (var t in Traces)
        {
            Rules.Require(t.Id != Guid.Empty && seen.Add(t.Id), "Repeated measurement ID.");
            Rules.Require(Scales.ContainsKey(t.Page), "Calibrate this page first.");
            SurfaceKind.Validate(t);
            var q = t.Quantify(Scales[t.Page]);
            var kind = SurfaceKind.Of(t);
            surfaces[kind] = surfaces.GetValueOrDefault(kind) + (t.Ceiling ? q.Ceiling : q.Net);
            // Canonical undirected edges catch reversed and rotated copies.
            var edges = t.Points.Zip(t.Points.Skip(1).Concat(t.Ceiling ? t.Points.Take(1) : []),
                (a, b) => string.Join("/", new[] { a.ToString(), b.ToString() }.Order(StringComparer.Ordinal)));
            var shape=t.Arc() is WallArc arc ? $"Arc {Math.Round(arc.At(.5).X,6)} {Math.Round(arc.At(.5).Y,6)}" : "";
            Rules.Require(shapes.Add($"{t.Page}|{t.Ceiling}|{shape}|" + string.Join("|", edges.Order(StringComparer.Ordinal))), "This exact trace is already on this page.");
            takeoff.Add(t, t.Ceiling ? q.Ceiling : q.Net / t.Sides, Terms, Catalogue);
            total += q;
            if (Extras.HighAbove is decimal above)
            {
                // Gable faces record the eave they stand on in CeilingLevel. A sloped ceiling's
                // ridge is not stored, so one with its eave below the height is listed as unchecked.
                // A bulkhead or soffit side records its drop, not how high it hangs, so it is judged as if it
                // stood on the floor. The charge is left as it is; the side is counted and reported.
                if (HighWork.Unplaced(t) && t.Height <= above) sides++;
                if (t.Ceiling && (t.CeilingLevel == null || t.RisePer12 > 0 && t.CeilingLevel <= above)) unchecked_++;
                else if (t.Ceiling ? t.CeilingLevel > above : (t.CeilingLevel ?? 0) + (t.Tops?.Max() ?? t.Height) > above)
                    // A ceiling above the height is high over its whole area. A wall counts whole, or
                    // only the part above the height with that method; never both.
                    high += t.Ceiling ? q.Ceiling : HighWork.Mode(Extras) == HighWork.Above ? HighWork.WallAbove(t, Scales[t.Page], above) : q.Net;
            }
        }
        var split = SurfaceKind.Order.Where(surfaces.ContainsKey).Select(k => new SurfaceArea(k, surfaces[k])).ToArray();
        // A metric height such as 2700 mm fills all 28 digits of a decimal, so the same areas added in another order
        // can differ in the last one. That must not stop the job.
        Rules.Require(Math.Abs(split.Sum(x => x.Area) - total.Installed) < .000001m, "Surface types do not add up to the installed area.");
        return Estimate.For(total, Terms, Profile, takeoff.Lines(Terms.Waste), Extras, high) with { HighUnchecked = unchecked_, HighSides = sides, Surfaces = new(split) };
    }
}
public record Estimate(Measure Area, decimal Sheets, decimal Purchase, decimal FinishSale, decimal? Labour, decimal? Boards,
    decimal? Direct, decimal? Overhead, decimal? Cost, decimal? Subtotal, decimal? Tax, decimal? Total, decimal FastWeeks, decimal SlowWeeks)
{
    public OrderLines Materials { get; init; } = new([]);
    public decimal? Profit => Subtotal - Cost;
    public decimal? Margin => Subtotal > 0 ? 100 * Profit / Subtotal : null;
    public decimal? Markup => Cost > 0 ? 100 * Profit / Cost : null;
    public static decimal Money(decimal x) => decimal.Round(x, 2, MidpointRounding.AwayFromZero);
    static decimal? Maybe(decimal? x) => x.HasValue ? Money(x.Value) : null;
    public decimal HighArea { get; init; }
    // Ceilings the high work allowance could not judge: no recorded level, or sloped with the eave below the height.
    public int HighUnchecked { get; init; }
    // Bulkhead and soffit sides with no recorded level: not in the high work allowance.
    public int HighSides { get; init; }
    // Installed area by surface type. Adds up to Area.Installed.
    public SurfaceSplit Surfaces { get; init; } = new([]);
    public static Estimate For(Measure area, Terms t, Profile p, OrderLine[]? materials = null, JobCosts? extras = null, decimal highArea = 0)
    {
        t.Validate();
        Rules.Require(p.Crew is > 0 and <= 1000 && p.Low > 0 && p.High >= p.Low, "Check crew size and weekly production range.");
        Rules.Rate(p.FinishRate, "Selling rate");
        decimal a = area.Installed, size = t.Width * t.Length;
        Rules.Require(a >= 0 && area.Net >= 0 && area.Ceiling >= 0, "Check measured area.");
        var sheets = materials?.Sum(x => x.Sheets) ?? decimal.Ceiling(a * (1 + t.Waste / 100) / size);
        var rate = Money(p.FinishRate * a);
        var labour = Maybe(t.LabourCost * a);
        var boards = materials is null ? Maybe(t.SheetCost * sheets)
            : materials.Any(x => x.Cost == null) ? null : materials.Sum(x => x.Cost);
        extras ??= new JobCosts();
        Rules.Require(!extras.Included || t.Method != Pricing.FinishRate, "Choose markup or margin pricing before including additional costs.");
        decimal boardArea = materials?.Sum(x => x.Area) ?? a;
        var direct = labour + (t.Supply ? boards : 0m) + extras.Additional(a, boardArea, highArea, p.FinishRate);
        decimal priorWeeks = extras.WaitDays / 7m;
        if (extras.HangingRate.HasValue && extras.HangingWeekly is decimal weekly) priorWeeks += boardArea / weekly;
        var oh = Maybe(direct * t.Overhead / 100);
        var cost = direct + oh;
        var sale = t.Method switch
        {
            Pricing.FinishRate => rate,
            Pricing.TargetMargin => Maybe(cost / (1 - t.Profit / 100)),
            _ => Maybe(cost * (1 + t.Profit / 100))
        };
        var tax = Maybe(sale * t.Tax / 100);
        return new Estimate(area, sheets, materials?.Sum(x => x.Purchased) ?? size * sheets, rate, labour, boards, direct, oh, cost, sale, tax, sale + tax, priorWeeks + a / p.High / extras.Crews, priorWeeks + a / p.Low / extras.Crews) { Materials = new(materials ?? []), HighArea = highArea };
    }
}
