using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace Drywall;

sealed class Sans : IFontResolver
{
    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) => new(bold ? "Bold" : "Regular");
    public byte[] GetFont(string faceName)
    {
        using var font = typeof(Sans).Assembly.GetManifestResourceStream($"Infrastructure.LiberationSans-{faceName}.ttf")!;
        using var ms = new MemoryStream(); font.CopyTo(ms); return ms.ToArray();
    }
}
public static class Documents
{
    static Documents() => GlobalFontSettings.FontResolver = new Sans();
    static readonly XSolidBrush Ink = new(XColor.FromArgb(20, 44, 63)), Green = new(XColor.FromArgb(0, 111, 99)),
        Grey = new(XColor.FromArgb(69, 93, 111)), Pale = new(XColor.FromArgb(235, 245, 244));
    static void Label(XGraphics g, string text, double x, double y, double size, XBrush colour, bool bold = false, double max = 1000, bool right = false)
    {
        var f = new XFont("Liberation Sans", size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
        if (g.MeasureString(text, f).Width > max)
        {
            f = new XFont("Liberation Sans", size * max / g.MeasureString(text, f).Width, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
            Rules.Require(f.Size >= 8, "Shorten the project, company, site or customer text for the one-page estimate.");
        }
        g.DrawString(text, f, colour, new XPoint(x, y), right ? XStringFormats.BaseLineRight : XStringFormats.BaseLineLeft);
    }
    public static void Export(Project p, string file)
    {
        var e = p.Calculate();
        Rules.Require(e.Area.Installed > 0, "Measure some board area first.");
        Rules.Require(e.Subtotal != null && e.Total != null, "Enter the required costs and tax percentage. Use 0 only if appropriate.");
        Rules.Require(p.Customer.Trim() != "" && p.Company.Trim() != "", "Enter your business and customer names in Project details.");
        using var pdf = new PdfDocument();
        pdf.Info.Title = "Preliminary estimate • " + p.Name;
        var page = pdf.AddPage(); page.Width = XUnit.FromPoint(612); page.Height = XUnit.FromPoint(792);
        using (var g = XGraphics.FromPdfPage(page))
        {
            string cash(decimal? n) => n!.Value.ToString("C2", CultureInfo.GetCultureInfo("en-CA"));
            void R(string s, int y, bool bold = false) => Label(g, s, 566, y, 12, Ink, bold, 230, true);
            g.DrawRectangle(Ink, 0, 0, 612, 117);
            Label(g, p.Company, 44, 44, 14, XBrushes.White, true, 345);
            Label(g, "Preliminary estimate", 44, 88, 28, XBrushes.White, true);
            Label(g, DateTime.Today.ToString("dd MMM yyyy", CultureInfo.InvariantCulture), 566, 44, 12, XBrushes.White, false, 145, true);
            Label(g, "CAD   /   " + p.Id.ToString("N")[..8].ToUpperInvariant(), 566, 87, 11, XBrushes.White, true, 155, true);
            Label(g, "PREPARED FOR", 44, 155, 10, Green, true);
            Label(g, p.Customer, 44, 181, 17, Ink, true, 520);
            Label(g, p.Contact, 44, 201, 11, Grey, false, 520);
            Label(g, "PROJECT", 44, 240, 10, Green, true);
            Label(g, p.Name, 44, 265, 16, Ink, true, 520);
            Label(g, p.Address, 44, 286, 11, Grey, false, 520);
            g.DrawRectangle(Pale, 36, 314, 540, 45);
            Label(g, "Drywall scope", 46, 342, 13, Green, true);
            Label(g, "Measured quantity", 566, 342, 12, Green, true, 250, true);
            Label(g, "Walls after opening deductions", 46, 387, 12, Ink); R($"{e.Area.Net:N2} sq ft", 387);
            Label(g, "Flat ceilings", 46, 414, 12, Ink); R($"{e.Area.Ceiling:N2} sq ft", 414);
            Label(g, "Total finish area", 46, 442, 12, Ink, true); R($"{e.Area.Installed:N2} sq ft", 442, true);
            Label(g, "Level 4 finishing labour • exposed faces", 46, 482, 12, Ink, true);
            Label(g, (p.Terms.Supply ? $"Board: {e.Sheets:N0} sheets" : "Board excluded") +
                (p.Extras.HangingRate.HasValue ? " • Hanging included" : " • Hanging excluded") +
                (p.Extras.Supplies.Length > 0 ? " • " + string.Join(", ", p.Extras.Supplies.Select(s => s.Name)) : " • Other materials excluded"), 46, 503, 11, Grey, false, 518);
            g.DrawLine(new XPen(Grey.Color, 0.7), 44, 530, 568, 530);
            Label(g, "Subtotal", 46, 560, 12, Ink); R(cash(e.Subtotal), 560);
            Label(g, $"Tax ({p.Terms.Tax:G29}%)", 46, 589, 12, Ink); R(cash(e.Tax), 589);
            g.DrawRectangle(Ink, 36, 610, 540, 55);
            Label(g, "Estimated total   /   CAD", 46, 644, 15, XBrushes.White, true);
            Label(g, cash(e.Total), 566, 645, 20, XBrushes.White, true, 255, true);
            Label(g, "Subject to site verification and review of the drawings and specifications.", 46, 709, 11, Grey);
            Label(g, "For budgeting only. This estimate does not authorize work.", 46, 728, 11, Grey);
        }
        using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.ReadWrite);
        pdf.Save(stream, false);
    }
    public static void WriteSample(string file)
    {
        using var pdf = new PdfDocument();
        for (int i = 1; i <= 2; i++)
        {
            var page = pdf.AddPage(); page.Width = XUnit.FromPoint(1000); page.Height = XUnit.FromPoint(750);
            using var g = XGraphics.FromPdfPage(page);
            g.DrawRectangle(Ink, 0, 0, 1000, 86);
            Label(g, i == 1 ? "Floor plan   /   Room 01" : "Reflected ceiling plan   /   Room 01", 38, 54, 25, XBrushes.White, true);
            Label(g, i == 1 ? "A-101" : "A-201", 958, 55, 22, XBrushes.White, true, 150, true);
            var wall = new XPen(Ink.Color, 5); var dim = new XPen(Grey.Color, 1);
            for (int x = 250; x <= 730; x += 480) g.DrawLine(dim, x, 115, x, 166);
            g.DrawLine(dim, 250, 130, 730, 130); g.DrawRectangle(XBrushes.White, 450, 110, 80, 40);
            Label(g, "12 ft", 471, 137, 20, Green, true);
            g.DrawLine(dim, 198, 180, 198, 580);
            foreach (var y in new[] { 180, 580 }) g.DrawLine(dim, 184, y, 234, y);
            g.DrawRectangle(XBrushes.White, 155, 358, 80, 40); Label(g, "10 ft", 174, 385, 20, Green, true);
            g.DrawRectangle(wall, 250, 180, 480, 400);
            if (i == 1)
            {
                g.DrawRectangle(XBrushes.White, 430, 575, 120, 10);
                g.DrawLine(dim, 430, 580, 430, 460);
                g.DrawArc(dim, 310, 460, 240, 240, 270, 90);
                Label(g, "D1    3 × 7 ft", 438, 615, 18, Ink, true);
            }
            Label(g, i == 1 ? "Interior faces" : "Flat ceiling", 396, 335, 24, Ink, true);
            Label(g, i == 1 ? "8 ft high   /   one layer" : "120 sq ft   /   one layer", 396, 370, 17, Grey);
            foreach (int x in new[] { 250, 730 }) foreach (int y in new[] { 180, 580 }) g.DrawEllipse(Green, x - 5, y - 5, 10, 10);
            Label(g, "CALIBRATION", 772, 204, 14, Green, true);
            Label(g, "Use the top two dots.", 772, 232, 16, Ink);
            Label(g, "Enter 12 ft.", 772, 256, 16, Ink);
            Label(g, i == 1 ? "WALL RUN" : "CEILING", 772, 326, 14, Green, true);
            Label(g, i == 1 ? "Close all four walls." : "Trace four corners.", 772, 354, 16, Ink);
            Label(g, i == 1 ? "Deduct D1 once." : "Skip walls on A-201.", 772, 378, 16, Ink);
            g.DrawRectangle(Pale, 0, 650, 1000, 100);
            Label(g, "DRYWALL ESTIMATOR PRO     /     PRACTICE DRAWING", 40, 693, 16, Green, true);
            Label(g, "Synthetic geometry for calibration and training only. All dimensions in feet.", 40, 722, 15, Ink);
            Label(g, $"0{i}   /   02", 954, 706, 18, Ink, true, 150, true);
        }
        pdf.Save(file);
    }
    public static Project Sample(bool worked)
    {
        var p = new Project { Name = worked ? "Room 01 • worked example" : "Room 01 • practice", Customer = "Sample customer", Company = "Example Drywall", Drawing = "Practice.pdf", Pages = 2 };
        if (!worked) return p;
        Pt[] v = [new(250, 180), new(730, 180), new(730, 580), new(250, 580)];
        Calibration c = new(v[0], v[1], 12);
        return p.Calibrate(1, c).Calibrate(2, c)
            .Add(new(Guid.NewGuid(), 1, false, [.. v, v[0]], 8, 1, [new(3, 7, 1)]))
            .Add(new(Guid.NewGuid(), 2, true, v, 0, 1, []));
    }
}
