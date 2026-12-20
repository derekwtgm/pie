using System.Runtime.InteropServices;

namespace Drywall;

// Straight strokes of a page's vector content, in page units (1,000 across), for dimension-line
// recognition. Drawing blocks (form objects) are opened and their placement applied. Curves are
// kept only as their end points. At most 400,000 strokes are read from one page.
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
                var list = new List<Seg>();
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
                    Pt? current = null, start = null;
                    for (int j = 0; j < count; j++)
                    {
                        var s = FPDFPath_GetPathSegment(obj, j);
                        if (s == 0 || FPDFPathSegment_GetPoint(s, out float x, out float y) == 0) continue;
                        int kind = FPDFPathSegment_GetType(s);
                        var p = Map(m, x, y);
                        if (kind == 2) { current = start = p; continue; }           // move to
                        if (kind == 1) { current = p; continue; }                       // curve: keep only its end points
                        if (current is Pt a && a != p) list.Add(new Seg(a, p, filled));
                        current = p;
                        if (FPDFPathSegment_GetClose(s) != 0 && start is Pt b && b != p) { list.Add(new Seg(p, b, filled)); current = b; }
                        if (list.Count >= MaxStrokes) { truncated = true; return; }
                    }
                }
                var identity = new Matrix { A = 1, D = 1 };
                int objects = FPDFPage_CountObjects(page);
                for (int i = 0; i < objects && !truncated; i++) { var o = FPDFPage_GetObject(page, i); if (o != 0) Walk(o, identity, 0); }
                return (list, truncated);
            }
            finally { FPDF_ClosePage(page); }
        }
    }
}
