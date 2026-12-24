namespace Drywall;

// Floor heights: one wall height and one ceiling height typed for a whole drawing page. All rules, and every
// sentence that depends on the job, are here. The window only shows them, so both can be checked without a screen.

// The walls or the ceilings of one page. Open: no height from the user or the drawings yet. Unsure: scanned
// walls whose height may have been typed for that one room. Unsettled: marked Conflict or Ambiguous.
public record FloorCount(int All, int Open, int Unsure, int Unsettled, decimal? Scan)
{
    public string Text(string kind)
    {
        if (All == 0) return $"no {kind}s";
        List<string> parts = [];
        if (Open > 0) parts.Add($"{Open} still need{(Open == 1 ? "s" : "")} a height" + (Scan is decimal feet ? $" ({FloorHeights.Ft(feet)} from the scan now)" : ""));
        if (Unsure > 0) parts.Add($"{Unsure} may already have {(Unsure == 1 ? "its" : "their")} own height");
        if (Unsettled > 0) parts.Add($"{Unsettled} to settle in Heights");
        return FloorHeights.Count(All, kind) + ": " + (parts.Count > 0 ? string.Join(", ", parts) : All == 1 ? "it has a height" : "all have a height");
    }
}

// One drawing page with measurements. The storey is known only after Auto heights has read the drawings.
public record FloorRow(int Page, string? Storey, FloorCount Walls, FloorCount Ceilings)
{
    public string Title => $"Page {Page}" + (string.IsNullOrWhiteSpace(Storey) ? "" : $" • {Storey}");
    public string Counts => $"{Walls.Text("wall")}   •   {Ceilings.Text("ceiling")}";
}

// The heights typed for one page, in feet. Null is a blank box and changes nothing.
public record FloorEntry(int Page, decimal? Wall, decimal? Ceiling);

// What a typed height does to one measurement. Why is null when it changes and gives the reason when it
// stays. Refused: the wall would have changed, but one of its openings does not fit that height.
public record FloorItem(Guid Trace, int Page, bool Ceiling, string Name, decimal? Now, decimal Typed, string? Why, bool Refused)
{
    public bool Changes => Why == null;
}

public record FloorPlan(Project Before, Project After, bool Locks, FloorItem[] Items)
{
    public int Changed => Items.Count(i => i.Changes);

    // The lines under one page's boxes: what changes, what stays and why.
    public string Text(int page)
    {
        List<string> lines = [];
        foreach (var kind in Items.Where(i => i.Page == page).GroupBy(i => i.Ceiling).OrderBy(g => g.Key))
        {
            string name = kind.Key ? "ceiling" : "wall";
            decimal typed = kind.First().Typed;
            var changed = kind.Where(i => i.Changes).ToArray();
            if (changed.Length > 0)
                lines.Add($"{FloorHeights.Count(changed.Length, name)} will be {FloorHeights.Ft(typed)}{(Locks ? " and locked" : "")} ({(changed.All(i => i.Now == typed) ? "same as now" : "now " + FloorHeights.Now(changed))}).");
            foreach (var stays in kind.Where(i => !i.Changes && !i.Refused).GroupBy(i => i.Why!))
                lines.Add($"{FloorHeights.Count(stays.Count(), name)} {(stays.Count() == 1 ? "stays" : "stay")}: {stays.Key}{(FloorHeights.Replaceable(stays.Key) ? $" ({FloorHeights.Now(stays)})" : "")}.");
            lines.AddRange(kind.Where(i => i.Refused).Select(i => $"Wall {i.Name} stays at {FloorHeights.Ft(i.Now!.Value)}: {i.Why}. To change it, select the wall and press Edit."));
            // The same limits Auto heights uses for a room height. A number without a unit is read as feet.
            if (typed is < 3 or > 60) lines.Add($"{FloorHeights.Ft(typed)} is an unusual {name} height. Add \" for inches or mm for millimetres.");
        }
        return string.Join("\n", lines);
    }

    // The whole job before and after, as Auto heights and Heights show it.
    public string Totals()
    {
        static string Of(Project p)
        {
            var e = p.Calculate();
            return $"{e.Area.Installed:N1} sq ft installed, {e.Sheets:N0} sheets, " + (e.Subtotal is decimal price ? $"{price:C2} before tax." : "no price yet.");
        }
        return "Whole job now: " + Of(Before) + (Changed == 0 ? "" : "\nWith these heights: " + Of(After));
    }

