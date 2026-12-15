using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
namespace Drywall;

public record Raster(byte[] Pixels, int Width, int Height, double Ratio);

// PDFium keeps the source address for the entire document lifetime. Map the
// private file read-only to allow OS paging and avoid a second full byte array.
public sealed partial class Blueprint : IDisposable
{
    static readonly object Gate = new();
    const string Lib = "pdfium";
    [DllImport(Lib)] static extern void FPDF_InitLibrary();
    [DllImport(Lib)] static extern nint FPDF_LoadMemDocument64(nint p, nuint size, nint password);
    [DllImport(Lib)] static extern int FPDF_GetPageCount(nint doc);
    [DllImport(Lib)] static extern nint FPDF_LoadPage(nint doc, int index);
    [DllImport(Lib)] static extern float FPDF_GetPageWidthF(nint page);
    [DllImport(Lib)] static extern float FPDF_GetPageHeightF(nint page);
    [DllImport(Lib)] static extern nint FPDFBitmap_CreateEx(int width, int height, int format, nint buffer, int stride);
    [DllImport(Lib)] static extern void FPDF_RenderPageBitmap(nint bitmap, nint page, int x, int y, int width, int height, int rotation, int flags);
    [DllImport(Lib)] static extern void FPDFBitmap_Destroy(nint bitmap);
    [DllImport(Lib)] static extern void FPDF_ClosePage(nint page);
    [DllImport(Lib)] static extern void FPDF_CloseDocument(nint doc);

    static Blueprint() => FPDF_InitLibrary();
    readonly FileStream file;
    MemoryMappedFile? map;
    MemoryMappedViewAccessor? view;
    bool acquired;
    nint doc;
    public int Count { get; private set; }
    public Stream Bytes => file;
    Blueprint(FileStream stream) => file = stream;

    public static Task<Blueprint> Open(Action<Stream> copy) => Task.Run(() =>
    {
        var path = Path.Combine(Path.GetTempPath(), "dep-" + Guid.NewGuid() + ".pdf");
        var result = new Blueprint(new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose));
        try
        {
            copy(result.file);
            result.file.Flush();
            Rules.Require(result.file.Length is > 4 and <= Store.MaxBytes, "PDF must be 512 MiB or smaller.");
            result.Attach();
            return result;
        }
        catch { result.Dispose(); throw; }
    });
    unsafe void Attach()
    {
        map = MemoryMappedFile.CreateFromFile(file, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, true);
        view = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        byte* p = null;
        view.SafeMemoryMappedViewHandle.AcquirePointer(ref p); acquired = true;
        lock (Gate)
        {
            doc = FPDF_LoadMemDocument64((nint)(p + view.PointerOffset), (nuint)file.Length, 0);
            Rules.Require(doc != 0, "Cannot read this drawing. Select a valid, unlocked PDF.");
            Count = FPDF_GetPageCount(doc);
            Rules.Require(Count > 0, "The drawing has no pages.");
        }
    }
    public Task<Raster> Render(int number) => Task.Run(() => RenderPage(number));
    unsafe Raster RenderPage(int number)
    {
        lock (Gate)
        {
            Rules.Require(doc != 0 && number >= 1 && number <= Count, "Page outside the drawing.");
            nint page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, "Unable to load this page.");
            try
            {
                double ratio = (double)FPDF_GetPageHeightF(page) / FPDF_GetPageWidthF(page);
                Rules.Require(ratio is >= 0.01 and <= 100, "Invalid or extreme page dimensions.");
                double width = Math.Min(4800 / Math.Max(1, ratio), Math.Sqrt(14000000 / ratio));
                int w = (int)width, h = (int)(width * ratio);
                var data = new byte[checked(w * h * 4)];
                Array.Fill(data, (byte)255);
                fixed (byte* pixel = data)
                {
                    var bitmap = FPDFBitmap_CreateEx(w, h, 4, (nint)pixel, w * 4);
                    Rules.Require(bitmap != 0, "Could not allocate drawing bitmap.");
                    try { FPDF_RenderPageBitmap(bitmap, page, 0, 0, w, h, 0, 1); }
                    finally { FPDFBitmap_Destroy(bitmap); }
                }
                return new(data, w, h, ratio);
            }
            finally { FPDF_ClosePage(page); }
        }
    }
    public void Dispose()
    {
        lock (Gate)
        {
            if (doc != 0) { FPDF_CloseDocument(doc); doc = 0; }
            if (acquired) { view!.SafeMemoryMappedViewHandle.ReleasePointer(); acquired = false; }
            view?.Dispose(); map?.Dispose(); file.Dispose();
        }
    }
}
