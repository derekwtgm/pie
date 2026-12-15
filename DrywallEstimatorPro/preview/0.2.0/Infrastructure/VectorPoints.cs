using System.Runtime.InteropServices;

namespace Drywall;

public sealed partial class Blueprint
{
    [StructLayout(LayoutKind.Sequential)]
    struct Matrix { public float A, B, C, D, E, F; }
    [DllImport(Lib)] static extern int FPDFPage_CountObjects(nint page);
    [DllImport(Lib)] static extern nint FPDFPage_GetObject(nint page, int index);
    [DllImport(Lib)] static extern int FPDFPageObj_GetType(nint obj);
    [DllImport(Lib)] static extern int FPDFPageObj_GetMatrix(nint obj, out Matrix matrix);
    [DllImport(Lib)] static extern int FPDFPath_CountSegments(nint path);
    [DllImport(Lib)] static extern nint FPDFPath_GetPathSegment(nint path, int index);
    [DllImport(Lib)] static extern int FPDFPathSegment_GetType(nint segment);
    [DllImport(Lib)] static extern int FPDFPathSegment_GetPoint(nint segment, out float x, out float y);
    [DllImport(Lib)] static extern int FPDF_PageToDevice(nint page, int startX, int startY, int sizeX, int sizeY,
        int rotate, double x, double y, out int deviceX, out int deviceY);

    public Task<Pt[]> Vertices(int number) => Task.Run(() =>
    {
        lock (Gate)
        {
            Rules.Require(doc != 0 && number >= 1 && number <= Count, "Page outside drawing.");
            var page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, "Cannot load page geometry.");
            try
            {
                var points = new HashSet<Pt>();
                int height = checked((int)Math.Round(100000.0 * FPDF_GetPageHeightF(page) / FPDF_GetPageWidthF(page)));
                int objects = FPDFPage_CountObjects(page);
                int remaining = 250000;
                for (int i = 0; i < objects && remaining > 0; i++)
                {
                    var path = FPDFPage_GetObject(page, i);
                    if (path == 0 || FPDFPageObj_GetType(path) != 2 || FPDFPageObj_GetMatrix(path, out var m) == 0) continue;
                    int count = FPDFPath_CountSegments(path);
                    for (int j = 0; j < count && remaining > 0; j++, remaining--)
                    {
                        var segment = FPDFPath_GetPathSegment(path, j);
                        if (segment == 0 || FPDFPathSegment_GetType(segment) is not (0 or 2)
                            || FPDFPathSegment_GetPoint(segment, out float x, out float y) == 0) continue;
                        if (FPDF_PageToDevice(page, 0, 0, 100000, height, 0, m.A*x + m.C*y + m.E,
                            m.B*x + m.D*y + m.F, out int u, out int v) != 0 && u >= 0 && u <= 100000 && v >= 0 && v <= height)
                            points.Add(new Pt(u / 100.0, v / 100.0));
                    }
                }
                return points.ToArray();
            }
            finally { FPDF_ClosePage(page); }
        }
    });
}