    // What Apply saves. An entry that changes nothing is refused, so it never takes up an undo step.
    public Project Save()
    {
        Rules.Require(Items.Length > 0, "Type a height for at least one page first.");
        Rules.Require(Changed > 0, "Nothing would change. The lines under each page say why.");
        return After;
    }

    // For the status line after saving. A wall that could not take its height is named again,
    // at most five of them, because the status line is one line and the rest would be cut off.
    public string Done()
    {
        int ceilings = Items.Count(i => i.Changes && i.Ceiling), walls = Changed - ceilings;
        string saved = string.Join(" and ", new[] { (N: walls, Kind: "wall"), (N: ceilings, Kind: "ceiling") }.Where(x => x.N > 0).Select(x => FloorHeights.Count(x.N, x.Kind)));
        var refused = Items.Where(i => i.Refused).Select(i => $"page {i.Page} wall {i.Name}").ToArray();
        return $"Heights saved for {saved}. Undo edit puts them all back." + (refused.Length == 0 ? "" : $" Not changed because of an opening: {string.Join(", ", refused.Take(5))}{(refused.Length > 5 ? $" and {refused.Length - 5} more" : "")}.");
    }
}

public static class FloorHeights
{
    // Never changed here, with or without the replace tick.
    public const string Locked = "locked", BulkheadSide = "part of a bulkhead", Varies = "the height varies along the wall",
        Vault = "part of a vault", Raised = "raised above the floor", Sloped = "sloped", Lowered = "a bulkhead or soffit",
        Disagree = "the drawings disagree. Settle this in Heights", Unclear = "a height note fits more than one room. Settle this in Heights";
    // Kept unless the replace tick is on.
    public const string Entered = "entered earlier", FromDrawings = "read from the drawings earlier", Checked = "marked as checked",
        Own = "the height may have been typed for that room in the scan";
    internal static bool Replaceable(string why) => why is Entered or FromDrawings or Checked or Own;

    // Begins with "Manual", so readiness, the review queue, the colours and Auto heights all treat it as a
    // height entered by hand. It must not begin like a tool's own source (Manual vault, Manual gable). Saved
    // projects carry this text and ScanHeight looks for it, so it must stay the same.
    public static string Source(int page) => $"Manual • entered by hand for the whole floor • page {page}";

    internal static string Ft(decimal feet) => $"{feet:0.###} ft";
    internal static string Count(int n, string kind) => $"{n} {kind}{(n == 1 ? "" : "s")}";
    // The heights these measurements have now, each value once.
    internal static string Now(IEnumerable<FloorItem> items)
    {
        var all = items.Select(i => i.Now).Distinct().Order().Select(h => h is decimal feet ? Ft(feet) : "blank").ToArray();
        return all.Length <= 4 ? string.Join(", ", all) : $"{all[0]} to {all[^1]}";
    }

    static bool Unsettled(Trace t) => HeightStatus.Unresolved(t.HeightStatus);

    // A height for the whole floor is wrong for these surfaces, or somebody has already confirmed them. A
    // conflict or an ambiguous room must be settled by the contractor for that room (HeightStatus.Unresolved):
    // one number for the floor does not say which of the notes is right.
    static string? Never(Trace t)
    {
        if (t.Locked) return Locked;
        if (Unsettled(t)) return t.HeightStatus == HeightStatus.Conflict ? Disagree : Unclear;
        if (HeightResolver.Protected(t) != null) return t.Ceiling ? Vault : t.Tops != null ? Varies : BulkheadSide;
        var kind = SurfaceKind.Of(t);
        if (!t.Ceiling) return kind == SurfaceKind.BulkheadSide ? BulkheadSide : t.CeilingLevel > 0 ? Raised : null;
        return t.RisePer12 > 0 || kind is SurfaceKind.Sloped or SurfaceKind.Vaulted or SurfaceKind.Cathedral ? Sloped
            : kind is SurfaceKind.Bulkhead or SurfaceKind.Soffit ? Lowered : null;
    }

    // A height somebody gave this one measurement. It stays unless the replace tick is on.
    static string? Keeps(Trace t, decimal? scan)
    {
        bool byHand = t.HeightSource?.StartsWith("Manual", StringComparison.Ordinal) == true;
        if (t.Ceiling) return t.CeilingLevel == null ? null : t.HeightSource == null || byHand ? Entered : FromDrawings;
        if (t.HeightSource != null) return byHand ? Entered : FromDrawings;
        // A wall drawn by hand always got its height in the wall form, but early versions did not record that.
        // A Missing mark only says the drawings gave no height: the typed one is still the user's.
        if (t.ScannedRoom == null) return Entered;
        return t.Reviewed ? Checked : t.Height != scan ? Own : null;
    }

