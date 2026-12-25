namespace Drywall;

// A frame the user drew around a floor plan, in page units, so that it means the same part of the page in any picture of it.
public readonly record struct ScanFrame(double Left, double Top, double Right, double Bottom)
{
    public bool Holds(Pt p) => p.X >= Left && p.X <= Right && p.Y >= Top && p.Y <= Bottom;
}

// Which part of a page Scan building looks at. No frame means the whole page.
public static class ScanFrames
{
    // A shorter side is a click or a slip of the mouse. A floor plan is never so small on its sheet.
    public const double Least = 15;
    // An outline that comes this close to a frame may end there only because the plan was cut off, in feet.
    // It is less than most outer walls are thick, so that a frame drawn right at the outside of a wall does not make its rooms doubtful.
    public const double Close = .5;

    // The frame between two points of a drag, cut off at the edges of the page, or null when it is too small to be one.
    public static ScanFrame? Between(Pt a, Pt b, double ratio)
    {
        double X(double x) => Math.Clamp(x, 0, 1000);
        double Y(double y) => Math.Clamp(y, 0, 1000 * ratio);
        var frame = new ScanFrame(X(Math.Min(a.X, b.X)), Y(Math.Min(a.Y, b.Y)), X(Math.Max(a.X, b.X)), Y(Math.Max(a.Y, b.Y)));
        return frame.Right - frame.Left >= Least && frame.Bottom - frame.Top >= Least ? frame : null;
    }

    public static bool Inside(IReadOnlyList<ScanFrame> frames, Pt p) => frames.Count == 0 || frames.Any(f => f.Holds(p));
    // Null where the words of the page cannot be read.
    public static IReadOnlyList<TextPiece>? Words(IReadOnlyList<ScanFrame> frames, IReadOnlyList<TextPiece>? words) => words?.Where(w => Inside(frames, w.At)).ToList();
    public static PlanMark[] Marks(IReadOnlyList<ScanFrame> frames, IEnumerable<PlanMark> marks) => [.. marks.Where(m => Inside(frames, m.Point))];

    // The picture of the page with white paper outside the frames. It keeps its size, so every place on it stays where it is.
    // White is never taken for a line, also not next to grey or yellow paper.
    public static Raster Only(Raster image, IReadOnlyList<ScanFrame> frames)
    {
        if (frames.Count == 0) return image;
        double unit = image.Width / 1000.0;
        var pixels = new byte[image.Pixels.Length];
        Array.Fill(pixels, (byte)255);
        foreach (var f in frames)
        {
            int left = Math.Max(0, (int)Math.Ceiling(f.Left * unit)), right = Math.Min(image.Width, (int)Math.Floor(f.Right * unit) + 1);
            int bottom = Math.Min(image.Height, (int)Math.Floor(f.Bottom * unit) + 1);
            for (int y = Math.Max(0, (int)Math.Ceiling(f.Top * unit)); y < bottom && left < right; y++)
                Array.Copy(image.Pixels, 4 * (y * image.Width + left), pixels, 4 * (y * image.Width + left), 4 * (right - left));
        }
        return image with { Pixels = pixels };
    }

    public const string Cut = "it reaches the frame you drew, so a part of the room may be cut off";

    // Whether an outline comes close to the edge of what was scanned. A side of a frame at the edge of the page cuts nothing off,
    // and neither does one that lies in another frame.
    public static bool Reaches(IReadOnlyList<ScanFrame> frames, Pt[] corners, Calibration scale, double ratio)
    {
        if (frames.Count == 0) return false;
        double near = Close / (double)scale.Factor;
        bool Out(double x, double y) => x >= 0 && x <= 1000 && y >= 0 && y <= 1000 * ratio && !Inside(frames, new(x, y));
        for (int i = 0; i < corners.Length; i++)
        {
            Pt a = corners[i], b = corners[(i + 1) % corners.Length];
            int steps = Math.Max(1, (int)Math.Ceiling(a.Distance(b) / near));
            for (int k = 0; k <= steps; k++)
            {
                double x = a.X + (b.X - a.X) * k / steps, y = a.Y + (b.Y - a.Y) * k / steps;
                if (Out(x, y) || Out(x - near, y) || Out(x + near, y) || Out(x, y - near) || Out(x, y + near)) return true;
            }
        }
        return false;
    }

    // The scan with that doubt first, before whatever else speaks against an outline.
    public static PageScan Doubt(PageScan scan, IReadOnlyList<ScanFrame> frames, Calibration scale, double ratio) => frames.Count == 0 ? scan :
        scan with { Doubts = [.. scan.Rooms.Select((r, i) => !Reaches(frames, r.Corners, scale, ratio) ? scan.Doubts[i] : scan.Doubts[i] is string why ? $"{Cut}, and {why}" : Cut)] };
}

// The frames of each page of the open drawing. Another drawing, or the same one opened again, has none.
public sealed class FrameMemory
{
    object? drawing;
    readonly Dictionary<int, ScanFrame[]> pages = [];
    public ScanFrame[] Of(object open, int page) => ReferenceEquals(open, drawing) && pages.TryGetValue(page, out var frames) ? frames : [];
    public void Set(object open, int page, IEnumerable<ScanFrame> frames)
    {
        if (!ReferenceEquals(open, drawing)) pages.Clear();
        drawing = open;
        pages[page] = [.. frames];
    }
}
