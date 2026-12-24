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

    // Whether a piece of text is the name of a room: a word for a room and at most one more beside numbers and
    // signs. Longer ones are notes about a room.
    public static bool Title(string text)
    {
        if (text.Length > 30 || Fixture.IsMatch(text) || Note.IsMatch(text) || !(Wet.IsMatch(text) || Service.IsMatch(text) || Store.IsMatch(text) || Living.IsMatch(text))) return false;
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