    // Scan building gives every wall the height from its settings and records no source, so those walls still
    // need their own height. Its review also lets the user type another height for one room, which only 0.2.3.7
    // and later record. Only when all these walls on the page share one height is it taken as the one from the settings.
    // The most common height is not enough: it is a typed one when most rooms were given their own. When walls
    // on this page were entered here before, the ones without a source were left out then, so they stay too.
    static decimal? ScanHeight(IEnumerable<Trace> page)
    {
        var walls = page.Where(t => !t.Ceiling).ToArray();
        if (walls.Any(t => t.HeightSource == Source(t.Page))) return null;
        var heights = walls.Where(t => t.ScannedRoom != null && t.HeightSource == null).Select(t => t.Height).Distinct().ToArray();
        return heights.Length == 1 ? heights[0] : null;
    }

    // The pages the window lists.
    public static FloorRow[] Rows(Project job, Func<int, string?> storey) => job.Traces.GroupBy(t => t.Page).OrderBy(g => g.Key).Select(page =>
    {
        var scan = ScanHeight(page);
        var walls = page.Where(t => !t.Ceiling).ToArray();
        var ceilings = page.Where(t => t.Ceiling).ToArray();
        return new FloorRow(page.Key, storey(page.Key),
            new(walls.Length, walls.Count(t => Never(t) == null && Keeps(t, scan) == null), walls.Count(t => Never(t) == null && Keeps(t, scan) == Own), walls.Count(Unsettled), scan),
            // A sloped, locked or lowered ceiling without a level is counted too: it needs one, but not from here.
            new(ceilings.Length, ceilings.Count(t => t.CeilingLevel == null && !Unsettled(t)), 0, ceilings.Count(Unsettled), null));
    }).ToArray();

    // Reads the two boxes of one page the way the Heights window reads a height.
    public static FloorEntry Read(int page, string wall, string ceiling) => new(page, Box($"Page {page}, wall height", wall), Box($"Page {page}, ceiling height", ceiling));
    static decimal? Box(string box, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        decimal feet;
        try { feet = Vertical.Dimension(text); }
        catch (Exception e) when (e is ArgumentException or FormatException or OverflowException)
        { throw new ArgumentException($"{box}: \"{text.Trim()}\" is not a height. Type it like 9, 9' 6\", 114\" or 2700 mm."); }
        Rules.Require(feet > 0, $"{box}: a height must be more than 0. Clear the box to change nothing.");
        Rules.Require(feet <= 500, $"{box}: {Ft(feet)} is too high. Add \" for inches or mm for millimetres.");
        return feet;
    }

    // Works out what the typed heights do, without saving anything. After is the project to save: it is the
    // same object as Before when nothing changes.
    public static FloorPlan Plan(Project job, IEnumerable<FloorEntry> entries, bool replace, bool locks)
    {
        var typed = entries.ToDictionary(e => e.Page);
        var traces = job.Traces.ToArray();
        List<FloorItem> items = [];
        foreach (var page in job.Traces.Select((t, at) => (Trace: t, At: at)).GroupBy(x => x.Trace.Page))
        {
            if (!typed.TryGetValue(page.Key, out var entry)) continue;
            var scan = ScanHeight(page.Select(x => x.Trace));
            // Numbered as in Auto heights and the page's own list: walls and ceilings together.
            int number = 0;
            foreach (var (t, at) in page)
            {
                number++;
                if ((t.Ceiling ? entry.Ceiling : entry.Wall) is not decimal feet) continue;
                string? why = Never(t) ?? (replace ? null : Keeps(t, scan));
                bool refused = false;
                if (why == null)
                {
                    // The same change as one height corrected by hand, with the source saying where it was typed.
                    var changed = ReviewBoard.WithHeight(t, feet) with { HeightSource = Source(t.Page) };
                    if (locks) changed = changed with { Locked = true, HeightStatus = HeightStatus.Confirmed };
                    try { changed.Quantify(job.Scales[t.Page]); traces[at] = changed; }
                    catch (ArgumentException) { why = Refusal(t, feet); refused = true; }
                }
                items.Add(new(t.Id, t.Page, t.Ceiling, $"#{number}" + (t.ScannedRoom == null ? "" : $" ({t.ScannedRoom})"), t.Ceiling ? t.CeilingLevel : t.Height, feet, why, refused));
            }
        }
        if (!items.Any(i => i.Changes)) return new(job, job, locks, [.. items]);
        var after = job with { Traces = traces };
        after.Calculate();
        return new(job, after, locks, [.. items]);
    }

