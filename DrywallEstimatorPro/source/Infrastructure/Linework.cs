using System.Runtime.InteropServices;

namespace Drywall;

// Straight strokes of a page's vector content, in page units (1,000 across), for dimension-line
// recognition. Drawing blocks (form objects) are opened and their placement applied. Curves are
// kept only as their end points, except a small round dot on a line (see Dots). At most 400,000 strokes are read from one page.
public sealed partial class Blueprint
{
    [DllImport(Lib)] static extern int FPDFFormObj_CountObjects(nint form);
    [DllImport(Lib)] static extern nint FPDFFormObj_GetObject(nint form, uint index);
    [DllImport(Lib)] static extern int FPDFPathSegment_GetClose(nint segment);
    [DllImport(Lib)] static extern int FPDFPath_GetDrawMode(nint path, out int fillmode, out int stroke);

    [DllImport(Lib)] static extern int FPDFPageObj_GetBounds(nint obj, out float left, out float bottom, out float right, out float top);
    public const int MaxStrokes = 400000;

    // Share of the page covered by raster images (scanned sheets), 0 to 1. Overlapping images
    // are not merged, so the figure is capped at 1.
    public double ImageCoverage(int number)
    {
        lock (Gate)
        {
            Rules.Require(doc != 0 && number >= 1 && number <= Count, "Page outside drawing.");
            var page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, "Cannot load page geometry.");
            try
            {
                double area = (double)FPDF_GetPageWidthF(page) * FPDF_GetPageHeightF(page), covered = 0;
                void Walk(nint obj, int depth)
                {
                    int type = FPDFPageObj_GetType(obj);
                    if (type == 3 && FPDFPageObj_GetBounds(obj, out float l, out float b, out float r, out float t) != 0)
                        covered += Math.Max(0, (double)r - l) * Math.Max(0, (double)t - b);
                    else if (type == 5 && depth < 8)
                        for (int i = 0, n = FPDFFormObj_CountObjects(obj); i < n; i++) { var c = FPDFFormObj_GetObject(obj, (uint)i); if (c != 0) Walk(c, depth + 1); }
                }
                for (int i = 0, n = FPDFPage_CountObjects(page); i < n; i++) { var o = FPDFPage_GetObject(page, i); if (o != 0) Walk(o, 0); }
                return area > 0 ? Math.Min(1, covered / area) : 0;
            }
            finally { FPDF_ClosePage(page); }
        }
    }

    static Matrix Then(Matrix inner, Matrix outer) => new()
    {
        A = inner.A * outer.A + inner.B * outer.C, B = inner.A * outer.B + inner.B * outer.D,
        C = inner.C * outer.A + inner.D * outer.C, D = inner.C * outer.B + inner.D * outer.D,
        E = inner.E * outer.A + inner.F * outer.C + outer.E, F = inner.E * outer.B + inner.F * outer.D + outer.F
    };

    public (List<Seg> Strokes, bool Truncated) Strokes(int number)
    {
        lock (Gate)
        {
            Rules.Require(doc != 0 && number >= 1 && number <= Count, "Page outside drawing.");
            var page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, "Cannot load page geometry.");
            try
            {
                int height = checked((int)Math.Round(100000.0 * FPDF_GetPageHeightF(page) / FPDF_GetPageWidthF(page)));
                var list = new List<Seg>(); var dots = new List<(Pt At, double Size)>();
                bool truncated = false;
                Pt Map(Matrix m, float x, float y)
                {
                    FPDF_PageToDevice(page, 0, 0, 100000, height, 0, m.A * x + m.C * y + m.E, m.B * x + m.D * y + m.F, out int u, out int v);
                    return new Pt(u / 100.0, v / 100.0);
                }
                void Walk(nint obj, Matrix parent, int depth)
                {
                    if (list.Count >= MaxStrokes) { truncated = true; return; }
                    int type = FPDFPageObj_GetType(obj);
                    if (FPDFPageObj_GetMatrix(obj, out var own) == 0) return;
                    var m = Then(own, parent);
                    if (type == 5 && depth < 8)
                    {
                        int n = FPDFFormObj_CountObjects(obj);
                        for (int i = 0; i < n; i++) { var child = FPDFFormObj_GetObject(obj, (uint)i); if (child != 0) Walk(child, m, depth + 1); }
                        return;
                    }
                    if (type != 2) return;
                    bool filled = FPDFPath_GetDrawMode(obj, out int fill, out _) != 0 && fill != 0;
                    int count = FPDFPath_CountSegments(obj);
                    Pt? current = null, start = null; int curves = 0, straight = 0; var round = new List<Pt>();
                    for (int j = 0; j < count; j++)
                    {
                        var s = FPDFPath_GetPathSegment(obj, j);
                        if (s == 0 || FPDFPathSegment_GetPoint(s, out float x, out float y) == 0) continue;
                        int kind = FPDFPathSegment_GetType(s);
                        var p = Map(m, x, y);
                        if (kind == 2) { current = start = p; continue; }           // move to
                        // curve: keep only its end points. Each curve is stored as two control points and its end.
                        if (kind == 1) { current = p; if (++curves % 3 == 0) round.Add(p); continue; }
                        if (current != p) straight++;
                        if (current is Pt a && a != p) list.Add(new Seg(a, p, filled));
                        current = p;
                        if (FPDFPathSegment_GetClose(s) != 0 && start is Pt b && b != p) { list.Add(new Seg(p, b, filled)); current = b; }
                        if (list.Count >= MaxStrokes) { truncated = true; return; }
                    }
                    if (filled && straight == 0 && Dot(round) is { } dot) dots.Add(dot);
                }
                var identity = new Matrix { A = 1, D = 1 };
                int objects = FPDFPage_CountObjects(page);
                for (int i = 0; i < objects && !truncated; i++) { var o = FPDFPage_GetObject(page, i); if (o != 0) Walk(o, identity, 0); }
                list.AddRange(Dots(dots, list));
                return (list, truncated);
            }
            finally { FPDF_ClosePage(page); }
        }
    }

    // Four or more curves whose ends lie on one small circle: its centre and diameter.
    static (Pt At, double Size)? Dot(List<Pt> ends)
    {
        if (ends.Count < 4) return null;
        var c = new Pt(ends.Average(p => p.X), ends.Average(p => p.Y));
        double low = ends.Min(c.Distance), high = ends.Max(c.Distance);
        return low > .125 && high <= 3 && high - low <= .15 * high + .02 ? (c, low + high) : null;
    }

    // Some drafters end dimension lines with round dots instead of ticks. A filled dot centred on a level or
    // upright line is given as the slanted stroke across it, which is how a tick is read. Dots anywhere along
    // the line count, not only at its ends: a chain of dimensions is one line with a dot between each two.
    // Dots that stand on no line (hatching, bullets) are left out.
    static List<Seg> Dots(List<(Pt At, double Size)> dots, List<Seg> strokes)
    {
        var found = new List<Seg>();
        if (dots.Count == 0) return found;
        ILookup<int, Seg> Lines(Func<Seg, double> across, Func<Seg, double> along, Func<Pt, double> at) =>
            strokes.Where(s => Math.Abs(along(s)) >= 6 && Math.Abs(across(s)) <= .02 * Math.Abs(along(s))).ToLookup(s => (int)Math.Floor(at(s.Mid)));
        var upright = Lines(s => s.Dx, s => s.Dy, p => p.X); var level = Lines(s => s.Dy, s => s.Dx, p => p.Y);
        foreach (var (at, size) in dots)
        {
            bool On(ILookup<int, Seg> lines, Func<Pt, double> across, Func<Pt, double> along) => Enumerable.Range((int)Math.Floor(across(at)) - 1, 3).SelectMany(k => lines[k])
                .Any(s => Math.Abs(across(s.Mid) - across(at)) <= .3 && along(at) >= Math.Min(along(s.A), along(s.B)) - .5 && along(at) <= Math.Max(along(s.A), along(s.B)) + .5);
            if (!On(upright, p => p.X, p => p.Y) && !On(level, p => p.Y, p => p.X)) continue;
            double r = Math.Clamp(size, .3, 4) / 2 * Math.Sqrt(.5);
            found.Add(new Seg(new(at.X - r, at.Y + r), new(at.X + r, at.Y - r), true));
        }
        return found;
    }
}
