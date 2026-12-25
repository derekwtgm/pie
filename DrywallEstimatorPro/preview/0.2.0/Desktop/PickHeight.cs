using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Drywall;

public partial class Main
{
    // What the smoke test looks at in the open window: one line of the list, and the parts around it.
    sealed record PickLine(PickRow Row, CheckBox Tick, TextBlock Present);
    sealed record PickParts(TextBox Box, TextBlock Said, Panel Choices, Button Floor, List<PickLine> Lines, ComboBox Page, ComboBox Kind, Button All, CheckBox Lock, TextBlock Total);
    // For the smoke test: called when the window is on screen.
    Action<Dialog, PickParts>? pickingHeight;
    // The first of two marks while the floor below it is still to be clicked, and what was ticked until then.
    PickedPlace? upperMark;
    HashSet<Guid> pickTicks = [];

    // Click a height printed on the drawing and use it. The rules and what they say are in Engine/ClickedHeight.cs.
    void PickHeight(object sender, RoutedEventArgs e)
    {
        if (drawing == null) { Status.Text = "Import a drawing first."; return; }
        // The list shows the measurements of one page, so the one selected now is remembered while the user turns to a section.
        upperMark = null; pickTicks = SelectedTrace is { } t ? [t.Id] : [];
        Begin(Mode.Height);
    }

    async Task PickHeightAt(Pt at)
    {
        if (drawing is not { } pdf) return;
        PickedPlace? place = null; PagePart? picture = null;
        // Text recognition of a page without text can take a while.
        using var stop = new CancellationTokenSource();
        void Stop(object s, KeyEventArgs key) { if (key.Key == Key.Escape) stop.Cancel(); }
        PreviewKeyDown += Stop;
        try
        {
            await Run("Reading the clicked place • Esc cancels", async () =>
            {
                try
                {
                    var read = await ClickReader.At(pdf, page, at, RecognizePart, stop.Token);
                    var (width, height) = read.View(PictureWidth / PictureHeight);
                    picture = await pdf.Part(page, at, width, height, (int)(2 * PictureWidth));
                    place = new(page, at, read);
                    Status.Text = "";
                }
                catch (OperationCanceledException) { /* Esc is no mistake, so no message box. */ }
            });
        }
        finally { PreviewKeyDown -= Stop; }
        // Esc ends Pick height here as it does before the click.
        if (stop.IsCancellationRequested) { ClearDraft(); Status.Text = "No height was changed."; return; }
        if (place == null || picture == null) return;
        // A mark on another page is not the floor below: that click starts again.
        if (upperMark?.Page != place.Page) upperMark = null;
        Guard(() => ShowPicked(place, picture));
    }

