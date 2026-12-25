namespace Drywall;

// Part of a page drawn large for Pick height: for the picture in its window and for text recognition. Four bytes a pixel, as
// Blueprint.Render gives them. Left and Top are page units, Scale is pixels in one page unit.
public sealed record PagePart(byte[] Pixels, int Width, int Height, double Left, double Top, double Scale)
{
    public enum Way { Upright, Up, Down }

    // Lettering that runs up the sheet stands upright when the picture is turned a quarter to the right, lettering that runs down when
    // it is turned to the left. Text recognition reads upright lettering only.
    public PagePart Turn(Way way)
    {
        if (way == Way.Upright) return this;
        var turned = new byte[Pixels.Length];
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int to = way == Way.Up ? x * Height + Height - 1 - y : (Width - 1 - x) * Height + y;
                Array.Copy(Pixels, 4 * (y * Width + x), turned, 4 * to, 4);
            }
        return new(turned, Height, Width, Left, Top, Scale);
    }

    // The lines recognized on this picture turned like that, as text at its place on the page.
    public List<TextPiece> Pieces(IEnumerable<OcrLine> lines, Way way) => [.. lines.Where(l => l.Text.Trim() != "" && l.Width > 0 && l.Height > 0).Select(l =>
    {
        double x = l.X + l.Width / 2, y = l.Y + l.Height / 2, w = l.Width / Scale, h = l.Height / Scale;
        (x, y) = way switch { Way.Up => (y, Height - x), Way.Down => (Width - y, x), _ => (x, y) };
        var at = new Pt(Left + x / Scale, Top + y / Scale);
        return way == Way.Upright ? new TextPiece(l.Text.Trim(), at, h) { W = w, H = h, Run = new(1, 0) } : new TextPiece(l.Text.Trim(), at, h) { W = h, H = w, Run = new(0, way == Way.Up ? -1 : 1) };
    })];
}

public sealed partial class Blueprint
{
    // The page text is a scanner's own text recognition. Known once Pieces has read the page.
    public bool ScannerText(int number) => scannerText.GetValueOrDefault(number);

    // The part of a page around a place, width by height page units, less what lies off the sheet. pixels: the wanted width of the
    // picture; 0 draws it as fine as the strips for text recognition (Strip).
    public Task<PagePart> Part(int number, Pt at, double width, double height, int pixels = 0) => Task.Run(() => DrawPart(number, at, width, height, pixels));
    unsafe PagePart DrawPart(int number, Pt at, double width, double height, int pixels)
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
                double left = Math.Clamp(at.X - width / 2, 0, 999), top = Math.Clamp(at.Y - height / 2, 0, 1000 * ratio * .999);
                double right = Math.Clamp(at.X + width / 2, left + 1, 1000), bottom = Math.Clamp(at.Y + height / 2, top + .001, 1000 * ratio);
                double fine = Math.Max(inches * OcrDpi, Math.Min(4800 / Math.Max(1, ratio), Math.Sqrt(14000000 / ratio)));
                // The whole page is never thought of as wider than PDFium can address, and the part never becomes a huge picture.
                double scale = Math.Min((pixels > 0 ? pixels / width : fine / 1000), Math.Min(1000000 / (1000 * Math.Max(1, ratio)), 3000 / Math.Max(right - left, bottom - top)));
                int w = Math.Max(1, (int)((right - left) * scale)), h = Math.Max(1, (int)((bottom - top) * scale));
                int x = (int)Math.Round(left * scale), y = (int)Math.Round(top * scale);
                var data = new byte[checked(w * h * 4)];
                Array.Fill(data, (byte)255);
                fixed (byte* pixel = data)
                {
                    var bitmap = FPDFBitmap_CreateEx(w, h, 4, (nint)pixel, w * 4);
                    Rules.Require(bitmap != 0, "Could not allocate drawing bitmap.");
                    try { FPDF_RenderPageBitmap(bitmap, page, -x, -y, (int)Math.Round(1000 * scale), (int)Math.Round(1000 * ratio * scale), 0, 1); }
                    finally { FPDFBitmap_Destroy(bitmap); }
                }
                return new(data, w, h, x / scale, y / scale, scale);
            }
            finally { FPDF_ClosePage(page); }
        }
    }
}

public static class ClickReader
{
    // Page units around the click that are read by text recognition: wide enough for one turned or upright note.
    const double Read = 160;
    // All three readings of one place together may take this long. The user waits for them.
    static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    // What stands at the clicked place. Pages without text there (a scan, a picture, lettering drawn as lines) are read by text
    // recognition, upright and turned both ways: ocr gets the picture and gives back its lines. Without it, or when it fails or finds
    // nothing, there is no value and the user types the height. stop: the user does not want to wait any longer, which ends in an
    // OperationCanceledException. limit: for all readings together.
    public static async Task<ClickedPrint> At(Blueprint pdf, int page, Pt at, Func<PagePart, CancellationToken, Task<List<OcrLine>>>? ocr = null, CancellationToken stop = default, TimeSpan? limit = null)
    {
        var (lines, _) = await Task.Run(() => pdf.Pieces(page));
        var read = ClickedHeight.Read(lines, at, pdf.ScannerText(page) ? OcrText.Method : null);
        stop.ThrowIfCancellationRequested();
        if (!read.NoText || ocr == null) return read;
        using var time = CancellationTokenSource.CreateLinkedTokenSource(stop);
        time.CancelAfter(limit ?? Patience);
        try
        {
            var part = await pdf.Part(page, at, Read, Read);
            foreach (var way in new[] { PagePart.Way.Upright, PagePart.Way.Up, PagePart.Way.Down })
                if (ClickedHeight.Recognized(part.Pieces(await ocr(part.Turn(way), time.Token), way), at) is { } found) return found;
            return read with { Said = "The PDF has no text at this place, and text recognition found no height there. Look at the picture and type the height yourself." };
        }
        catch (Exception e) when (e is not OutOfMemoryException && !stop.IsCancellationRequested)
        {
            return read with { Said = "The PDF has no text at this place, and Windows text recognition could not read it. Look at the picture and type the height yourself." };
        }
    }
}
