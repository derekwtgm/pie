namespace Drywall;

// The review dashboard (0.2.3.3 §13): every measurement with its review state, counts and filters,
// and the effect a correction would have on the estimate before it is applied. Everything is
// computed from the saved project on this computer; nothing is sent anywhere.
public record ReviewItem(Guid Trace, int Page, string Room, string Surface, string State, decimal Area,
    decimal Height, bool Reviewed, bool Locked, string Source)
{
    public bool Open => State is not (HeightStatus.Confirmed or ReviewBoard.Checked);
    public override string ToString() => $"p{Page} • {Room} • {Surface} {Area:N1} sf • {State} • {Height:0.##} ft • {Source}";
}

// Change in the estimate from one project state to another (after minus before).
public record Effect(decimal Area, decimal Sheets, decimal? Subtotal, decimal? Total, decimal FastWeeks, decimal SlowWeeks)
{
    public bool None => Area == 0 && Sheets == 0 && (Subtotal ?? 0) == 0 && (Total ?? 0) == 0;
    static string Signed(decimal v, string f) => (v > 0 ? "+" : v < 0 ? "−" : "±") + Math.Abs(v).ToString(f);
    public override string ToString() => None ? "No change to area, sheets or price." :
        $"{Signed(Area, "N2")} sq ft • {Signed(Sheets, "N0")} sheets" +
        (Subtotal is decimal s ? $" • subtotal {Signed(s, "C2")}" : " • subtotal not priced") +
        (Total is decimal t && t != Subtotal ? $" • total {Signed(t, "C2")}" : "") +
        $" • schedule {Signed(FastWeeks, "0.###")} to {Signed(SlowWeeks, "0.###")} weeks";
}

public static class ReviewBoard
{
    // A measurement with no height status that the contractor marked as checked.
    public const string Checked = "Checked", Unchecked = "Not reviewed", NoSource = "No height source";
    public static readonly string[] States = [.. HeightStatus.All, Checked, Unchecked, NoSource];

    public static string State(Trace t) => t.Locked ? HeightStatus.Confirmed : t.HeightStatus ??
        (t.Reviewed ? Checked : t.HeightSource == null ? NoSource : Unchecked);

    public static ReviewItem[] Items(Project p) => p.Traces.Where(t => p.Scales.ContainsKey(t.Page)).Select(t =>
    {
        var m = t.Quantify(p.Scales[t.Page]);
        return new ReviewItem(t.Id, t.Page, t.ScannedRoom ?? "Manual", SurfaceKind.Of(t), State(t), m.Installed,
            t.Ceiling ? t.CeilingLevel ?? 0 : t.Height, t.Reviewed, t.Locked, t.HeightSource ?? "unrecorded");
    }).ToArray();

    // Counts for every state, zero included, in a fixed order.
    public static (string State, int Count, decimal Area)[] Counts(IEnumerable<ReviewItem> items)
    {
        var list = items.ToArray();
        return States.Select(s => (s, list.Count(i => i.State == s), list.Where(i => i.State == s).Sum(i => i.Area))).ToArray();
    }

    public static ReviewItem[] Filter(IEnumerable<ReviewItem> items, string? state = null, int? page = null,
        string? surface = null, string? text = null, bool openOnly = false) =>
        items.Where(i => (state == null || i.State == state) && (page == null || i.Page == page) &&
            (surface == null || i.Surface == surface) && (!openOnly || i.Open) &&
            (string.IsNullOrWhiteSpace(text) || i.ToString().Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))).ToArray();

    public static Effect Of(Project before, Project after)
    {
        var a = before.Calculate(); var b = after.Calculate();
        return new(b.Area.Installed - a.Area.Installed, b.Sheets - a.Sheets, b.Subtotal - a.Subtotal, b.Total - a.Total,
            b.FastWeeks - a.FastWeeks, b.SlowWeeks - a.SlowWeeks);
    }

    // What one corrected measurement would do to the estimate, without saving anything.
    public static Effect Preview(Project p, Trace changed) =>
        Of(p, p with { Traces = p.Traces.Select(t => t.Id == changed.Id ? changed : t).ToArray() });

    // A height correction: walls take the new height (a sloped profile is scaled to it), ceilings the new level.
    public static Trace WithHeight(Trace t, decimal feet)
    {
        Rules.Require(feet is > 0 and <= 500, "Enter a height between 0 and 500 ft.");
        if (t.Ceiling) return t with { CeilingLevel = feet, HeightSource = PickedNotes.ByHand(t), HeightStatus = null, Reviewed = false };
        var tops = t.Tops?.Select(h => decimal.Round(h * feet / t.Height, 8)).ToArray();
        if (tops != null) tops[Array.IndexOf(t.Tops!, t.Tops!.Max())] = feet;
        return t with { Height = feet, Tops = tops, HeightSource = PickedNotes.ByHand(t), HeightStatus = null, Reviewed = false };
    }
}