    const double PictureWidth = 480, PictureHeight = 200;
    void ShowPicked(PickedPlace place, PagePart picture)
    {
        PickedPlace[] places = upperMark is { } upper ? [upper, place] : [place];
        var read = places.Length == 1 ? place.Print : ClickedHeight.Difference(places[0].Print, place.Print);
        var d = new Dialog(this, "Pick height", "Save height", 900, enter: false);
        static TextBlock Wrapped(string text, bool bold = false) => new() { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };

        // The clicked place on the left. What was read and the height on the right.
        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new(PictureWidth + 16) }); top.ColumnDefinitions.Add(new ColumnDefinition());
        top.Children.Add(PickPicture(place, picture));
        var side = new StackPanel(); Grid.SetColumn(side, 1); top.Children.Add(side);
        if (read.Text != "") side.Children.Add(Wrapped($"{(places.Length == 1 ? "Printed there" : "The two marks")}: {(read.Text.Length > 90 ? read.Text[..90] + "…" : read.Text)}", true));
        var said = Wrapped(read.Said); said.Margin = new(0, 3, 0, 3); side.Children.Add(said);
        var choices = new WrapPanel(); side.Children.Add(choices);
        var box = new TextBox { MaxLength = 40, Width = 150, Text = read.Height == null ? "" : read.Choices[0].Entry };
        foreach (var choice in read.Buttons)
        {
            var button = new Button { Content = choice.Label };
            button.Click += (_, _) => box.Text = choice.Entry;
            choices.Children.Add(button);
        }
        var line = new WrapPanel { Margin = new(0, 4, 0, 0) };
        line.Children.Add(new TextBlock { Text = "Height", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 8, 0) }); line.Children.Add(box);
        side.Children.Add(line);
        var typed = Wrapped(""); typed.Foreground = Brushes.Firebrick; side.Children.Add(typed);
        var floor = new Button { Content = "Click the mark of the floor below", HorizontalAlignment = HorizontalAlignment.Left, Visibility = places[0].Print.CanSubtract ? Visibility.Visible : Visibility.Collapsed };
        side.Children.Add(floor);
        d.Add(top);
        d.Note("The app does not know what the number measures. Use it only if it is the height of the wall or ceiling. Write heights like 9, 9' 6\", 114\" or 2700 mm.");

        // Which measurements are listed. A hidden one keeps its tick, so the ticks are counted below.
        var filter = new WrapPanel();
        var pages = current.Traces.Select(t => t.Page).Distinct().Order().ToArray();
        var pageBox = new ComboBox { ItemsSource = pages.Select(p => $"Page {p}").Prepend("All pages").ToArray(), SelectedIndex = 0, MinWidth = 120 };
        var kindBox = new ComboBox { ItemsSource = new[] { "Walls and ceilings", "Walls", "Ceilings" }, SelectedIndex = 0, MinWidth = 160 };
        var all = new Button { Content = "Tick all shown" }; var none = new Button { Content = "Untick all" };
        foreach (UIElement item in new UIElement[] { pageBox, kindBox, all, none }) filter.Children.Add(item);
        d.Add(filter);
        var locks = new CheckBox { Content = "I checked this height against the drawing. Lock it.", Margin = new(0, 5, 0, 3) };
        var total = Wrapped("", true); total.MinHeight = 57;
        bool filling = false;
        var list = new StackPanel(); List<PickLine> lines = [];
        foreach (var row in HeightPick.Rows(current, null))
        {
            var grid = new Grid { Margin = new(0, 1, 0, 1) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new(310) }); grid.ColumnDefinitions.Add(new ColumnDefinition());
            var tick = new CheckBox { Content = Wrapped($"Page {row.Page} • {row.Name} • {row.Kind}"), IsChecked = row.Why == null && pickTicks.Contains(row.Trace), Tag = grid };
            var present = Wrapped(""); Grid.SetColumn(present, 1);
            grid.Children.Add(tick); grid.Children.Add(present);
            tick.Checked += (_, _) => Update(); tick.Unchecked += (_, _) => Update();
            list.Children.Add(grid); lines.Add(new(row, tick, present));
        }
        if (lines.Count == 0) list.Children.Add(Wrapped("Trace a wall or ceiling first. Then this height can be used for it."));
        d.Add(new ScrollViewer { Content = list, Height = Math.Clamp(28 * lines.Count, 60, Math.Max(100, d.MaxHeight - 570)), VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        d.Add(locks); d.Add(total);

        HashSet<Guid> Ticked() => [.. lines.Where(l => l.Tick.IsChecked == true).Select(l => l.Row.Trace)];
        PickPlan Outcome(decimal feet) => HeightPick.Plan(current, places, read, feet, Ticked(), locks.IsChecked == true);
        void Update()
        {
            if (filling) return;
            try
            {
                decimal? feet = null; typed.Text = "";
                if (box.Text.Trim() != "")
                    try { feet = HeightPick.Read(box.Text); typed.Text = HeightPick.Unusual(feet.Value); }
                    catch (ArgumentException ex) { typed.Text = ex.Message; }
                var rows = HeightPick.Rows(current, feet).ToDictionary(r => r.Trace);
                foreach (var l in lines)
                {
                    var row = rows[l.Row.Trace];
                    l.Tick.IsEnabled = row.Why == null || l.Tick.IsChecked == true;
                    l.Present.Text = row.Present + (row.Why == null ? "" : $" • cannot take this height: {row.Why}");
                    l.Present.Foreground = row.Why == null ? d.Foreground : (Brush)FindResource("Grey");
                }
                total.Text = feet is not decimal height ? read.Buttons.Count == 0 ? "Type the height." : "Type the height, or choose one that was read."
                    : Outcome(height) is var plan && plan.Changed.Length == 0 ? "No measurement is ticked that can take this height.\n" + plan.Totals()
                    : $"Ticked: {plan.Count}.\n" + plan.Totals();
            }
            catch (Exception ex) { total.Text = ex.Message; }
        }
        void Filter()
        {
            foreach (var l in lines)
                ((Grid)l.Tick.Tag).Visibility = (pageBox.SelectedIndex <= 0 || pages[pageBox.SelectedIndex - 1] == l.Row.Page) && (kindBox.SelectedIndex <= 0 || l.Row.Ceiling == (kindBox.SelectedIndex == 2)) ? Visibility.Visible : Visibility.Collapsed;
        }
        void Tick(bool on)
        {
            filling = true;
            foreach (var l in lines) if (!on) l.Tick.IsChecked = false; else if (l.Tick.IsEnabled && ((Grid)l.Tick.Tag).Visibility == Visibility.Visible) l.Tick.IsChecked = true;
            filling = false; Update();
        }
        pageBox.SelectionChanged += (_, _) => Filter(); kindBox.SelectionChanged += (_, _) => Filter();
        all.Click += (_, _) => Tick(true); none.Click += (_, _) => Tick(false);
        locks.Checked += (_, _) => Update(); locks.Unchecked += (_, _) => Update();
        box.TextChanged += (_, _) => Update();
        bool next = false;
        floor.Click += (_, _) => { next = true; d.Close(); };
        Update();
        d.Loaded += (_, _) => { box.Focus(); lines.FirstOrDefault(l => l.Tick.IsChecked == true)?.Tick.BringIntoView(); };
        if (pickingHeight != null) d.ContentRendered += (_, _) => pickingHeight(d, new(box, said, choices, floor, lines, pageBox, kindBox, all, locks, total));
        bool saved = d.Run(() =>
        {
            var plan = Outcome(HeightPick.Read(box.Text));
            Commit(plan.Save(), SelectedTrace?.Id);
            Status.Text = plan.Done();
        });
        if (next)
        {
            // The same mode goes on with the second mark. The first one and the ticks are kept.
            upperMark = places[0]; pickTicks = Ticked();
            Tools();
            return;
        }
        upperMark = null;
        ClearDraft();
        if (saved) return;
        Status.Text = "No height was changed.";
    }

    // The enlarged place with a frame around the print that was read, or a ring at the click when nothing was.
    FrameworkElement PickPicture(PickedPlace place, PagePart picture)
    {
        var image = BitmapSource.Create(picture.Width, picture.Height, 96, 96, PixelFormats.Bgra32, null, picture.Pixels, 4 * picture.Width);
        image.Freeze();
        // At the edge of the sheet the picture is smaller. It is never drawn wider or higher than its place.
        double k = Math.Min(PictureWidth / picture.Width, PictureHeight / picture.Height), unit = k * picture.Scale;
        var canvas = new Canvas { Width = k * picture.Width, Height = k * picture.Height, Background = Brushes.White, ClipToBounds = true };
        var shown = new Image { Source = image, Width = canvas.Width, Height = canvas.Height, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(shown, BitmapScalingMode.HighQuality);
        canvas.Children.Add(shown);
        var piece = place.Print.Piece;
        double w = piece == null ? 24 : piece.W * unit + 10, h = piece == null ? 24 : piece.H * unit + 10;
        var at = piece?.At ?? place.At;
        System.Windows.Shapes.Shape mark = piece == null ? new System.Windows.Shapes.Ellipse() : new System.Windows.Shapes.Rectangle();
        (mark.Width, mark.Height, mark.Stroke, mark.StrokeThickness) = (w, h, Brushes.Magenta, 2);
        Canvas.SetLeft(mark, (at.X - picture.Left) * unit - w / 2); Canvas.SetTop(mark, (at.Y - picture.Top) * unit - h / 2);
        canvas.Children.Add(mark);
        return new Border { Child = canvas, BorderBrush = (Brush)FindResource("Grey"), BorderThickness = new(1), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    }
}
