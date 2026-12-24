using System.Text.RegularExpressions;
namespace Drywall;

// Section 9: every height reading is put in one class before it may be used.
//   Applicable  a room, wall, ceiling, plate or bulkhead height that can set a measurement.
//   Contextual  a datum, floor, structure or storey value used to work out heights, not set directly.
//   Duplicate   the same text at the same place on another sheet (a reissued or repeated sheet).
//   Unrelated   site grades and spot elevations, and other values outside the building's drywall.
//   Ambiguous   a value whose unit (metres or feet) the drawing does not settle.
//   Rejected    a value no room or wall could have (under 3 ft or over 60 ft for a room height).
// Unrelated and rejected readings are left out of Auto heights; the others are kept, and
// duplicates still count only once as evidence.
public static class Readings
{
    public const string Applicable = "Applicable", Contextual = "Contextual", Duplicate = "Duplicate",
        Unrelated = "Unrelated", Ambiguous = "Ambiguous", Rejected = "Rejected";
    public static readonly string[] Classes = [Applicable, Contextual, Duplicate, Unrelated, Ambiguous, Rejected];

    public record Classified(HeightNote Note, string Class, string Why);

    static readonly string[] RoomHeights = ["Ceiling", "Wall", "Plate", "Bulkhead", "Pony wall", "Acoustic", "Top", "Top AFF"];
    static readonly string[] Datums = ["Level", "Floor", "Floor AFF", "Structure", "Structure AFF", "Ceiling datum", "Floor to floor", "Foundation wall"];
    static readonly Regex Site = new(@"\b(?:SITE|GRADING|LANDSCAPE|CIVIL|SERVICING|EROSION|STORM(?:WATER)?)\s+(?:PLAN|LAYOUT|DRAWING)\b|\bSPOT\s+EL", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    // Values outside the finished rooms anywhere in a set.
    static readonly Regex Outside = new(@"\b(?:FOOTINGS?|FTG|PARAPET|TOP OF (?:CURB|WALL CAP|FOOTING)|T/O (?:PARAPET|FOOTING|FTG|CURB)|INVERT|INV|RIM|CATCH ?BASIN|MANHOLE)\b", RegexOptions.CultureInvariant);
    // On a site sheet, ground grades and spot levels as well.
    static readonly Regex Ground = new(@"\b(?:SPOT|GRADE|GRD|FIN(?:ISHED)? GRADE|EXIST(?:ING)? GRADE|TOP OF (?:WALK|PAVING|ASPHALT)|TW|BW|TC|BC|SWALE|BERM)\b", RegexOptions.CultureInvariant);

    // A page is a site sheet when its title (among its largest lettering) names a site, grading,
    // landscape or civil plan. A sheet index or a "SEE SITE PLAN" note in small text does not count.
    public static bool SitePage(IReadOnlyList<TextPiece> lines)
    {
        if (lines.Count == 0) return false;
        double big = lines.Max(l => l.Size);
        return lines.Where(l => l.Size >= .7 * big && l.Text.Length <= 60).Any(l => Site.IsMatch(Vertical.Normal(l.Text)) && !l.Text.Contains("SEE", StringComparison.OrdinalIgnoreCase));
    }

    // A room is never lower than 3 ft. A pony, knee or half wall often is: under 1 ft it is a curb.
    static decimal Least(HeightNote n) => n.Surface == "Pony wall" ? 1 : 3;

    public static List<Classified> Classify(IReadOnlyList<HeightNote> notes, Func<int, bool> sitePage)
    {
        var result = new List<Classified>(notes.Count);
        // The first sheet carrying a given text at a given spot is the source; later copies are duplicates.
        var first = new Dictionary<(string, decimal, string, double, double), int>();
        foreach (var n in notes.OrderBy(n => n.Page))
        {
            if (n.At is not Pt at) continue;
            var key = (n.Surface, n.Feet, Vertical.Normal(n.Line), Math.Round(at.X / 5), Math.Round(at.Y / 5));
            if (!first.ContainsKey(key)) first[key] = n.Page;
        }
        foreach (var n in notes)
        {
            string line = Vertical.Normal(n.Line);
            if (RoomHeights.Contains(n.Surface) && n.HasValue && n.Rise == null && !n.Datum && !Vertical.IsElevation(n) && n.Feet < Least(n))
                result.Add(new(n, Rejected, $"{n.Feet:0.##} ft is not a possible {n.Surface.ToLowerInvariant()} height"));
            else if (sitePage(n.Page) && Ground.IsMatch(line))
                result.Add(new(n, Unrelated, "site sheet: a ground grade or spot level, not part of the drywall"));
            else if (Outside.IsMatch(line) && !RoomHeights.Contains(n.Surface))
                result.Add(new(n, Unrelated, "a grade, footing, parapet or roof value outside the finished rooms"));
            else if (n.At is Pt at && first.TryGetValue((n.Surface, n.Feet, line, Math.Round(at.X / 5), Math.Round(at.Y / 5)), out int src) && src < n.Page)
                result.Add(new(n, Duplicate, $"same text at the same place as on page {src}"));
            else if (n.Unit is Vertical.MetresOrFeet or Vertical.ElevationUnconfirmed)
                result.Add(new(n, Ambiguous, "the drawing does not settle whether this is metres or feet"));
            else if (n.Point != null)
                result.Add(new(n, Contextual, "the height at the high or low point of a ceiling that is not flat"));
            else if (Datums.Contains(n.Surface) || n.Datum || Vertical.IsElevation(n))
                result.Add(new(n, Contextual, "a datum or storey value, used to work out heights"));
            else if (RoomHeights.Contains(n.Surface) && n.Feet > 60)
                result.Add(new(n, Contextual, $"{n.Feet:0.##} ft is an elevation, not a room height"));
            else
                result.Add(new(n, Applicable, RoomHeights.Contains(n.Surface) ? "a room height" : $"{n.Surface.ToLowerInvariant()} reading"));
        }
        return result;
    }

    public static bool Usable(string c) => c is not (Unrelated or Rejected);
}
