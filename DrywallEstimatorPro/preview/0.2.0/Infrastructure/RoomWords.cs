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
