using System.Text.RegularExpressions;
namespace Drywall;

// Section 8: what kind of text a page carries, so pages whose embedded text cannot be trusted
// are read by OCR too. The embedded text itself is always kept.
public static class PageQuality
{
    public const string Good = "Text layer", Sparse = "Little text", Corrupted = "Corrupted text layer", Overlay = "Scan with a text overlay",
        Outlined = "No text layer, vector drawing", Image = "No text layer, image or blank";

    public record Result(string Kind, bool NeedsOcr, string Why, int Characters, double Unreadable, int DrawingWords)
    {
        // The page's text was added by a scanner's own text recognition, so its digits are no surer than OCR's.
        public bool Scanner { get; init; }
    }

    static readonly Regex Words = new(@"\b(?:FLOOR|PLAN|LEVEL|WALL|WALLS|CEILING|CLG|DOOR|DOORS|WINDOW|SCALE|NOTES?|SECTION|ELEVATION|DETAIL|ROOM|THE|AND|OF|TO|TYP|SEE|GWB|GYP|BOARD|ROOF|STAIR|BEDROOM|KITCHEN|BATH|SUITE|UNIT|DRAWING|PROJECT|DATE|SHEET|REVISION|ISSUED|FOR|NEW|EXISTING|FINISH|CONCRETE|STEEL|WOOD|STUD|INSULATION|EXTERIOR|INTERIOR|MAIN|BASEMENT|GRADE|SLAB|T/O|U/S|NTS|ARCHITECT|CONSTRUCTION|PERMIT|NORTH)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // Characters that do not belong in drawing text: private-use code points (fonts with no
    // Unicode mapping), replacement characters, and control characters other than line breaks.
    static bool Unreadable(char c) => c is >= '\uE000' and <= '\uF8FF' or '\uFFFD' or '\uFFFE' || char.IsControl(c) && c is not ('\r' or '\n' or '\t') || char.IsSurrogate(c);

    public static Result Classify(string text, int strokes, double images = 0, bool scanner = false)
    {
        int chars = text.Count(c => !char.IsWhiteSpace(c));
        if (chars == 0)
            return strokes >= 2000
                ? new(Outlined, true, $"no text layer but {strokes} strokes: the lettering is probably drawn as outlines", 0, 0, 0)
                : new(Image, true, "no text layer: a scan, an image, or a blank page", 0, 0, 0);
        if (scanner)
            return new(Overlay, true, "a scan whose text was added by a scanner's text recognition", chars, 0, Words.Matches(text).Count) { Scanner = true };
        double bad = text.Count(Unreadable) / (double)chars;
        int words = Words.Matches(text).Count;
        if (bad >= .25) return new(Corrupted, true, $"{bad:P0} of the characters have no readable mapping", chars, bad, words);
        // A long text with no drawing words at all and few digits is a font with a scrambled mapping.
        int letters = text.Count(char.IsLetter), digits = text.Count(char.IsDigit);
        if (chars >= 300 && words == 0 && letters > 3 * Math.Max(1, digits))
            return new(Corrupted, true, $"{chars} characters but none of the usual drawing words: the font mapping looks scrambled", chars, bad, words);
        // A scanned sheet with typed text added (a title block or stamp): the drawing itself is the image.
        if (images >= .5 && chars < 1500)
            return new(Overlay, true, $"a scanned image covers {images:P0} of the page and only {chars} characters are text", chars, bad, words);
        if (chars < 40 && strokes >= 5000)
            return new(Sparse, true, $"only {chars} characters on a page with {strokes} strokes: most lettering is probably outlines", chars, bad, words);
        return new(Good, false, "readable text layer", chars, bad, words);
    }
}