    // Only an opening can stop a wall from taking a height between 0 and 500 ft (Trace.Quantify).
    static string Refusal(Trace t, decimal feet)
    {
        decimal tall = t.Openings.Max(o => o.Height), top = t.Openings.Max(o => o.Segment == null ? 0 : o.Sill + o.Height);
        var full = t.Openings.FirstOrDefault(o => o.Shape == OpeningShape.FullHeight);
        // 2700 mm and 8.858 ft look the same with three decimals. Then more are shown, or the reason would make no sense.
        string Show(decimal other, decimal value) => other != value && Ft(other) == Ft(value) ? $"{value:0.######} ft" : Ft(value);
        string Why(string opening, decimal reach, string end) => $"{opening} {Show(feet, reach)} {end}, so it cannot be {Show(reach, feet)}";
        return tall > feet ? Why("it has an opening", tall, "tall") : top > feet ? Why("an opening in it reaches", top, "above the floor")
            : full != null ? Why("its full-height opening is", full.Height, "tall") : $"its openings are larger than the wall would be, so it cannot be {Ft(feet)}";
    }

    // The kinds of room heights worth showing beside the boxes, in the order they are listed.
    static readonly (string Surface, string Name)[] Listed = [("Wall", "wall"), ("Top AFF", "top of wall"), ("Top", "top of wall"), ("Plate", "top of plate"),
        ("Ceiling", "ceiling"), ("Ceiling datum", "ceiling"), ("Acoustic", "acoustic ceiling"), ("Bulkhead", "bulkhead"), ("Pony wall", "pony wall"),
        ("Structure", "underside of structure"), ("Structure AFF", "underside of structure")];

    // What Auto heights has already read, for reference only: one line for each page and value, with the text it
    // came from to compare with the drawing. Levels and elevations are not room heights, and a corrected OCR
    // reading that nobody confirmed is left out.
    static IEnumerable<string> RoomHeights(IEnumerable<HeightNote> notes) => notes
        .Where(n => Listed.Any(p => p.Surface == n.Surface) && n.Rise == null && !n.Datum && !Vertical.IsElevation(n) && n.Feet is >= 3 and <= 60)
        .GroupBy(n => (n.Page, Kind: Listed.First(p => p.Surface == n.Surface).Name, n.Feet, Caution: n.Corrected != null ? " • corrected by you" :
            (n.Unit is null or Vertical.MetricDrawing or Vertical.MetresMetric or Vertical.FeetImperial ? "" : " • no unit printed, check it") + (n.Method == OcrText.Method ? " • read from a scan, check the digits" : "") + (n.Finish == null ? "" : " • " + n.Finish) + (n.Point == null ? "" : " • " + n.Point) + (n.Pointed ? " • a line with an arrow or a dot runs from it to another place, check which ceiling it means" : "") +
            (n.From == null ? "" : " • worked out from two elevations, check that both are measured from the same level") + (n.Point == null && CeilingNotes.Low(n) ? " • " + PickedNotes.LowCeiling : "")))
        .OrderBy(g => g.Key.Page).ThenBy(g => Array.FindIndex(Listed, p => p.Name == g.Key.Kind)).ThenByDescending(g => g.Count()).ThenBy(g => g.Key.Feet)
        .Select(g =>
        {
            string text = g.MinBy(n => n.Line.Length)!.Line.Trim();
            return $"Page {g.Key.Page} • {g.Key.Kind} {Ft(g.Key.Feet)} • \"{(text.Length > 60 ? text[..60] + "…" : text)}\"" + (g.Count() > 1 ? $" • {g.Count()} times" : "") + g.Key.Caution;
        });

    // Many drawings print only floor levels. The height from floor to floor is then all there is to compare with,
    // but it includes the floor structure, so every line says it is not a wall height.
    public static string[] Found(IEnumerable<HeightNote> notes)
    {
        var read = notes.Where(n => n.Method != OcrText.Suggested).ToArray();
        return [.. RoomHeights(read), .. Vertical.Intervals(read).Where(x => x.Feet is >= 3 and <= 60).GroupBy(x => (x.From, x.To, x.Feet)).Select(g =>
            $"{(g.Count() == 1 ? "Page" : "Pages")} {string.Join(", ", g.Select(x => x.Page))} • {g.Key.From} to {g.Key.To} {Ft(g.Key.Feet)} • floor to floor, not a wall or ceiling height")];
    }
}
