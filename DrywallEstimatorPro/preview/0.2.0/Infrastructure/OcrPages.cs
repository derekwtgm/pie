using System.Runtime.InteropServices;

namespace Drywall;

// One strip of a page drawn for text recognition: grey, one byte per pixel, the full width of the page.
// Top is the strip's first row on the whole page picture, which is Width by PageHeight pixels.
public record OcrStrip(byte[] Pixels, int Width, int Height, int Top, int PageHeight);

public sealed partial class Blueprint
{
    [DllImport(Lib)] static extern int FPDFTextObj_GetTextRenderMode(nint text);

    // Small lettering must survive the drawing of the page: 250 dots per inch gives 3/32 in capitals 23 pixels. Finer
    // is not better: on two scanned drawing sets 300 and 400 took longer and Windows misread more elevations.
    // A sheet is drawn in strips so a large one never needs one huge picture. The overlap keeps a line of text
    // cut by one strip whole in the next. No side is drawn longer than 20,000 pixels.
    const double OcrDpi = 250;
    const int OcrLongest = 20000, StripRows = 3700, StripOverlap = 300;

    // The strip with this number (from 0), or null after the last one.
    public Task<OcrStrip?> Strip(int number, int index) => Task.Run(() => DrawStrip(number, index));
    unsafe OcrStrip? DrawStrip(int number, int index)
    {
        lock (Gate)
        {
            Rules.Require(doc != 0 && number >= 1 && number <= Count, "Page outside the drawing.");
            nint page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, "Unable to load this page.");
            try
            {
                double inches = FPDF_GetPageWidthF(page) / 72d, ratio = (double)FPDF_GetPageHeightF(page) / FPDF_GetPageWidthF(page);
                Rules.Require(ratio is >= 0.01 and <= 100, "Invalid or extreme page dimensions.");
                // A small sheet is never drawn smaller than the page picture on screen.
                double width = Math.Max(inches * OcrDpi, Math.Min(4800 / Math.Max(1, ratio), Math.Sqrt(14000000 / ratio)));
                width = Math.Min(width, OcrLongest / Math.Max(1, ratio));
                int w = Math.Max(1, (int)width), h = Math.Max(1, (int)(width * ratio)), top = index * (StripRows - StripOverlap);
                if (index > 0 && top + StripOverlap >= h) return null;
                int rows = Math.Min(StripRows, h - top);
                var data = new byte[checked(w * rows)];
                Array.Fill(data, (byte)255);
                fixed (byte* pixel = data)
                {
                    var bitmap = FPDFBitmap_CreateEx(w, rows, 1, (nint)pixel, w);
                    Rules.Require(bitmap != 0, "Could not allocate drawing bitmap.");
                    try { FPDF_RenderPageBitmap(bitmap, page, 0, -top, w, h, 0, 1); }
                    finally { FPDFBitmap_Destroy(bitmap); }
                }
                return new(data, w, rows, top, h);
            }
            finally { FPDF_ClosePage(page); }
        }
    }

    // Pages whose text is a scanner's own text recognition: most of it is printed invisibly, over pictures that
    // cover at least half the page. Read with the page text, while the page is open.
    readonly System.Collections.Concurrent.ConcurrentDictionary<int, bool> scannerText = new();
    static bool HiddenOverPictures(nint page)
    {
        double area = (double)FPDF_GetPageWidthF(page) * FPDF_GetPageHeightF(page), covered = 0;
        int hidden = 0, shown = 0;
        void Walk(nint obj, int depth)
        {
            int type = FPDFPageObj_GetType(obj);
            if (type == 1) { if (FPDFTextObj_GetTextRenderMode(obj) == 3) hidden++; else shown++; }
            else if (type == 3 && FPDFPageObj_GetBounds(obj, out float l, out float b, out float r, out float t) != 0)
                covered += Math.Max(0, (double)r - l) * Math.Max(0, (double)t - b);
            else if (type == 5 && depth < 8)
                for (int i = 0, n = FPDFFormObj_CountObjects(obj); i < n; i++) { var c = FPDFFormObj_GetObject(obj, (uint)i); if (c != 0) Walk(c, depth + 1); }
        }
        for (int i = 0, n = FPDFPage_CountObjects(page); i < n; i++) { var o = FPDFPage_GetObject(page, i); if (o != 0) Walk(o, 0); }
        return hidden > shown && covered >= area / 2;
    }
}
