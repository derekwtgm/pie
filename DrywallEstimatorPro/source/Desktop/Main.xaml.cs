using System.Globalization;
using System.Windows.Media.Imaging;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Drywall;

public partial class Main : Window
{
    readonly Store store;
    readonly History edits=new();
    Project current = new();
    Blueprint? drawing;
    int page = 1;
    double ratio = 1;
    bool busy;
    public Main(Store db)
    {
        store = db; InitializeComponent(); Reset();
        VersionLabel.Text = AppVersion + "   /   OFFLINE";
        StartVersion.Text = "DRYWALL ESTIMATOR PRO    /    " + AppVersion;
    }
    // The version shown in the header comes from the build (Directory.Build.props), never typed twice.
    internal static string AppVersion => typeof(Main).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}" : "?";
    void Reset()
    {
        ResetSnap();
        drawing?.Dispose(); drawing = null; Plan.Source = null; heightNotes = null; heightLevels = []; sourceMark = null;
        current = new(); page = 1;
        edits.Clear();
        ClearDraft(); Rows.Items.Clear();
        Work.Visibility = Visibility.Collapsed; Welcome.Visibility = Visibility.Visible;
        ExportButton.IsEnabled = false; Status.Text = "Local storage ready   •   Saved projects are under Projects";
    }
    void OnClose(object? sender, CancelEventArgs e)
    {
        if (busy || !Discard()) { e.Cancel = true; return; }
        drawing?.Dispose(); drawing = null;
    }
    // Set by the smoke test only, to read a message and answer it.
    Func<string, bool>? answering;
    bool Ask(string message) => answering?.Invoke(message) ?? MessageBox.Show(this, message, "Drywall Estimator Pro", MessageBoxButton.YesNo,
        MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    // The unattended smoke test must fail rather than wait on a message box.
    internal bool Testing;
    void Error(Exception ex)
    {
        if (Testing) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex).Throw();
        MessageBox.Show(this, ex.Message, "Please check", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
    void Guard(Action action) { try { action(); } catch (Exception ex) { Error(ex); } }
    async Task Run(string status, Func<Task> action)
    {
        if (busy) return;
        busy = true; Root.IsEnabled = false; Status.Text = status;
        try { await action(); }
        catch (Exception ex) { Status.Text = "Action could not be completed."; Error(ex); }
        finally { busy = false; Root.IsEnabled = true; }
    }
    void Commit(Project p, Guid? select = null, bool clear = false)
    {
        // An acceptance whose item changed is moved to the history with what changed (defect 5.2).
        if (p.Accepted.Length > 0) p = Readiness.Expire(p, DateTimeOffset.Now);
        edits.Save(current,p,x=>store.Save(x)); current=p;
        if (clear) ClearDraft();
        Refresh(select);
    }
    async void Practice(object sender, RoutedEventArgs e) => await Example(false);
    async void Worked(object sender, RoutedEventArgs e) => await Example(true);
    async Task Example(bool worked)
    {
        if (!Discard()) return;
        await Run("Loading practice drawing…", () => LoadProject(Documents.Sample(worked), s => { using var f = App.SampleStream(); f.CopyTo(s); }));
    }
    async void Projects(object sender, RoutedEventArgs e)
    {
        if (!Discard()) return;
        await Run("Opening project list…", async () =>
        {
            var d = new Dialog(this, "Saved projects", "Open", 650);
            var search = d.Field("Search by project or customer");
            var entries = store.List();
            var list = new ListBox { Height = 210 };
            d.Add(list);
            void Filter()
            {
                list.ItemsSource = entries.Where(x => x.ToString().Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                list.SelectedIndex = 0;
            }
            Filter(); search.TextChanged += (_, _) => Filter();
            var home = new Button { Content = "Back to start   /   practice drawings" };
            home.Click += (_, _) => { d.DialogResult = false; Reset(); };
            d.Add(home);
            Project? selected = null;
            if (d.Run(() => selected = store.Load(((Entry?)list.SelectedItem ?? throw new ArgumentException("Choose a saved project.")).Id)))
                await LoadProject(selected!);
            else Status.Text = "Local projects";
        });
    }
    async void Import(object sender, RoutedEventArgs e)
    {
        if (current.Pages != 0) return;
        var pick = new OpenFileDialog { Filter = "PDF drawing|*.pdf" };
        if (pick.ShowDialog(this) != true) return;
        await Run("Importing drawing and checking page 1…", () => LoadProject(current with { Drawing = Path.GetFileName(pick.FileName) }, dest =>
        {
            using var input = File.OpenRead(pick.FileName);
            Rules.Require(input.Length <= Store.MaxBytes, "Choose a PDF up to 512 MiB.");
            input.CopyTo(dest);
        }));
    }
    static string Sha(Stream s) { s.Position = 0; var h = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(s)); s.Position = 0; return h; }
    async Task LoadProject(Project p, Action<Stream>? import = null)
    {
        if (p.Drawing == null) { Reset(); current = p; Refresh(); return; }
        Blueprint? next = null;
        try
        {
            next = await Blueprint.Open(import ?? (s => store.Extract(p.Id, s)));
            var first = await next.Render(1);
            if (import != null)
            {
                p = p with { Pages = next.Count, DrawingSha = Sha(next.Bytes) };
                await Task.Run(() => store.Save(p, next.Bytes));
            }
            else Rules.Require(next.Count == p.Pages, "Unexpected drawing page count.");
            Reset(); current = p; drawing = next; next = null;
            Plan.Source = ImageOf(first); ratio = first.Ratio;
            Refresh(); Work.UpdateLayout(); FitPage();
        }
        finally { next?.Dispose(); }
    }
    async void Backup(object sender, RoutedEventArgs e)
    {
        var d = new SaveFileDialog { Filter = "Project backup|*.depbackup", FileName = $"Drywall-{DateTime.Now:yyyyMMdd-HHmmss}.depbackup" };
        if (d.ShowDialog(this) == true) await Run("Backing up saved projects and original drawings…", async () =>
        {
            await Task.Run(() => store.Backup(d.FileName)); Status.Text = "Backup saved   •   " + d.FileName;
        });
    }
    async void Restore(object sender, RoutedEventArgs e)
    {
        if (!Discard()) return;
        var d = new OpenFileDialog { Filter = "Project backup|*.depbackup" };
        if (d.ShowDialog(this) == true && Ask("Replace ALL saved projects with this backup? The current database will be kept as a separate safety copy. Only use your own trusted backups."))
        {
            await Run("Checking backup and drawings…", async () =>
            {
                string[] notes = [];
                var copy = await Task.Run(() => Store.Restore(d.FileName, store.FileName, out notes));
                Reset(); Status.Text = "Restored. Open Projects. Previous database saved at " + copy;
                MessageBox.Show(this, string.Join("\n\n", [Status.Text, .. notes]), "Restore complete");
            });
        }
    }
    void Export(object sender, RoutedEventArgs e) => Guard(() =>
    {
        Rules.Require(draft.Count == 0, "Finish or cancel the trace before exporting.");
        var quote = current.Calculate();
        Rules.Require(quote.Total != null, quote.Total == null ? Readiness.MissingPrices(current) : "");
        Rules.Require(quote.Area.Installed > 0, "Measure a wall or ceiling first.");
        Rules.Require(current.Company != "" && current.Customer != "", "Fill in your business and customer names under Project details.");
        var purpose = ExportPurpose.Customer;
        var open = Readiness.Open(current);
        if (open.Length > 0)
        {
            // Pre-export check: fix, accept with a note, or export an internal copy.
            var d = new Dialog(this, "Before a customer estimate", "Continue", 760);
            d.Note($"{open.Length} item{(open.Length == 1 ? "" : "s")} must be fixed or accepted before a customer estimate. Accepting records your note in the project. It lapses if the measurement, its scale or the drawing changes.");
            var expired = current.AcceptanceHistory.Where(x => x.Event == AcceptanceEvent.Expired).TakeLast(5).ToArray();
            if (expired.Length > 0)
                d.Note("Acceptances that expired because what they covered changed:\n" + string.Join("\n", expired.Select(x => $"• {x.Recorded:yyyy-MM-dd HH:mm} {x.Key.Split(':')[0]} • your note \"{x.Note}\" • {x.Reason}")));
            var list = new ListBox { Height = 220, ItemsSource = open };
            d.Add(list); list.SelectedIndex = 0;
            var note = d.Field("Why the selected item is acceptable (saved with the project)", "", 500);
            var choice = d.Choice("Action", 0, "Accept the selected item with this note", "Export an internal preliminary estimate (marked not for customer)", "Go back and fix");
            int picked = -1; ReadinessIssue? item = null;
            if (!d.Run(() =>
            {
                picked = choice.SelectedIndex; item = list.SelectedItem as ReadinessIssue;
                if (picked == 0)
                {
                    Rules.Require(item != null, "Select an item.");
                    Rules.Require(item!.CanAccept, "This item must be fixed. It cannot be accepted.");
                    Rules.Require(!string.IsNullOrWhiteSpace(note.Text), "Write why this is acceptable.");
                }
            }) || picked == 2) return;
            if (picked == 0)
            {
                Commit(Readiness.Accept(current, item!, note.Text, DateTimeOffset.Now), SelectedTrace?.Id);
                Status.Text = "Accepted • " + item!.Kind + ". Export again to continue.";
                if (Readiness.Open(current).Length > 0) { Export(sender, e); return; }
            }
            else purpose = ExportPurpose.Internal;
        }
        int flagged=GeometryAudit.Inspect(current).Count;
        string caution=flagged>0 ? $"Review queue flags {flagged} measurements for possible geometry errors. Check them before bidding.\n\n" : "";
        string kind = purpose == ExportPurpose.Internal ? "an INTERNAL preliminary estimate (not for the customer)" : "the customer estimate";
        if (!Ask($"{caution}Check the scale on each measured page, opening deductions and duplicate views. Export {kind} for {Cash(quote.Total)} including tax?")) return;
        var save = new SaveFileDialog { Filter = "PDF estimate|*.pdf", FileName = $"{(purpose == ExportPurpose.Internal ? "Internal-" : "")}Estimate-{DateTime.Now:yyyyMMdd-HHmmss}.pdf" };
        if (save.ShowDialog(this) == true)
        {
            Documents.Export(current, save.FileName, purpose); Status.Text = "Estimate saved   •   " + save.FileName;
        }
    });
    static string Cash(decimal? x) => x?.ToString("C2") ?? "—";
    static void Stat(StackPanel panel, string name, string value, bool strong = false)
    {
        var r = new DockPanel { Margin = new(3, 2, 3, 2), LastChildFill = false };
        var number = new TextBlock { Text = value, FontWeight = FontWeights.SemiBold };
        DockPanel.SetDock(number, Dock.Right); r.Children.Add(number);
        r.Children.Add(new TextBlock { Text = name, Foreground = strong ? (Brush)Application.Current.FindResource("Teal") : Brushes.DarkSlateGray, FontWeight = strong ? FontWeights.Bold : FontWeights.Normal });
        panel.Children.Add(r);
    }
    Trace? SelectedTrace => (Rows.SelectedItem as ListBoxItem)?.Tag as Trace;
    void Selected(object sender, SelectionChangedEventArgs e)
    {
        MovePointButton.IsEnabled = SelectedTrace != null;
        if (mode == Mode.MovePoint) ClearDraft();
        else Draw();
    }
    void Refresh(Guid? select = null)
    {
        var q = current.Calculate(); var a = q.Area; var t = current.Terms;
        Work.Visibility = Visibility.Visible; Welcome.Visibility = Visibility.Collapsed;
        TitleLine.Text = current.Name + (current.Customer.Length > 0 ? "    /    " + current.Customer : "");
        DrawingLine.Text = current.Drawing ?? "No drawing added";
        ImportButton.IsEnabled = drawing == null;
        Navigation.IsEnabled = drawing != null;
        Empty.Visibility = drawing == null ? Visibility.Visible : Visibility.Collapsed;
        Viewport.Visibility = drawing != null ? Visibility.Visible : Visibility.Hidden;
        ExportButton.IsEnabled = true;
        PageButton.Content = drawing == null ? "Page" : $"Page {page} / {current.Pages}";
        Headline.Text = $"{a.Installed:N2} sq ft";
        Quantities.Children.Clear();
        Stat(Quantities, "Wall runs", $"{a.Length:N2} ft");
        Stat(Quantities, "Gross walls", $"{a.Gross:N2} sq ft");
        Stat(Quantities, "Openings", $"−{a.Deduction:N2} sq ft");
        if(a.Returns>0) Stat(Quantities,"Returns",$"+{a.Returns:N2} sq ft");
        Stat(Quantities, "Net walls", $"{a.Net:N2} sq ft");
        Stat(Quantities, "Ceilings", $"{a.Ceiling:N2} sq ft");
        if (q.Surfaces.Length > 2 || q.Surfaces.Any(x => x.Kind is not (SurfaceKind.Walls or SurfaceKind.Flat)))
        {
            Stat(Quantities, "By surface type", "");
            foreach (var x in q.Surfaces) Stat(Quantities, "   " + x.Kind, $"{x.Area:N2} sq ft");
        }
        Stat(Quantities, "All board layers", $"{q.Materials.Sum(x => x.Area):N2} sq ft");
        Stat(Quantities, $"Prelim. (+{t.Waste:G29}%)", $"{q.Sheets:N0} sheets", true);
        Rows.Items.Clear();
        foreach (var tr in current.Traces.Where(x => x.Page == page))
        {
            var u = tr.Quantify(current.Scales[page]);
            var row = new ListBoxItem
            {
                Tag = tr,
                Content = (tr.ScannedRoom == null ? "" : tr.ScannedRoom + " • ") + (tr.Ceiling ? $"Ceiling    {u.Ceiling:N2} sq ft" : $"{(tr.ArcThrough==null?"Wall":"Arc")}    {u.Length:N2} ft × {(tr.Tops==null?"":"max ")}{tr.Height:G29} × {tr.Sides}    |    {u.Net:N2} sf"),
                Foreground = tr.Ceiling ? Brushes.SteelBlue : (Brush)FindResource("Teal"),
                ToolTip = tr.Ceiling ? $"Ceiling rise {tr.RisePer12:G29} per 12" : $"{tr.Openings.Sum(o => (long)o.Count)} openings, {u.Deduction:N2} sq ft deducted"
            };
            Rows.Items.Add(row); if (tr.Id == select) row.IsSelected = true;
        }
        if (Rows.SelectedIndex < 0 && Rows.Items.Count > 0) Rows.SelectedIndex = Rows.Items.Count - 1;
        Costs.Children.Clear();
        Stat(Costs, "Level 4 rate × area", Cash(q.FinishSale));
        Stat(Costs, "Labour expense", Cash(q.Labour));
        Stat(Costs, t.Supply ? "Board expense" : "Board (excluded)", Cash(q.Boards));
        var job = current.Extras;
        if (job.Included)
            Stat(Costs, "Added costs", Cash(job.Additional(a.Installed, q.Materials.Sum(x => x.Area), q.HighArea, current.Profile.FinishRate)));
        if (job.HighAbove is decimal above)
            Stat(Costs, $"  High work above {above:G29} ft • {HighWork.Mode(job)}", $"{q.HighArea:N1} sf"+(q.HighUnchecked>0?$" • {q.HighUnchecked} ceiling(s) not checked (no level, or sloped with the eave below)":"")+(q.HighSides>0?$" • {q.HighSides} bulkhead or soffit side(s) not included":""));
        foreach(var expense in job.Expenses) Stat(Costs,"  "+expense.Name,Cash(expense.Amount));
        foreach (var supply in job.Supplies)
            Stat(Costs, supply.Name, $"{supply.Quantity(a.Installed):N0} packages");
        if (job.HangingRate.HasValue && job.HangingWeekly == null)
            Stat(Costs, "Hanging time", "Unscheduled");
        Stat(Costs, "Direct costs", Cash(q.Direct));
        Stat(Costs, "Overhead", Cash(q.Overhead));
        Stat(Costs, "Break-even", Cash(q.Cost));
        Stat(Costs, "Selling subtotal", Cash(q.Subtotal), true);
        Stat(Costs, "Profit after overhead", Cash(q.Profit));
        Stat(Costs, "Margin / markup", (q.Margin.HasValue ? $"{q.Margin:0.##}%" : "—") + " / " + (q.Markup.HasValue ? $"{q.Markup:0.##}%" : "—"));
        Stat(Costs, "Tax", Cash(q.Tax)); Stat(Costs, "Customer total", Cash(q.Total), true);
        Stat(Costs, $"{job.Crews} crew(s) • weeks", $"{q.FastWeeks:0.###} – {q.SlowWeeks:0.###}");
        Warning.Text = "Area-based sheet allowance. Verify layout before ordering. " +
            (q.Cost == null ? "Enter costs for profit. " : "") + (t.Tax == null ? "Set tax before export. " : "") +
            (q.Profit < 0 ? "Price is below estimated cost." : "");
        Status.Text = "Saved locally   •   " + (t.Method == Pricing.FinishRate ? "Level 4 labour only" : t.Method == Pricing.Markup ? "Cost + markup" : "Target margin") +
            (t.Supply ? "   •   Board supplied" : "   •   Board excluded");
        Tools(); Draw();
    }
    static BitmapSource ImageOf(Raster r)
    {
        var image = BitmapSource.Create(r.Width, r.Height, 96, 96, PixelFormats.Bgra32, null, r.Pixels, 4 * r.Width);
        image.Freeze(); return image;
    }
    // Smoke-test pictures for the user manual: the real window (or one element) on white, saved
    // to %TEMP%\dep-shots. A failure here never fails the smoke test; pictures are optional.
    static string ShotFolder => Path.Combine(Path.GetTempPath(), "dep-shots");
    void Shot(string name, FrameworkElement? element = null, double width = 0, double height = 0)
    {
        try
        {
            var e = element ?? (FrameworkElement)Content;
            if (width > 0) { e.Measure(new Size(width, height)); e.Arrange(new Rect(0, 0, width, height)); }
            e.UpdateLayout();
            // The element is drawn at its margin offset, so the picture includes the margins.
            int w = (int)Math.Max(1, e.ActualWidth + e.Margin.Left + e.Margin.Right), h = (int)Math.Max(1, e.ActualHeight + e.Margin.Top + e.Margin.Bottom);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, w, h));
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Render(e);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            Directory.CreateDirectory(ShotFolder);
            using var file = File.Create(Path.Combine(ShotFolder, name + ".png"));
            png.Save(file);
        }
        catch (Exception) { }
    }
    // 0.2.3.5 Find room warning in the real review window: a 12 x 10 ft room whose right side is one
    // line instead of a wall. The outline must be warned about and must not be saved without the tick.
    void SmokeRoomWarning()
    {
        var scale = current.Scales[page];
        double unit = scale.A.Distance(scale.B) / (double)scale.Feet;
        const int foot = 20;
        int width = (int)Math.Round(foot * 1000 / unit), height = (int)Math.Round(width * ratio);
        int left = width / 2 - 6 * foot, top = height / 2 - 5 * foot, right = left + 12 * foot, bottom = top + 10 * foot;
        Rules.Require(left > 2 * foot && top > 2 * foot, "Room warning smoke page is too small.");
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            void Line(int x, int y, int w, int h) => dc.DrawRectangle(Brushes.Black, null, new Rect(x, y, w, h));
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
            foreach (int gap in new[] { 0, foot / 2 })
            {
                Line(left - foot / 2, top - gap, 12 * foot + foot / 2, 3);
                Line(left - foot / 2, bottom + gap, 12 * foot + foot / 2, 3);
                Line(left - gap, top - foot / 2, 3, 11 * foot);
            }
            Line(right, top, 3, 10 * foot);
        }
        var sheet = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        sheet.Render(visual); sheet.Freeze();
        var source = Plan.Source; int traces = current.Traces.Length;
        string failure = "The room review window did not open.";
        // Only the test room is shown, so its orange edge can be seen in the picture.
        var (walls, ceilings, mark) = (WallsVisible.IsChecked, CeilingsVisible.IsChecked, sourceMark);
        WallsVisible.IsChecked = CeilingsVisible.IsChecked = false; sourceMark = null;
        Plan.Source = sheet; FitPage();
        reviewing = (d, candidate, tick) =>
        {
            try
            {
                Shot("10-room-warning", (FrameworkElement)d.Content);
                Shot("11-room-warning-plan");
                failure = candidate.Warning?.Contains("edges in orange") != true || candidate.Unconfirmed.Length == 0 ? "The doubtful room edge was not reported."
                    : tick.Parent == null || tick.IsChecked == true ? "The tick box for a doubtful room is missing or already ticked."
                    : !d.Shows(tick) ? "The tick box is hidden until the window is scrolled."
                    : !Overlay.Children.OfType<System.Windows.Shapes.Polyline>().Any(l => l.Stroke == FlaggedInk && l.StrokeThickness >= 8) ? "The doubtful edge is not marked on the plan."
                    : !d.Press().Contains("tick the box") || !d.IsVisible ? "A doubtful room could be saved without the tick." : "";
            }
            finally { if (d.IsVisible) d.Close(); }
        };
        try { ReviewRoom(new Pt((left + 6 * foot) * 1000.0 / width, (top + 5 * foot) * 1000.0 / width)); }
        finally
        {
            reviewing = null; Plan.Source = source; sourceMark = mark;
            WallsVisible.IsChecked = walls; CeilingsVisible.IsChecked = ceilings; Draw();
        }
        Rules.Require(failure == "", failure);
        Rules.Require(current.Traces.Length == traces, "Closing the review window saved a room.");
    }
    // The scan review with a sound 16 x 7 ft room and above it an outline that takes in two rooms, 16 x 8 ft
    // with a 6 ft wall inside. The second must be warned about. It must not be saved without the tick on its red line, nor be left out unnoticed with that tick alone.
    void SmokeScanReview()
    {
        var scale = current.Scales[page];
        double unit = scale.A.Distance(scale.B) / (double)scale.Feet;
        const int foot = 20;
        int width = (int)Math.Round(foot * 1000 / unit), height = (int)Math.Round(width * ratio);
        Rules.Require(width >= 22 * foot && height > 18 * foot, "Scan review smoke page is too small.");
        var pixels = Enumerable.Repeat((byte)255, width * height * 4).ToArray();
        void Line(double x, double y, double w, double h)
        {
            for (int v = (int)(y * foot); v < (int)(y * foot) + Math.Max(3, (int)(h * foot)); v++)
            for (int u = (int)(x * foot); u < (int)(x * foot) + Math.Max(3, (int)(w * foot)); u++)
                pixels[4 * (v * width + u)] = pixels[4 * (v * width + u) + 1] = pixels[4 * (v * width + u) + 2] = 0;
        }
        Pt[] Room(double top, double bottom)
        {
            foreach (double gap in new[] { 0, .5 })
            {
                Line(2.5, top - gap, 17, 0); Line(2.5, bottom + gap, 17, 0);
                Line(3 - gap, top - .5, 0, bottom - top + 1); Line(19 + gap, top - .5, 0, bottom - top + 1);
            }
            Pt At(double x, double y) => new(x * foot * 1000 / width, y * foot * 1000 / width);
            return [At(3, top), At(19, top), At(19, bottom), At(3, bottom)];
        }
        List<Space> spaces = [new(Room(10.5, 17.5), 112, []), new(Room(1.5, 9.5), 128, [])];
        Line(11, 1.5, 0, 6); Line(11.5, 1.5, 0, 6);
        var raster = new Raster(pixels, width, height, ratio);
        var doubts = RoomFinder.Doubts(raster, scale, spaces);
        Rules.Require(doubts[0] == null && doubts[1] != null, "Scan review smoke rooms were judged wrongly.");
        var survey = OpeningSurvey.Inspect(spaces, scale, 9, [], [], raster);
        int traces = current.Traces.Length;
        string failure = "The scan review window did not open.";
        static IEnumerable<string> Texts(DependencyObject o) => LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>().SelectMany(Texts).Concat(o is TextBlock t ? [t.Text] : []);
        // Where the outlines come from: the third room was added, and one name has no outline.
        spaces.Add(new([new(spaces[0].Corners[0].X, spaces[0].Corners[2].Y + 2), new(spaces[0].Corners[1].X, spaces[0].Corners[2].Y + 2),
            new(spaces[0].Corners[1].X, spaces[0].Corners[2].Y + 6), new(spaces[0].Corners[0].X, spaces[0].Corners[2].Y + 6)], 20, []));
        var scan = new PageScan(spaces, ["Outline from Find room.", null, "Added by Find room."], [.. doubts, null], [false, false, true], [new("PANTRY", spaces[0].Corners[1], 8)]);
        reviewingFloor = (d, rooms, alarm, good, picked) =>
        {
            try
            {
                var texts = Texts((DependencyObject)d.Content).ToArray();
                if (!texts.Contains("Outline from Find room.") || !texts.Contains("Added by Find room.") || !texts.Any(t => t.StartsWith("1 room name on this page is in no outline: PANTRY.")))
                { failure = "The scan review does not say which outlines are from Find room or which names have none."; return; }
                Shot("12-scan-review", (FrameworkElement)d.Content);
                var tick = rooms[1].Checked;
                failure = alarm == null || !alarm.Text.StartsWith("1 of 3 ") || !d.Shows(alarm) ? "The scan review does not show the warning at the top."
                    : tick == null || tick.IsChecked == true || rooms[0].Checked != null || rooms[2].Checked != null ? "The tick for a doubtful scanned room is missing, already ticked or on the wrong room."
                    : tick.Content is not TextBlock { Text: var reason } || !reason.Contains("wall about 6 ft") ? "The reason for the doubt is not beside the room."
                    : rooms[1].Wall.SelectedIndex != 2 || rooms[0].Wall.SelectedIndex != 1 ? "The bathroom board did not reach the washroom, or reached another room."
                    : rooms.Any(r => r.Include.IsChecked == true) ? "A scanned room starts selected." : "";
                if (failure != "") return;
                tick!.BringIntoView(); d.UpdateLayout();
                Shot("13-scan-review-list", (FrameworkElement)d.Content);
                if (!d.Shows(tick)) { failure = "The tick for a doubtful scanned room cannot be scrolled into view."; return; }
                // The button takes the sound room only, also when the doubtful one had been selected.
                rooms[1].Include.IsChecked = true;
                good.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); d.UpdateLayout();
                if (rooms[0].Include.IsChecked != true || rooms[1].Include.IsChecked == true || rooms[2].Include.IsChecked == true
                    || !picked.Text.Contains("Left out as doubtful: 2.") || !picked.Text.Contains("added by Find room): 3.")) { failure = "Selecting the good rooms took a doubtful one or an added one, or did not say which was left out."; return; }
                good.BringIntoView(); d.UpdateLayout();
                Shot("14-scan-review-select", (FrameworkElement)d.Content);
                rooms[1].Include.IsChecked = true;
                if (!d.Press().Contains("tick its red line") || !d.IsVisible) { failure = "A doubtful scanned room could be saved without its tick."; return; }
                (tick!.IsChecked, rooms[1].Include.IsChecked) = (true, false);
                if (!d.Press().Contains("not the box beside its area") || !d.IsVisible) { failure = "A doubtful scanned room with only its red line ticked is left out without a word."; return; }
                // With nothing ticked, Continue would end the review at once. Enter in a box must not.
                tick.IsChecked = false;
                foreach (var room in rooms) room.Include.IsChecked = false;
                if (!Enter(rooms[0].Height)) { failure = "The height box of the scan review did not get the keyboard."; return; }
                if (!d.IsVisible) { failure = "Enter after a typed height ends the scan review."; return; }
                // Whatever is used in a row, the plan shows that room. The texts above the list change, but the list stays where it is.
                var list = (ListBox)((FrameworkElement)tick.Parent).Parent;
                bool first = list.SelectedIndex == 0;
                picked.MaxWidth = 400; // Two lines, as on a page with many rooms.
                good.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                double Top() { d.UpdateLayout(); return list.TranslatePoint(new Point(), (UIElement)list.Parent).Y; }
                double top = Top();
                if (!first || !rooms[1].Include.Focus() || list.SelectedIndex != 1) { failure = "A click in a row of the scan review does not show that room."; return; }
                rooms[1].Include.IsChecked = true;
                if (picked.Text != "" || Math.Abs(Top() - top) > .5) { failure = $"Choosing a room moves the list under the mouse by {Top() - top:N1}."; return; }
                // The wheel over a board list that was just used, first as the window gets it, then as the list gets it.
                var wheel = new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, -120) { RoutedEvent = PreviewMouseWheelEvent };
                int board = rooms[0].Wall.SelectedIndex;
                bool used = rooms[0].Wall.Focus();
                rooms[0].Wall.RaiseEvent(wheel);
                if (!wheel.Handled) rooms[0].Wall.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, -120) { RoutedEvent = MouseWheelEvent });
                if (!used || rooms[0].Wall.SelectedIndex != board) { failure = "The mouse wheel changes the board of a scanned room."; return; }
                (tick.IsChecked, rooms[1].Include.IsChecked) = (true, false);
                good.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (rooms.Take(2).Any(r => r.Include.IsChecked != true)) { failure = "A doubtful room that was ticked as checked is not selected with the others."; return; }
                // This page holds other measurements, so the window may still refuse the room, but no longer for the tick.
                if (d.Press().Contains("tick its red line")) failure = "A doubtful scanned room is refused after its tick.";
            }
            finally { if (d.IsVisible) d.Close(); }
        };
        try { ReviewFloor(page, raster, spaces, ["Sound", "Washroom", ""], new([page], 9, 0, 0, 1, false, false), [], [], [], survey, [], scan.Doubts, scan: scan); }
        finally { reviewingFloor = null; }
        Rules.Require(failure == "", failure);
        Rules.Require(current.Traces.Length == traces, "The scan review saved a room by itself.");
    }
    // Enter the way Windows sends it to the box that has the keyboard, so that the main button of the window can take it.
    static bool Enter(TextBox box)
    {
        if (!box.Focus()) return false;
        System.Windows.Input.InputManager.Current.ProcessInput(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(box)!, 0, System.Windows.Input.Key.Enter)
            { RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent });
        return true;
    }
    // The whole of Scan building on the practice drawing, in its real windows: Esc and Cancel at every step, nothing selected, not saved, saved and undone.
    async Task SmokeScan()
    {
        await LoadProject(Documents.Sample(true) with { Traces = [] }, s => { using var f = App.SampleStream(); f.CopyTo(s); });
        var id = current.Id;
        string esc = "", failure = "", asked = "";
        int settings = 0, reviews = 0;
        void Escape() => RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(this)!, 0, System.Windows.Input.Key.Escape)
            { RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent });
        void Follow(object? sender, EventArgs e)
        {
            if (esc == "" || !Status.Text.Contains(esc, StringComparison.Ordinal)) return;
            esc = "";
            // The count of places comes from the work itself. The other lines are shown before it starts, so the key waits until it runs.
            if (Status.Text.Contains("places checked", StringComparison.Ordinal)) Escape(); else Dispatcher.BeginInvoke(Escape);
        }
        async Task Flow(string name, string key, int[] pages, bool select, bool save, string status, int windows, int looked, string message)
        {
            esc = key; failure = asked = ""; settings = reviews = 0;
            configuringScan = (d, height, boxes) =>
            {
                try
                {
                    settings++;
                    if (pages.Length == 0) return;
                    height.Text = "8";
                    foreach (var (number, box) in boxes) box.IsChecked = pages.Contains(number);
                    if (!Enter(height)) { failure = "the height box did not get the keyboard"; return; }
                    if (!d.IsVisible) { failure = "Enter after the typical height starts the scan"; return; }
                    failure = d.Press();
                }
                finally { if (d.IsVisible) d.Close(); }
            };
            reviewingFloor = (d, rooms, alarm, good, picked) =>
            {
                try
                {
                    reviews++;
                    if (failure != "" || message == "" && !select) return;
                    if (select)
                    {
                        // One line is no wall, so the practice room is doubtful and needs its own tick.
                        if (rooms is not [{ Checked: { IsChecked: false } tick }]) { failure = "The practice room is missing, or it is not marked as doubtful."; return; }
                        tick.IsChecked = true;
                        good.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                    failure = d.Press();
                }
                finally { if (d.IsVisible) d.Close(); }
            };
            answering = m => { asked = m; return save; };
            await ScanPlans();
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Rules.Require(failure == "" && esc == "", $"Scan building, {name}: {(failure == "" ? "Esc was never pressed" : failure)}");
            Rules.Require(Status.Text == status && settings == windows && reviews == looked && (message == "" ? asked == "" : asked.Contains(message, StringComparison.Ordinal)) && !busy && Root.IsEnabled,
                $"Scan building, {name}: status \"{Status.Text}\", {settings} settings and {reviews} reviews opened, message \"{asked}\".");
            Rules.Require(current.Traces.Length == (save ? 2 : 0) && store.Load(id).Traces.Length == current.Traces.Length, $"Scan building, {name}: {current.Traces.Length} measurements.");
        }
        var status = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        status.AddValueChanged(Status, Follow);
        try
        {
            const string cancelled = "Scan cancelled.";
            await Flow("Esc while the schedules are read", "Reading schedules", [1], false, false, cancelled, 0, 0, "");
            await Flow("Cancel in the settings", "", [], false, false, cancelled, 1, 0, "");
            await Flow("Esc while the page is drawn", "Scanning page 1", [1], false, false, cancelled, 1, 0, "");
            await Flow("Esc while the rooms are measured", "places checked", [1], false, false, cancelled, 1, 0, "");
            await Flow("Cancel in the review", "", [1], false, false, cancelled, 1, 1, "");
            await Flow("Esc on the second page", "Scanning page 2", [1, 2], true, false, cancelled, 1, 1, "");
            await Flow("nothing selected", "", [1], false, false, "No measurements selected.", 1, 1, "Page 1 • 0 of 1 areas");
            await Flow("not saved", "", [1], true, false, "Scan not saved.", 1, 1, "Page 1 • 1 of 1 areas");
            await Flow("saved", "", [1], true, true, "Scan saved.", 1, 1, "Page 1 • 1 of 1 areas");
            var saved = store.Load(id);
            var area = saved.Calculate().Area;
            // 44 ft of wall at 8 ft and 120 sq ft of ceiling. No opening was entered, so none is deducted.
            Rules.Require(saved.Traces.All(t => t.ScannedRoom != null) && Math.Abs(area.Ceiling - 120) < 2 && Math.Abs(area.Installed - 472) < 6, $"Scan building saved {area.Installed:N1} sq ft, {area.Ceiling:N1} of it ceiling.");
            MoveHistory(false);
            Rules.Require(store.Load(id).Traces.Length == 0, "Undo did not take the scan back.");
        }
        finally { status.RemoveValueChanged(Status, Follow); configuringScan = null; reviewingFloor = null; answering = null; }
    }
    // Floor heights in the real window. The practice wall has a typed height, so 9 ft typed for its page changes
    // it only with the replace tick, and the locked ceiling never. One undo puts the saved project back.
    void SmokeFloorHeights()
    {
        ClearDraft();
        string Stored() => System.Text.Json.JsonSerializer.Serialize(store.Load(current.Id));
        string before = Stored();
        var wall = current.Traces.First(t => t.Page == 1 && !t.Ceiling && t.Tops == null);
        string failure = "The floor heights window did not open.";
        enteringHeights = (d, rows, replace, total) =>
        {
            try
            {
                var row = rows.Single(r => r.Page == 1);
                if (d.Press() != "Type a height for at least one page first.") { failure = "Applying with empty boxes is not refused: " + d.Message; return; }
                row.Wall.Text = "9";
                if (d.Message != "") { failure = "An old message stays after a height is typed: " + d.Message; return; }
                if (!row.Result.Text.Contains("1 wall stays: entered earlier (8 ft).")) { failure = "A typed wall height is not kept without the tick: " + row.Result.Text; return; }
                replace.IsChecked = true;
                var locked = rows.Single(r => r.Page == 2);
                locked.Ceiling.Text = "9";
                if (!row.Result.Text.Contains("1 wall will be 9 ft (now 8 ft).") || locked.Result.Text != "1 ceiling stays: locked." || !total.Text.Contains("With these heights: "))
                { failure = $"The floor heights preview is wrong: {row.Result.Text} {locked.Result.Text} {total.Text}"; return; }
                Shot("14-floor-heights", (FrameworkElement)d.Content);
                failure = d.Shows(total) ? d.Press() : "The estimate is hidden until the floor heights window is scrolled.";
            }
            finally { if (d.IsVisible) d.Close(); }
        };
        try { EnterFloorHeights(this, new RoutedEventArgs()); }
        finally { enteringHeights = null; }
        Rules.Require(failure == "", failure);
        Rules.Require(store.Load(current.Id).Traces.Single(t => t.Id == wall.Id) is { Height: 9 } saved && saved.HeightSource == FloorHeights.Source(1)
            && Status.Text.StartsWith("Heights saved for 1 wall."), "The floor height was not saved.");
        MoveHistory(false);
        Rules.Require(Stored() == before, "Undo did not put the floor heights back.");
    }
    // Measurement only (CI): DEP_OCR_JOBS lists downloaded drawings and pages ("path|1,2,3;path|4").
    // Every listed page is read with Windows OCR, whether or not it has a text layer, and the height
    // readings are written for scoring. Nothing is checked here; the drawings are never stored with the program.
    internal async Task OcrValidation()
    {
        var jobs = Environment.GetEnvironmentVariable("DEP_OCR_JOBS");
        var target = Path.Combine(Path.GetTempPath(), "DrywallEstimatorPro-ocr-validation.tsv");
        if (string.IsNullOrEmpty(jobs)) return;
        var output = new List<string>();
        foreach (var job in jobs.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = job.Split('|');
            var name = Path.GetFileName(parts[0]);
            try
            {
                using var pdf = await Blueprint.Open(s => { using var f = File.OpenRead(parts[0]); f.CopyTo(s); });
                var problems = new List<string>();
                var read = HeightOcr(pdf, _ => { }, problems);
                var collector = new HeightCollector();
                foreach (var part in parts[1].Split(','))
                {
                    int number = int.Parse(part, CultureInfo.InvariantCulture);
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    var pieces = await read(number, CancellationToken.None);
                    output.Add($"PAGE\t{name}\t{number}\t{pieces.Count}\t{watch.ElapsedMilliseconds}\t{(problems.Count > 0 ? problems[0] : "")}");
                    foreach (var piece in pieces) output.Add($"TEXT\t{name}\t{number}\t{piece.At.X.ToString("0.#", CultureInfo.InvariantCulture)}\t{piece.At.Y.ToString("0.#", CultureInfo.InvariantCulture)}\t{piece.Text}");
                    if (pieces.Count > 0) collector.Add(number, pieces, string.Join("\n", pieces.Select(x => x.Text)), OcrText.Method);
                }
                foreach (var n in collector.Finish().Notes)
                    output.Add(string.Join('\t', "NOTE", name, n.Page, n.Surface, n.Rise is decimal r ? r.ToString("0.##", CultureInfo.InvariantCulture) + "/12" : n.Feet.ToString("0.####", CultureInfo.InvariantCulture), n.Unit ?? "", n.Line));
            }
            catch (Exception ex) { output.Add($"ERROR\t{name}\t{ex.Message}"); }
        }
        File.WriteAllLines(target, output);
    }

    internal async Task Smoke(string home)
    {
        if (Testing) { Width = 1366; Height = 820; }
        await LoadProject(Documents.Sample(true), s => { using var f = App.SampleStream(); f.CopyTo(s); });
        Rules.Require(Plan.Source != null && Rows.Items.Count == 1 && current.Calculate().Area.Installed == 451, "First page smoke failed.");
        Rules.Require(VersionLabel.Text.StartsWith("0.2.3.8 "), "Header shows the wrong version: " + VersionLabel.Text);
        Rules.Require(StartVersion.Text.EndsWith("    " + AppVersion), "Start page shows the wrong version: " + StartVersion.Text);
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("01-worked-example");
        var testImage = (BitmapSource)Plan.Source!;
        var testPixels = new byte[testImage.PixelWidth * testImage.PixelHeight * 4];
        testImage.CopyPixels(testPixels, testImage.PixelWidth * 4, 0);
        var outline = GuidedRoom.Fit(new Raster(testPixels, testImage.PixelWidth, testImage.PixelHeight, ratio),
            current.Traces[0].Points[..4], current.Scales[1], await drawing!.Vertices(1));
        Rules.Require(Math.Abs(Geometry.Measure(outline.Corners, true, current.Scales[1]) - 120) < 1.2m, "Guided room smoke failed.");
        var scanImage = new Raster(testPixels, testImage.PixelWidth, testImage.PixelHeight, ratio);
        var spaces = await Task.Run(() => BuildingScan.Detect(scanImage, current.Scales[1]));
        Rules.Require(spaces.Count == 1 && spaces[0].Gaps.Length > 0, "Automatic room and doorway failed.");
        var autoProject = BuildingTakeoff.Apply(current with { Id = Guid.NewGuid(), Traces = [] },
            [new RoomSelection(1,"Test room",spaces[0],8,0,0,[])]);
        var finding=new OpeningFinding(1,new(200,100),new(210,101),2,"Door","D1","Pocket",3,7,0,false,true,"Smoke");
        autoProject=autoProject with {Findings=[finding]};
        using (var sample = App.SampleStream()) store.Save(autoProject, sample);
        Rules.Require(store.Load(autoProject.Id).Traces.All(t=>t.ScannedRoom=="Test room"),"Scanned rooms failed to persist.");
        Rules.Require(store.Load(autoProject.Id).Findings.Single()==finding,"Opening inventory failed to persist.");
        string ocrStatus;
        try
        {
            var recognized = await Recognize((BitmapSource)Plan.Source!);
            ocrStatus = recognized.Contains("Floor", StringComparison.OrdinalIgnoreCase)
                ? "PASS Windows OCR practice page" : "REVIEW Windows OCR missed practice title";
        }
        catch (Exception ex) { ocrStatus = "UNVERIFIED Windows OCR " + ex.Message; }
        // OCR inside automatic heights: a wide synthetic sheet (wider than one OCR tile) with a
        // ceiling note far to the right. Checks the value, the OCR mark and the page position.
        string ocrHeights;
        try
        {
            const int width = 9000, height = 1800;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
                var face = new Typeface("Arial");
                dc.DrawText(new FormattedText("CLG HT 9'-0\"", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 60, Brushes.Black, 1), new Point(7200, 900));
                dc.DrawText(new FormattedText("BEDROOM 2", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 60, Brushes.Black, 1), new Point(1200, 400));
            }
            var sheet = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            sheet.Render(visual);
            var lines = OcrText.Parse(await RunOcr(ReadLinesScript, sheet, TimeSpan.FromMinutes(3)));
            var pieces = OcrText.Pieces(lines, width);
            var found = Blueprint.PageHeights(1, pieces, string.Join("\n", pieces.Select(x => x.Text))).Select(n => n with { Method = OcrText.Method }).ToList();
            var ceilingNote = found.FirstOrDefault(n => n.Surface == "Ceiling");
            // The note is drawn from x 7200 px: about 800 to 850 page units across, 100 to 110 down.
            ocrHeights = ceilingNote is { Feet: 9m, At: Pt at } && at.X is > 790 and < 880 && at.Y is > 95 and < 115
                ? $"PASS Windows OCR heights tiled sheet ({lines.Count} lines, note at {at.X:0},{at.Y:0})"
                : $"REVIEW Windows OCR heights read: {string.Join(" | ", lines.Select(l => l.Text))} -> {string.Join(" | ", found)}";
        }
        catch (Exception ex) { ocrHeights = "UNVERIFIED Windows OCR heights " + ex.Message; }
        // A PDF page drawn in strips, the way Auto heights reads a scanned page.
        string ocrPage;
        try
        {
            var read = await RecognizeLines(drawing!, 1, default);
            ocrPage = read.Any(x => x.Text.Contains("Floor", StringComparison.OrdinalIgnoreCase))
                ? $"PASS Windows OCR PDF page in strips ({read.Count} lines)" : "REVIEW Windows OCR missed the practice title in strips";
        }
        catch (Exception ex) { ocrPage = "UNVERIFIED Windows OCR PDF page " + ex.Message; }
        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "DrywallEstimatorPro-ocr.log"), [ocrStatus, ocrHeights, ocrPage]);
        Commit(current with { Terms = current.Terms with { Tax = 0 } });
        var id = current.Id; Reset();
        await LoadProject(store.Load(id));
        await Turn(2);
        Rules.Require(page == 2 && SelectedTrace?.Ceiling == true && Plan.Source != null, "Second page smoke failed.");
        var ceiling = SelectedTrace!;
        Pt corner = ceiling.Points[0];
        Pt moved = corner with { X = corner.X + 20 };
        SaveMovedPoint(ceiling, 0, moved);
        var updated = store.Load(id);
        Rules.Require(updated.Traces.Single(t => t.Id == ceiling.Id).Points[0] == moved
            && updated.Calculate().Area.Ceiling != 120, "Ceiling point edit was not saved.");
        await Turn(1);
        var wall = SelectedTrace!;
        var opening = wall.Openings.Single();
        SaveMovedPoint(wall, 0, wall.Points[0] with { X = wall.Points[0].X + 10 });
        var updatedWall = store.Load(id).Traces.Single(t => t.Id == wall.Id);
        Rules.Require(updatedWall.Points[0] == updatedWall.Points[^1] && updatedWall.Points[0] != wall.Points[0]
            && updatedWall.Openings.Single() == opening, "Closed wall point edit lost closure or opening deductions.");
        var positioned = opening with { Segment = 0, Offset = 2 };
        Replace(updatedWall with { Openings = [positioned] });
        Rules.Require(store.Load(id).Traces.Single(t => t.Id == wall.Id).Openings.Single() == positioned,
            "Opening location failed to persist.");
        Commit(current with { Catalogue = [new Board("Type X", 4, 12, 20)] }, wall.Id);
        Replace(SelectedTrace! with { FaceA = [1, 0] });
        var loaded = store.Load(id);
        Rules.Require(loaded.Calculate().Materials.Count == 2 && loaded.Traces.Single(t => t.Id == wall.Id).FaceA.SequenceEqual(new[] { 1, 0 }), "Layer persistence failed.");
        var job = loaded with { Address = "Sample site" };
        var revision = Revision.Create(job, "Quotation", "Sample", "April", "Due", "Test", "Review", 0);
        Commit(job with { Revisions = [revision] });
        store.Load(id).Revisions.Single().Verify();
        Documents.Export(loaded, Path.Combine(home, "estimate.pdf"));
        var before = current;
        var clash = before with { Traces = before.Traces.Select(t => t.Ceiling ? t : t with { HeightStatus = HeightStatus.Conflict }).ToArray() };
        bool refused = false;
        try { Documents.Export(clash, Path.Combine(home, "blocked.pdf")); } catch (ArgumentException) { refused = true; }
        Rules.Require(refused && !File.Exists(Path.Combine(home, "blocked.pdf")), "A height conflict reached a customer estimate.");
        Documents.Export(clash, Path.Combine(home, "internal.pdf"), ExportPurpose.Internal);
        try
        {
            Directory.CreateDirectory(ShotFolder);
            File.Copy(Path.Combine(home, "estimate.pdf"), Path.Combine(ShotFolder, "estimate.pdf"), true);
            File.Copy(Path.Combine(home, "internal.pdf"), Path.Combine(ShotFolder, "internal.pdf"), true);
        }
        catch (IOException) { }
        var cleared = Readiness.Accept(clash, Readiness.Open(clash).First(), "Smoke check", DateTimeOffset.Now);
        Commit(cleared);
        Rules.Require(store.Load(id).Accepted.Length == 1 && Readiness.Open(store.Load(id)).Length == Readiness.Open(clash).Length - 1, "Export acceptance not saved.");
        Commit(before);
        var curved=new Trace(Guid.NewGuid(),page,false,[new(200,300),new(600,300)],8,1,
            [new Opening(3,7,1){Segment=0,Offset=11}]){ArcThrough=new(400,100)};
        Commit(current.Add(curved),curved.Id);
        Rules.Require(SelectedTrace?.ArcThrough==curved.ArcThrough,"Arc selection failed.");
        SaveMovedPoint(curved,2,new(400,90));
        var savedArc=store.Load(id).Traces.Single(t=>t.Id==curved.Id);
        Rules.Require(savedArc.ArcThrough==new Pt(400,90) &&
            savedArc.SegmentFeet(0,current.Scales[page])>15.7m && savedArc.Openings.Single().Offset==11,
            "Curved face or opening lost after edit.");
        Replace(savedArc with {Height=12,Tops=[8,12],HeightSource="Smoke"});
        var profile=store.Load(id).Traces.Single(t=>t.Id==curved.Id);
        Rules.Require(profile.HeightSource=="Smoke" && profile.Quantify(current.Scales[page]).Gross==
            profile.SegmentFeet(0,current.Scales[page])*10,"Height edit or persistence failed.");
        await Turn(2);
        var plane=SelectedTrace!;
        Replace(plane with {RisePer12=6,CeilingLevel=9});
        var savedPlane=store.Load(id).Traces.Single(t=>t.Id==plane.Id);
        Rules.Require(savedPlane.CeilingLevel==9 && savedPlane.Quantify(current.Scales[page]).Ceiling>
            plane.Quantify(current.Scales[page]).Ceiling,"Ceiling slope failed.");
        // 0.2.3.1 automatic heights, lock, undo, gables and 3D preview.
        var scan=await drawing!.Heights(null,default);
        Rules.Require(scan.Skipped.Count<drawing.Count,"Height text reading failed.");
        var centre=new Pt(plane.Points.Average(p=>p.X),plane.Points.Average(p=>p.Y));
        var note=Vertical.Read(page,[new TextPiece("CLG HT",centre,2),new TextPiece("9'-6\"",centre with {Y=centre.Y+4},2)],"REFLECTED CEILING PLAN").Single();
        var proposal=HeightResolver.ProposeAll(current,[note],_=>null).Single(x=>x.Trace==plane.Id);
        Rules.Require(proposal is {Status:HeightStatus.Medium,Feet:9.5m},"Height proposal failed.");
        Commit(HeightResolver.Apply(current,[proposal]),plane.Id);
        Rules.Require(store.Load(id).Traces.Single(t=>t.Id==plane.Id) is {CeilingLevel:9.5m,HeightStatus:HeightStatus.Medium},"Applied height failed to persist.");
        var sourceRef=store.Load(id).Traces.Single(t=>t.Id==plane.Id).Evidence().SingleOrDefault();
        Rules.Require(sourceRef is {Page:var sp,At:Pt sa} && sp==page && sa==note.At,"Height evidence not recorded.");
        await ShowSource(sourceRef!);
        Rules.Require(sourceMark?.At==note.At && Overlay.Children.OfType<System.Windows.Shapes.Ellipse>().Any(),"Click-to-source navigation failed.");
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("02-height-source");
        MoveHistory(false);
        Rules.Require(store.Load(id).Traces.Single(t=>t.Id==plane.Id).CeilingLevel==9,"Height undo failed.");
        MoveHistory(true);
        Rules.Require(store.Load(id).Traces.Single(t=>t.Id==plane.Id).CeilingLevel==9.5m,"Height redo failed.");
        Commit(current with {Traces=current.Traces.Select(t=>t.Id==plane.Id?t with {Locked=true,HeightStatus=HeightStatus.Confirmed}:t).ToArray()},plane.Id);
        var relocked=HeightResolver.Apply(current,HeightResolver.ProposeAll(current with {Traces=current.Traces.Select(t=>t with {Locked=false}).ToArray()},[note with {Feet=12}],_=>null));
        Rules.Require(relocked.Traces.Single(t=>t.Id==plane.Id).CeilingLevel==9.5m && store.Load(id).Traces.Single(t=>t.Id==plane.Id).Locked,"Locked height changed.");
        Draw();
        var preview=new Canvas();
        Rules.Require(DrawPreview(preview,current.Traces.Where(t=>t.Page==page && t.ArcThrough==null).ToList(),current.Scales[page],35,800,600)>0 && preview.Children.Count>0,"3D preview failed.");
        var firstPage=new Canvas();
        if(current.Scales.TryGetValue(1,out var firstScale) && DrawPreview(firstPage,current.Traces.Where(t=>t.Page==1 && t.ArcThrough==null).ToList(),firstScale,35,800,600)>0)
            Shot("03-3d-preview", firstPage, 800, 600);
        // 0.2.3.3 real 3D model: build, pick by click position, isolate, orbit, zoom, pan, then jump to the drawing.
        var scene=SceneBuilder.Build(current,page);
        Rules.Require(scene.Faces.Length>0 && scene.WorstDifference<=.001,$"3D model does not reconcile ({scene.WorstDifference:P3}).");
        var model=ModelFor(scene);
        var modelWindow=new Window{Owner=this,Width=1150,Height=760,Content=model,Title="3D model (smoke test)"};
        modelWindow.Show();
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        int shown=model.Visible;
        var aim=scene.Faces.Select(f=>(Face:f,At:model.ScreenOf(f))).FirstOrDefault(x=>x.At is Point at && model.Pick(at)?.Trace==x.Face.Trace);
        Rules.Require(aim.Face!=null,"3D click selection found no face under its own centre.");
        model.Select(model.Pick(aim.At!.Value));
        Rules.Require(model.Selection?.Trace==aim.Face!.Trace,"3D selection failed.");
        model.IsolateTrace();
        Rules.Require(model.Visible==scene.Faces.Count(f=>f.Trace==aim.Face.Trace) && model.Visible<=shown,"3D isolation failed.");
        model.ShowAll();
        Rules.Require(model.Visible==shown,"3D show all failed.");
        double yaw=model.Yaw,dist=model.Distance;
        model.Rotate(30,10); model.Zoom(.8); model.Pan(20,10);
        Rules.Require(model.Yaw!=yaw && Math.Abs(model.Distance-dist*.8)<1e-9,"3D rotate or zoom failed.");
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("04-3d-model",model);
        await ShowTrace(aim.Face);
        Rules.Require(page==aim.Face.Page && SelectedTrace?.Id==aim.Face.Trace,"3D to drawing navigation failed.");
        modelWindow.Close();
        // A vaulted room for the manual: two planes rising to the ridge, gables on the 12 ft eave, walls with a door.
        var demoScale=new Calibration(new(0,0),new(100,0),10);
        var lid=new Trace(Guid.NewGuid(),1,true,[new(100,100),new(220,100),new(220,300),new(100,300)],0,1,[]);
        var demo=CeilingTools.VaultWithGables(lid,demoScale,0,6,3,12,true).ToList();
        demo.Add(new Trace(Guid.NewGuid(),1,false,[new(100,100),new(220,100),new(220,300),new(100,300),new(100,100)],12,1,[new Opening(3,7,1){Segment=2,Offset=4}]));
        var demoScene=SceneBuilder.Build(demo,demoScale);
        Rules.Require(demoScene.WorstDifference<1e-6,"3D vault demo does not reconcile.");
        var demoView=new ModelView(demoScene,id=>demo.First(t=>t.Id==id).Ceiling?Colors.SteelBlue:Colors.Teal);
        var demoWindow=new Window{Owner=this,Width=1150,Height=760,Content=demoView,Title="3D vault (smoke test)"};
        demoWindow.Show();
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        demoView.Select(demoScene.Faces.First(f=>f.Kind==SurfaceKind.Vaulted));
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("07-3d-vault",demoView);
        demoWindow.Close();
        // 0.2.3.3 review dashboard and correction cost preview on the smoke project.
        var board=ReviewBoard.Items(current);
        Rules.Require(board.Length==current.Traces.Count(t=>current.Scales.ContainsKey(t.Page)) && ReviewBoard.Counts(board).Sum(c=>c.Count)==board.Length,"Dashboard counts failed.");
        var someWall=current.Traces.First(t=>!t.Ceiling && current.Scales.ContainsKey(t.Page));
        var beforeCost=current.Calculate();
        var cost=ReviewBoard.Preview(current,ReviewBoard.WithHeight(someWall,someWall.Height+1));
        Rules.Require(cost.Area>0 && current.Calculate().Area.Installed==beforeCost.Area.Installed,"Correction preview failed or changed the project.");
        var dash=ShowDashboard();
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("05-review-dashboard",(FrameworkElement)dash.Content);
        dash.Close();
        var tree=Hierarchy.Build(current);
        Rules.Require(tree.Area==current.Calculate().Area.Installed && tree.All().Select(n=>n.Id).Distinct().Count()==tree.All().Count(),"Hierarchy failed.");
        var treeWindow=ShowHierarchy();
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("06-hierarchy",(FrameworkElement)treeWindow.Content);
        treeWindow.Close();
        // 0.2.3.3 Run Performance Test: the real dialogs, with a 10-page run on this machine.
        var chooser=PerformanceChooser(out var sizeBoxes);
        Rules.Require(sizeBoxes.Length==Performance.Sizes.Length,"Performance sizes missing.");
        chooser.Show();
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("08-performance-test",(FrameworkElement)chooser.Content);
        chooser.Close();
        var perfRows=await Performance.Run([10],null,default,Path.Combine(Path.GetTempPath(),"dep-smoke-performance"));
        Rules.Require(perfRows.Count>=5 && perfRows.All(r=>r.Seconds>=0),"Performance test failed.");
        var perfCsv=Path.Combine(Path.GetTempPath(),"dep-smoke-performance.csv");
        File.WriteAllText(perfCsv,Performance.Csv(perfRows,"Run Performance Test (Windows smoke test, build machine)"));
        var results=PerformanceResults(perfRows,perfCsv);
        results.Show();
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Shot("09-performance-results",(FrameworkElement)results.Content);
        results.Close();
        SmokeRoomWarning();
        SmokeScanReview();
        SmokeFloorHeights();
        await SmokeScan();
    }
}
