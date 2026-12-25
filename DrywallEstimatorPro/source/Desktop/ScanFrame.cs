using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Drywall;

// The window between the plan settings and the scan: the user drags a frame around each floor plan. What a frame means is in Infrastructure/ScanFrames.cs.
public partial class Main
{
    readonly FrameMemory framed = new();
    // For the smoke test and the mouse trial: the open window, the pages, the drawn page, the frames of that page beside it, and the three steps of a drag in page units.
    // Shown is the page whose picture is on screen, 0 while it is drawn.
    internal sealed record FrameWindow(Dialog Dialog, ListBox Pages, Canvas Sheet, StackPanel Rows, Button Whole, Func<int> Shown, Action<Pt> Press, Action<Pt> Drag, Action<Pt> Lift);
    Action<FrameWindow>? framingScan;

    // The frames of the pages, or null when the user goes no further.
    Dictionary<int, ScanFrame[]>? FramePlans(Blueprint source, int[] pages)
    {
        var dialog = new Dialog(this, "Frame the floor plans", "Scan plans", (int)Math.Min(1500, SystemParameters.WorkArea.Width - 30), enter: false);
        // The canvas is measured in page units, so a place on it is a place on the page however large it is shown.
        var sheet = new Canvas { Width = 1000, Height = 700, Background = Brushes.White, ClipToBounds = true, Cursor = Cursors.Cross };
        var picture = new Image { Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
        var waiting = new TextBlock { FontSize = 26, TextWrapping = TextWrapping.Wrap, Width = 900, Margin = new(40) };
        var list = new ListBox { Height = 150, Margin = new(0, 4, 0, 8) };
        var rows = new StackPanel();
        var whole = new Button { Content = "Whole page", ToolTip = "Takes away all frames of this page" };
        double ratio = 0; int shown = 0, asked = 0;
        Pt? from = null;
        Rectangle? band = null;
        int Page() => pages[Math.Max(0, list.SelectedIndex)];
        void Keep(IEnumerable<ScanFrame> frames) { framed.Set(source, Page(), frames); Draw(); }
        void Names()
        {
            foreach (ListBoxItem item in list.Items)
                item.Content = framed.Of(source, (int)item.Tag).Length is var n && n == 0 ? $"Page {item.Tag}   •   whole page" : $"Page {item.Tag}   •   {n} {(n == 1 ? "frame" : "frames")}";
        }
        void Draw()
        {
            Names();
            sheet.Children.Clear(); rows.Children.Clear(); band = null;
            var frames = framed.Of(source, Page());
            whole.IsEnabled = frames.Length > 0;
            sheet.Children.Add(shown == 0 ? waiting : picture);
            if (frames.Length > 0 && shown != 0)
            {
                // What is left out is grey.
                System.Windows.Media.Geometry left = new RectangleGeometry(new(0, 0, sheet.Width, sheet.Height));
                foreach (var f in frames) left = new CombinedGeometry(GeometryCombineMode.Exclude, left, new RectangleGeometry(new(new Point(f.Left, f.Top), new Point(f.Right, f.Bottom))));
                sheet.Children.Add(new Path { Data = left, Fill = new SolidColorBrush(Color.FromArgb(120, 90, 100, 110)) });
            }
            for (int i = 0; i < frames.Length; i++)
            {
                int index = i;
                var row = new DockPanel();
                var away = new Button { Content = "Take away" };
                away.Click += (_, _) => Keep(framed.Of(source, Page()).Where((_, k) => k != index));
                DockPanel.SetDock(away, Dock.Right); row.Children.Add(away);
                row.Children.Add(new TextBlock { Text = $"Frame {i + 1}", VerticalAlignment = VerticalAlignment.Center });
                rows.Children.Add(row);
                if (shown == 0) continue;
                Outline(frames[i]);
                var number = new TextBlock { Text = $" {i + 1} ", FontSize = 16, Background = Brushes.Crimson, Foreground = Brushes.White };
                Canvas.SetLeft(number, frames[i].Left); Canvas.SetTop(number, frames[i].Top); sheet.Children.Add(number);
            }
        }
        Rectangle Outline(ScanFrame f)
        {
            var line = new Rectangle { Width = f.Right - f.Left, Height = f.Bottom - f.Top, Stroke = Brushes.Crimson, StrokeThickness = 2.5 };
            Canvas.SetLeft(line, f.Left); Canvas.SetTop(line, f.Top); sheet.Children.Add(line);
            return line;
        }
        void Press(Pt at) { if (shown != 0) from = at; }
        void Drag(Pt at)
        {
            if (from is not { } start) return;
            if (band != null) sheet.Children.Remove(band);
            band = ScanFrames.Between(start, at, ratio) is { } f ? Outline(f) : null;
        }
        void Lift(Pt at)
        {
            if (from is not { } start) return;
            from = null;
            if (ScanFrames.Between(start, at, ratio) is { } f) Keep(framed.Of(source, Page()).Append(f)); else Draw();
        }
        Pt At(MouseEventArgs e) => e.GetPosition(sheet) is var p ? new(p.X, p.Y) : default;
        sheet.MouseLeftButtonDown += (_, e) => { Press(At(e)); if (from != null) sheet.CaptureMouse(); };
        sheet.MouseMove += (_, e) => Drag(At(e));
        sheet.MouseLeftButtonUp += (_, e) => { Lift(At(e)); sheet.ReleaseMouseCapture(); };
        // Another window came to the front in the middle of a drag.
        sheet.LostMouseCapture += (_, _) => { if (from != null) { from = null; Draw(); } };
        // One page picture at a time: it is large, so it is drawn again when its page is chosen again.
        async Task Show()
        {
            int turn = ++asked, page = Page();
            (shown, from, picture.Source) = (0, null, null);
            waiting.Text = $"Drawing page {page}…";
            Draw();
            try
            {
                var raster = await source.Render(page);
                if (turn != asked) return;
                ratio = raster.Ratio;
                (picture.Width, picture.Height, sheet.Height) = (1000, 1000 * ratio, 1000 * ratio);
                picture.Source = ImageOf(raster);
                shown = page;
                Draw();
            }
            // Not every page of a drawing may be sound. The scan says the same when it comes to that page.
            catch (Exception ex) { if (turn == asked) waiting.Text = $"Page {page} cannot be drawn: {ex.Message}"; }
        }
        foreach (int page in pages) list.Items.Add(new ListBoxItem { Tag = page });
        list.SelectedIndex = 0;
        list.SelectionChanged += async (_, _) => await Show();
        whole.Click += (_, _) => Keep([]);

        var side = new StackPanel { Margin = new(0, 0, 12, 0) };
        void Say(string text, bool strong = false) => side.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 8), FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal });
        Say("Hold the left mouse button and drag a frame around the floor plan. Only what is inside is scanned, so notes, title blocks and other drawings beside it are left out.");
        Say("The frame has to include the outer walls. A room it cuts through may be missing or wrong.", true);
        Say("Two different floors on one page: draw a frame around each. The same floor shown more than once: frame only one of the plans, or its rooms count more than once. A page has one scale, so leave out a plan drawn at another scale.");
        side.Children.Add(list);
        side.Children.Add(rows);
        side.Children.Add(whole);
        Say("A page without a frame is scanned whole. Your frames stay until the drawing is closed.");
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(270) }); grid.ColumnDefinitions.Add(new());
        grid.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = side });
        var view = new Viewbox { Child = sheet, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top };
        var edge = new Border { Child = view, BorderBrush = Brushes.Gray, BorderThickness = new(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
        Grid.SetColumn(edge, 1); grid.Children.Add(edge);
        dialog.Fill(grid);
        dialog.Loaded += async (_, _) => await Show();
        if (framingScan != null) dialog.ContentRendered += (_, _) => framingScan(new(dialog, list, sheet, rows, whole, () => shown, Press, Drag, Lift));
        bool go = dialog.Run(() => { });
        // A picture that is still being drawn is not wanted any more.
        asked++; picture.Source = null;
        return go ? pages.ToDictionary(p => p, p => framed.Of(source, p)) : null;
    }
}
