using System.Runtime.InteropServices;

namespace Drywall;

// The characters of a page as PDFium reads them, with two repairs. Some drawing programs put every character on the sheet by itself. PDFium then sometimes
// starts a new line in the middle of a number: 25'-8" came out as 2 and 5'-8". And where such lettering runs at an angle, it takes the second of two equal
// characters for a second print of the first and leaves it out: 22'-11 5/8" came out as 22'-1 5/8".
public sealed partial class Blueprint
{
    [DllImport(Lib)] static extern nint FPDFText_GetTextObject(nint text, int index);
    [DllImport(Lib)] static extern int FPDFText_GetCharOrigin(nint text, int index, out double x, out double y);
    [DllImport(Lib)] static extern int FPDFText_GetMatrix(nint text, int index, out Matrix matrix);
    [DllImport(Lib)] static extern double FPDFText_GetFontSize(nint text, int index);
    [DllImport(Lib)] static extern int FPDFTextObj_GetFontSize(nint obj, out float size);
    [DllImport(Lib)] static extern nint FPDFTextObj_GetFont(nint obj);
    [DllImport(Lib)] static extern int FPDFFont_GetGlyphWidth(nint font, uint character, float size, out float width);

    // A character and its box on the page. Boxed is false where PDFium gives no box.
    readonly record struct Letter(char C, bool Boxed, double L, double R, double B, double T);
    // Where a character stands: its origin, the direction of its line, the letter size along the line, and how far behind it the next one starts, in letter sizes.
    readonly record struct Stand(double X, double Y, double U, double V, double Em, double Wide)
    {
        public (double Along, double Across) To(double x, double y) => (((x - X) * U + (y - Y) * V) / Em, ((y - Y) * U - (x - X) * V) / Em);
    }
    // A character that was put on the sheet by itself, with its box measured from its origin. At is its number in the text of the page; one that was left out has the number of the character before it.
    sealed record Alone(int At, Letter Letter, Stand Stand, double L, double B, double R, double T);

    static Stand Place(Matrix m, double x, double y, double size, nint obj, char c)
    {
        double scale = Math.Max(1e-9, Math.Sqrt((double)m.A * m.A + (double)m.B * m.B));
        nint font = obj == 0 ? 0 : FPDFTextObj_GetFont(obj);
        double wide = font != 0 && FPDFFont_GetGlyphWidth(font, c, 1, out float w) != 0 && w is > .05f and < 2 ? w : .6;
        return new(x, y, m.A / scale, m.B / scale, Math.Max(1e-9, scale * size), wide);
    }

    // Nothing or a space when the second character follows the first on one line in the same lettering, null when it does not.
    static string? Between(Stand a, Stand b)
    {
        if (Math.Abs(a.Em - b.Em) > .02 * a.Em || a.U * b.U + a.V * b.V < .9995) return null;
        var (along, across) = a.To(b.X, b.Y);
        double gap = along - a.Wide;
        return Math.Abs(across) > .1 || gap is < -.35 or > .5 ? null : gap > .17 ? " " : "";
    }

    static List<Letter> Letters(nint page, nint text, int n)
    {
        var all = new List<Letter>(n);
        var owners = new Dictionary<nint, (int At, int Count)>();
        for (int i = 0; i < n; i++)
        {
            uint code = FPDFText_GetUnicode(text, i);
            char c = code <= 65535 ? (char)code : ' ';
            bool boxed = FPDFText_GetCharBox(text, i, out double l, out double r, out double b, out double t) != 0;
            all.Add(new(c, boxed, l, r, b, t));
            if (boxed && !char.IsWhiteSpace(c) && FPDFText_GetTextObject(text, i) is not 0 and var o) owners[o] = owners.TryGetValue(o, out var x) ? (x.At, x.Count + 1) : (i, 1);
        }
        var back = LeftOut(page, all, owners);

        bool Blank(int i) => !all[i].Boxed || char.IsWhiteSpace(all[i].C);
        Stand Standing(int i)
        {
            FPDFText_GetCharOrigin(text, i, out double x, out double y);
            FPDFText_GetMatrix(text, i, out var m);
            return Place(m, x, y, FPDFText_GetFontSize(text, i), FPDFText_GetTextObject(text, i), all[i].C);
        }
        var whole = new List<Letter>(n + back.Count);
        for (int i = 0; i < n; i++)
        {
            whole.Add(all[i]);
            if (Blank(i)) continue;
            Stand? last = null;
            void Space(string between) { if (between != "") whole.Add(new(' ', false, 0, 0, 0, 0)); }
            if (back.TryGetValue(i, out var put))
            {
                last = Standing(i);
                foreach (var p in put) { Space(Between(last.Value, p.Stand) ?? ""); whole.Add(p.Letter); last = p.Stand; }
            }
            // A line break, or whatever PDFium has put into the gap of a character that it left out.
            bool gap = put != null;
            int next = i + 1;
            for (; next < n && Blank(next); next++) gap |= all[next].C is '\r' or '\n';
            if (!gap || next == n || Between(last ?? Standing(i), Standing(next)) is not { } after) continue;
            Space(after);
            i = next - 1;
        }
        return whole;
    }

