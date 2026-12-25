using System.Text.RegularExpressions;

namespace Drywall;

// What the words printed inside an outline say the room is used for. Unknown
// where the page has no text, no name is printed or the names contradict.
public enum RoomUse { Unknown, Wet, Service, Living }

public static class RoomWords
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    // Rooms with a tub, a shower or a counter along a wall, also as BATH1, BATH RM, EN SUITE, ENS., W/R and the like.
    // WR and PR are left out: they are printed for water resistant board and for pairs of doors too.
    static readonly Regex Wet = new(@"\b(BATHS?|BATH ?(ROOMS?|RM)|EN[ -]?SUITES?|ENS|WASH ?(ROOMS?|RM)|WSHRM|WC|W/C|W\.C|WATER CLOSETS?|TOILETS?|TOIL|TLT|POWDER|PDWR|PWDR|PWD|PDR|SHOWERS?|SHWR|UTR|LAVATORY|LAV|W/R|REST ?(ROOMS?|RM)|T&B)\d{0,2}\b", Options);
    // Rooms with shelves, machines or a counter along a wall.
    static readonly Regex Service = new(@"\b(LAUNDRY|LDRY|PANTRY|STORAGE|STOR|MECHANICAL|MECH|UTILITY|JANITOR)\b", Options);
    static readonly Regex Store = new(@"\b(CLOSETS?|CLO|CL|WIC|W\.I\.C|W\.I|WALK-?IN|LINEN|COATS?)\b", Options);
    static readonly Regex Living = new(@"\b(BED ?ROOM ?\d*|BDRM|LIVING|DINING|KITCHEN|FAMILY|OFFICE|DEN|STUDY|GARAGE|HALL|HALLWAY|FOYER|MEETING|CLASSROOM)\b", Options);

    // Notes are longer than names.
    static IEnumerable<string> Inside(IReadOnlyList<TextPiece>? words, Pt[] corners) =>
        words == null ? [] : words.Where(w => w.Text.Length <= 30 && new Space(corners, 0, []).Contains(w.At)).Select(w => w.Text);

    public static RoomUse Use(IReadOnlyList<TextPiece>? words, Pt[] corners)
    {
        var names = Inside(words, corners).ToArray();
        bool wet = names.Any(Wet.IsMatch), living = names.Any(Living.IsMatch);
        if (wet || living) return wet && living ? RoomUse.Unknown : wet ? RoomUse.Wet : RoomUse.Living;
        return names.Any(n => Service.IsMatch(n) || Store.IsMatch(n)) ? RoomUse.Service : RoomUse.Unknown;
    }

    // The names of a bathroom and of a living space or bedroom printed inside one outline, or null.
    // A note like SEE BATH DETAIL in a bedroom names no second room.
    public static (string Wet, string Living)? Two(IReadOnlyList<TextPiece>? words, Pt[] corners)
    {
        var names = Inside(words, corners).Where(n => !Note.IsMatch(n)).ToArray();
        return names.FirstOrDefault(n => Wet.IsMatch(n) && !Living.IsMatch(n)) is { } wet
            && names.FirstOrDefault(Living.IsMatch) is { } living ? (wet.Trim(), living.Trim()) : null;
    }

    static readonly Regex Bed = new(@"\bBED ?(ROOMS?|RM)|\bBDRM", Options);
    static readonly Regex Outside = new(@"\b(BALCONY|DECK|PATIO|TERRACE|PORCH|VERANDA|ROOF)\b", Options);
    // Printed for fixtures, centre lines and the like as often as for a room.
    static readonly Regex Fixture = new(@"^\W*(CL|SHOWERS?|SHWR|TOILETS?|TLT|COATS?|LINEN)\W*$", Options);

    // A size from a centre line or of a ceiling, not a closet.
    static readonly Regex Centre = new(@"^\W*CL\W*\d+ ?['’""″]", Options);

    // In a note that points somewhere else or names a part of a room.
    static readonly Regex Note = new(@"\b(SEE|REFER|DRAWINGS?|DWGS?|BELOW|ABOVE|DOORS?|WALLS?|ISLAND|TUB|ROD|CURB|SINK)\b", Options);

    // The names of two rooms inside one outline that cannot be one room, or null: a bathroom and a living space
    // or bedroom, or two bedrooms. Foot is a foot in page units, because a name may be printed twice in one room.
    public static (string First, string Second)? Apart(IReadOnlyList<TextPiece>? words, Pt[] corners, double foot)
    {
        if (words == null) return null;
        if (Two(words, corners) is { } two) return two;
        var beds = words.Where(w => Title(w.Text) && Bed.IsMatch(w.Text) && new Space(corners, 0, []).Contains(w.At)).ToArray();
        foreach (var a in beds)
        foreach (var b in beds)
            if (a.At.Distance(b.At) > 6 * foot) return (a.Text.Trim(), b.Text.Trim());
        return null;
    }

    // CL alone is left out: it is printed for centre lines too.
    static readonly Regex Closet = new(@"\b(CLOSETS?|CLO|WIC|W\.I\.C|W\.I|WALK-?IN|LINEN|COATS?)\b", Options);

    // Hooks and shelves, wrought iron (W.I.) and powder coated metal, not a closet or a powder room.
    static readonly Regex Fitting = new(@"\b(HOOKS?|RACKS?|SHELF|SHELVES|SHELVING|CABINETS?|RAIL|RAILS|RAILINGS?|GUARDS?|GATES?|COATED|COATING|POWDER ?COAT)\b", Options);

    // Rooms for coats, linen or cold storage and a clinic. They hold one of these words but may be of any size, and are not a closet of the room beside them.
    static readonly Regex Roomy = new(@"\bWALK-?IN +(COOLERS?|FREEZERS?|FRIDGES?|REFRIGERATORS?|CLINICS?)\b|\b(CLEAN|SOILED|DIRTY) +LINEN\b|\b(LINEN|COATS?) +(STORAGE|STOR|ROOMS?|RM|CHECK)\b", Options);

    // The names of a closet and of a living space or bedroom printed inside one outline, or null.
    public static (string Closet, string Living)? WithCloset(IReadOnlyList<TextPiece>? words, Pt[] corners)
    {
        var names = Inside(words, corners).Where(n => Title(n) && !Fitting.IsMatch(n)).ToArray();
        return names.FirstOrDefault(n => Closet.IsMatch(n) && !Roomy.IsMatch(n) && !Living.IsMatch(n) && !Wet.IsMatch(n)) is { } closet
            && names.FirstOrDefault(Living.IsMatch) is { } living ? (closet.Trim(), living.Trim()) : null;
    }

    // The room name that a side of an outline with no other room name in it runs through, or null. Less than this share of the
    // lettering on either side of the line is a name printed close to a wall.
    const double Edge = .15;
    public static string? Cut(IReadOnlyList<TextPiece>? words, Pt[] corners)
    {
        double left = corners.Min(c => c.X), right = corners.Max(c => c.X), top = corners.Min(c => c.Y), bottom = corners.Max(c => c.Y);
        string? cut = null;
        var space = new Space(corners, 0, []);
        foreach (var w in words ?? [])
        {
            if (w.W <= 0 || w.H <= 0 || w.At.X + w.W < left || w.At.X - w.W > right || w.At.Y + w.H < top || w.At.Y - w.H > bottom || !Title(w.Text)) continue;
            // A grid of 100 points over the lettering.
            int inside = Enumerable.Range(0, 100).Count(i => space.Contains(new(w.At.X + ((i % 10 + .5) / 10 - .5) * w.W, w.At.Y + ((i / 10 + .5) / 10 - .5) * w.H)));
            if (inside > 100 * (1 - Edge)) return null;
            if (inside > 100 * Edge) cut ??= w.Text.Trim();
        }
        return cut;
    }

    // Square feet that rooms with these names hardly ever have. The largest measured on 64 real plans are a closet of 64,
    // a walk-in closet of 91, a powder room of 39, a pantry of 56, an ensuite of 129 and a toilet room of 88. Public toilet
    // rooms are much larger, and no elevator was measured: its limit is a car 10 by 12 ft. The limits lie well above
    // these sizes, so that a large room is not asked about.
    const double LargestCloset = 100, LargestWalkIn = 150, LargestPowder = 60, LargestPantry = 120, LargestBath = 250, LargestToilets = 500, LargestElevator = 120;
    // The first that fits a name counts. CL alone also stands for a centre line, and a name with a second room in it may be of any size.
    static readonly (Regex Name, double Largest)[] Limits =
    [
        // ELEV with a longer number or feet behind it is the level of a floor.
        (new(@"^\W*(ELEVATORS?\W*(NO|SHAFT)?[\W\d]*|ELEV\W*((NO|SHAFT)\W*)?\d?[\s.)]*)$", Options), LargestElevator),
        (new(@"\b(WIC|W\.I\.C|W\.I|WALK-?IN)\b", Options), LargestWalkIn),
        (new(@"\b(WC|W/C|W\.C|WATER CLOSETS?|TOILETS?|TOIL|TLT|WASH ?(ROOMS?|RM)|WSHRM|LAVATORY|LAV|W/R|REST ?(ROOMS?|RM))\d{0,2}\b", Options), LargestToilets),
        (new(@"\b(CLOSETS?|CLO|LINEN|COATS?)\b", Options), LargestCloset),
        (new(@"\b(POWDER|PDWR|PWDR|PWD|PDR)\b", Options), LargestPowder),
        (new(@"\b(BATHS?|BATH ?(ROOMS?|RM)|EN[ -]?SUITES?|ENS)\d{0,2}\b", Options), LargestBath),
        (new(@"\bPANTRY\b", Options), LargestPantry),
    ];

    // The name of a small room inside an outline far too large for it, or null. Every room name inside must be of that
    // kind: next to the name of a larger room the outline may be that one.
    public static string? TooLarge(IReadOnlyList<TextPiece>? words, Pt[] corners, double area)
    {
        string? small = null;
        double limit = 0;
        foreach (var name in Inside(words, corners).Where(n => Title(n) && !Fitting.IsMatch(n) || Limits[0].Name.IsMatch(n)))
        {
            var fits = Limits.FirstOrDefault(l => l.Name.IsMatch(name));
            if (fits.Name == null || Living.IsMatch(name) || Roomy.IsMatch(name)) return null;
            if (fits.Largest > limit) (small, limit) = (name.Trim(), fits.Largest);
        }
        return small != null && area > limit ? small : null;
    }

    // Whether a piece of text is the name of a room: a word for a room and at most one more beside numbers and
    // signs. Longer ones are notes about a room.
    public static bool Title(string text)
    {
        if (text.Length > 30 || Fixture.IsMatch(text) || Centre.IsMatch(text) || Note.IsMatch(text) || !(Wet.IsMatch(text) || Service.IsMatch(text) || Store.IsMatch(text) || Living.IsMatch(text))) return false;
        string rest = Living.Replace(Store.Replace(Service.Replace(Wet.Replace(text, " "), " "), " "), " ");
        return Regex.Matches(rest, @"\p{L}{2,}").Count(m => !Room.IsMatch(m.Value)) <= 1;
    }
    static readonly Regex Room = new("^(ROOMS?|RM|AREA|AND)$", Options);

    // Whether the name of a room is printed inside an outline.
    public static bool Named(IReadOnlyList<TextPiece>? words, Pt[] corners) => Inside(words, corners).Any(Title);

    // Whether an outline holds the name of a place outside the rooms and none of a room.
    public static bool Outdoors(IReadOnlyList<TextPiece>? words, Pt[] corners) => Inside(words, corners).Any(n => Outside.IsMatch(n)) && !Named(words, corners);

    // Whether a name, or one of the names printed inside an outline, is that of a
    // bathroom of any kind, also when another room is named there too.
    public static bool Bathroom(string name) => Wet.IsMatch(name);
    public static bool Bathroom(IReadOnlyList<TextPiece>? words, Pt[] corners) => Inside(words, corners).Any(Wet.IsMatch);

    // The words printed on a page, or null where they cannot be read. Rooms are then found by their walls alone.
    public static IReadOnlyList<TextPiece>? Of(Blueprint? plan, int page)
    {
        try { return plan?.Pieces(page).Lines; }
        catch (ArgumentException) { return null; }
    }
}
