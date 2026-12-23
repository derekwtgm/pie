using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// One line of text recognized on a page image, in image pixels (left, top, width, height).
public record OcrLine(string Text,double X,double Y,double Width,double Height);

// Turns OCR output into the same positioned text the PDF reader produces, so scanned pages
// go through the same height reading. Notes read this way are marked "OCR" and never
// rated above Low: a misread digit (6 for 8) looks exactly like a real note.
public static class OcrText
{
    public const string Method="OCR";
    // A reading that only appears after an OCR correction candidate (TIO→T/O, 9-O→9'-0" ...). It is listed for
    // the contractor to pick, never proposed automatically; the raw OCR text is kept in its line.
    public const string Suggested="OCR correction candidate (unconfirmed)";

    // The value is still text recognition's own: read by OCR or suggested from it, and never entered by the contractor.
    public static bool Unconfirmed(HeightNote n)=>n.Method is Method or Suggested && !Corrections.GivesValue(n);

    // The page's OCR lines with every candidate correction applied, and for each corrected line what it was read as.
    public static (List<TextPiece> Lines,Dictionary<string,(string Raw,string Why)> Changed) Corrected(IReadOnlyList<TextPiece> lines)
    {
        var changed=new Dictionary<string,(string,string)>();
        var output=new List<TextPiece>();
        foreach(var piece in lines)
        {
            var why=new List<string>();
            string label=OcrCandidates.Labels(piece.Text).Last();
            if(label!=piece.Text) why.Add("datum label");
            var tokens=label.Split(' ').Select(t=>
            {
                var c=OcrCandidates.For(t).FirstOrDefault();
                if(c==null) return t;
                why.Add(c.Why);
                return c.Suggested;
            });
            string text=string.Join(' ',tokens);
            if(text!=piece.Text){changed.TryAdd(text,(piece.Text,string.Join(", ",why.Distinct())));output.Add(piece with {Text=text});}
            else output.Add(piece);
        }
        return (output,changed);
    }

    // Tab-separated "left top width height text" lines, numbers in invariant culture.
    // Malformed lines are ignored rather than guessed. Top is where the picture read starts on the whole page, in pixels.
    public static List<OcrLine> Parse(string output,int top=0)
    {
        var lines=new List<OcrLine>();
        foreach(var raw in output.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries))
        {
            var part=raw.Split('\t',5);
            if(part.Length<5) continue;
            var n=new double[4];
            bool ok=true;
            for(int i=0;i<4;i++) ok&=double.TryParse(part[i],NumberStyles.Float,CultureInfo.InvariantCulture,out n[i]) && double.IsFinite(n[i]);
            if(!ok || n[2]<=0 || n[3]<=0 || string.IsNullOrWhiteSpace(part[4])) continue;
            lines.Add(new(part[4].Trim(),n[0],n[1]+top,n[2],n[3]));
        }
        return lines;
    }

    static readonly Regex LetterO=new(@"(?<=[\d'""])[Oo](?=[\d'""-])|(?<=\d)[Oo](?=\b)|(?<=[-\s'])[Oo](?=\s?"")",RegexOptions.None,TimeSpan.FromSeconds(10));
    // Typographic quotes and primes become the plain marks the reader expects; a letter O
    // sitting inside a number is a zero. Nothing else is changed.
    public static string Clean(string text)
    {
        var s=text.Replace('\u2019','\'').Replace('\u2018','\'').Replace('\u2032','\'').Replace('\u00B4','\'')
            .Replace('\u201C','"').Replace('\u201D','"').Replace('\u2033','"').Replace("''","\"");
        return LetterO.Replace(s,"0");
    }

    // Image pixels to page units (1000 across). Lines found twice where tiles overlap are kept once.
    public static List<TextPiece> Pieces(IEnumerable<OcrLine> lines,int pixelWidth)
    {
        Rules.Require(pixelWidth>0,"Image width must be positive.");
        double k=1000d/pixelWidth;
        var pieces=new List<TextPiece>();
        foreach(var l in lines)
        {
            var piece=new TextPiece(Clean(l.Text),new((l.X+l.Width/2)*k,(l.Y+l.Height/2)*k),l.Height*k);
            if(pieces.Any(p=>p.Text==piece.Text && p.At.Distance(piece.At)<Math.Max(p.Size,piece.Size))) continue;
            pieces.Add(piece);
        }
        // Fixed order so results do not depend on the order the engine reports lines or tiles.
        return pieces.OrderBy(p=>p.At.Y).ThenBy(p=>p.At.X).ThenBy(p=>p.Text,StringComparer.Ordinal).ToList();
    }
}