    // The characters that PDFium left out, by the number of the one before them.
    static Dictionary<int, List<Alone>> LeftOut(nint page, List<Letter> all, Dictionary<nint, (int At, int Count)> owners)
    {
        var back = new Dictionary<int, List<Alone>>();
        Walk(FPDFPage_CountObjects(page), k => FPDFPage_GetObject(page, k), new Matrix { A = 1, D = 1 }, 0);
        return back;

        void Walk(int count, Func<int, nint> get, Matrix outer, int depth)
        {
            // PDFium compares a text with the five texts before it.
            var before = new Queue<Alone?>();
            for (int i = 0; i < count; i++)
            {
                var o = get(i);
                int type = o == 0 ? 0 : FPDFPageObj_GetType(o);
                if (type is not (1 or 5) || FPDFPageObj_GetMatrix(o, out var own) == 0) continue;
                var at = Then(own, outer);
                if (type == 5) { if (depth < 5) Walk(FPDFFormObj_CountObjects(o), k => FPDFFormObj_GetObject(o, (uint)k), at, depth + 1); continue; }
                Alone? now = null;
                bool known = owners.TryGetValue(o, out var has);
                if ((!known || has.Count == 1) && FPDFTextObj_GetFontSize(o, out float size) != 0 && FPDFPageObj_GetBounds(o, out float l, out float b, out float r, out float t) != 0)
                {
                    Alone One(int number, Letter letter) => new(number, letter, Place(at, at.E, at.F, size, o, letter.C), l - own.E, b - own.F, r - own.E, t - own.F);
                    now = known ? One(has.At, all[has.At]) : Again(before, One(0, new(' ', false, 0, 0, 0, 0)), Next(i), One);
                }
                before.Enqueue(now);
                if (before.Count > 5) before.Dequeue();
            }

            (double X, double Y)? Next(int i)
            {
                while (++i < count) if (get(i) is not 0 and var o && FPDFPageObj_GetType(o) == 1) return FPDFPageObj_GetMatrix(o, out var own) == 0 ? null : Then(own, outer) is var at ? (at.E, at.F) : null;
                return null;
            }
        }

        // The object has no character, because PDFium took it for a second print of another one. It is one when a letter was put in its place just before or right after it.
        // Otherwise it is the same character as the one with the same box once more, and belongs behind the one that it follows in the line.
        Alone? Again(IEnumerable<Alone?> before, Alone bare, (double X, double Y)? next, Func<int, Letter, Alone> one)
        {
            var (x, y) = (bare.Stand.X, bare.Stand.Y);
            double small = .01 * Math.Max(bare.R - bare.L, bare.T - bare.B);
            bool Near(double a, double b) => Math.Abs(a - b) <= small;
            static double Far((double Along, double Across) step) => Math.Sqrt(step.Along * step.Along + step.Across * step.Across);
            double Away(Alone q) => Far(q.Stand.To(x, y));
            var others = before.OfType<Alone>().ToList();
            var twin = others.Where(q => Near(q.L, bare.L) && Near(q.B, bare.B) && Near(q.R, bare.R) && Near(q.T, bare.T)).MinBy(Away);
            if (twin == null) return null;
            var stand = one(0, twin.Letter).Stand;
            if (others.Any(q => Away(q) < .65 * (q.Stand.To(x, y).Along < 0 ? stand : q.Stand).Wide) || next is { } n && Far(stand.To(n.X, n.Y)) < .65 * stand.Wide) return null;
            var ahead = others.Where(q => Between(q.Stand, stand) != null).MinBy(Away);
            if (ahead == null) return null;
            double right = x - twin.Stand.X, up = y - twin.Stand.Y;
            var g = twin.Letter;
            var found = one(ahead.At, g with { L = g.L + right, R = g.R + right, B = g.B + up, T = g.T + up });
            if (!back.TryGetValue(ahead.At, out var list)) back[ahead.At] = list = [];
            list.Add(found);
            return found;
        }
    }
}
