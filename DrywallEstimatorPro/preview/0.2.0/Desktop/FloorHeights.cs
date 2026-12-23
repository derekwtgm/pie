using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Drywall;

public partial class Main
{
    // The two boxes of one page and the text under its name.
    sealed record FloorBoxes(int Page, TextBox Wall, TextBox Ceiling, TextBlock Result);
    // For the smoke test: called when the window is on screen, with its rows, the replace tick and the whole-job text.
    Action<Dialog, List<FloorBoxes>, CheckBox, TextBlock>? enteringHeights;

    // One wall height and one ceiling height for each page. The rules and what they say are in Engine/FloorHeights.cs.
    void EnterFloorHeights(object sender, RoutedEventArgs args) => Guard(() =>
    {
        if (!Discard()) return;
        if (current.Traces.Length == 0) { Status.Text = "Trace walls and ceilings first."; return; }
        var d = new Dialog(this, "Floor heights", "Apply heights", 900);
        d.Note("Type each page's heights once. A blank box changes nothing. Write them like 9, 9' 6\", 114\" or 2700 mm.");
        d.Note("Some measurements never change here, such as locked heights, sloped ceilings, vaults and bulkheads. The lines under each page say which and why. Change them one at a time in Heights.");
        // The heading and the rows have the same fixed widths, so a scroll bar never moves a box away from its heading.
        static Grid Line(UIElement text, UIElement wall, UIElement ceiling)
        {
            var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
            foreach (int width in new[] { 550, 125, 125 }) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new(width) });
            Grid.SetColumn(wall, 1); Grid.SetColumn(ceiling, 2);
            grid.Children.Add(text); grid.Children.Add(wall); grid.Children.Add(ceiling);
            return grid;
        }
        static TextBlock Bold(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        d.Add(Line(Bold("Drawing page"), Bold("Wall height"), Bold("Ceiling height")));
        var replace = new CheckBox { Content = "Also replace heights that were entered, read or checked earlier", Margin = new(0, 6, 0, 3) };
        var locks = new CheckBox { Content = "I checked these heights against the drawings. Lock them.", Margin = new(0, 3, 0, 3) };
        var total = Bold(""); total.Margin = new(0, 4, 0, 4); total.MinHeight = 38;
        List<FloorBoxes> rows = [];
        static FloorEntry Typed(FloorBoxes r) => FloorHeights.Read(r.Page, r.Wall.Text, r.Ceiling.Text);
        FloorPlan Outcome(IEnumerable<FloorEntry> entries) => FloorHeights.Plan(current, entries, replace.IsChecked == true, locks.IsChecked == true);
        void Update()
        {
            try
            {
                Dictionary<int, string> wrong = [];
                List<FloorEntry> good = [];
                foreach (var r in rows)
                    try { good.Add(Typed(r)); }
                    catch (ArgumentException ex) { wrong[r.Page] = ex.Message; }
                var plan = Outcome(good);
                foreach (var r in rows)
                {
                    r.Result.Text = wrong.GetValueOrDefault(r.Page) ?? plan.Text(r.Page);
                    r.Result.Foreground = wrong.ContainsKey(r.Page) ? Brushes.Firebrick : (Brush)FindResource("Teal");
                    r.Result.Visibility = r.Result.Text == "" ? Visibility.Collapsed : Visibility.Visible;
                }
                total.Text = wrong.Count == 0 ? plan.Totals() : "Correct the height shown in red. Nothing can be saved before that.";
            }
            catch (Exception ex) { total.Text = ex.Message; }
        }
        var list = new StackPanel();
        foreach (var row in FloorHeights.Rows(current, p => heightLevels.GetValueOrDefault(p)))
        {
            var result = new TextBlock { TextWrapping = TextWrapping.Wrap };
            var text = new StackPanel { Margin = new(0, 3, 14, 8) };
            text.Children.Add(Bold(row.Title));
            text.Children.Add(new TextBlock { Text = row.Counts, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource("Grey") });
            text.Children.Add(result);
            TextBox Box(FloorCount count)
            {
                var box = new TextBox { MaxLength = 40, Margin = new(0, 3, 12, 6), VerticalAlignment = VerticalAlignment.Top, IsEnabled = count.All > 0 };
                // The lines that appear under the page name must not stay hidden below the edge of the list.
                box.TextChanged += (_, _) => { Update(); text.BringIntoView(); };
                // Enter goes to the next box. Otherwise it would press Apply after the first height.
                box.PreviewKeyDown += (_, e) =>
                {
                    if (e.Key != Key.Enter) return;
                    e.Handled = true; box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                };
                return box;
            }
            var boxes = new FloorBoxes(row.Page, Box(row.Walls), Box(row.Ceilings), result);
            rows.Add(boxes);
            list.Children.Add(Line(text, boxes.Wall, boxes.Ceiling));
        }
        // The rows have a fixed height with room for the lines that appear while typing. A window that grew then would
        // push its buttons off a 768-pixel screen. With many pages the rows scroll and the ticks and the estimate stay in sight.
        d.Add(new ScrollViewer { Content = list, Height = Math.Clamp(60 + 110 * rows.Count, 150, Math.Max(150, d.MaxHeight - 435)), VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        d.Add(replace); d.Add(locks); d.Add(total);
        // Shown last, to compare with the drawings. A height found by the program never fills a box.
        var found = heightNotes == null ? [] : FloorHeights.Found(Corrections.Apply(heightNotes, current.Corrections).Notes);
        d.Note(heightNotes == null ? "To compare with the drawings, use Auto heights first. The heights it finds are then listed here."
            : found.Length == 0 ? "Auto heights found no clear wall, ceiling or floor-to-floor height between 3 and 60 ft on these drawings."
            : "Heights that Auto heights found on these drawings. For reference only: they are not filled in for you.");
        if (found.Length > 0)
            d.Add(new ScrollViewer { Content = new TextBlock { Text = string.Join("\n", found), TextWrapping = TextWrapping.Wrap, FontSize = 13 }, MaxHeight = 110, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        foreach (var tick in new[] { replace, locks }) { tick.Checked += (_, _) => Update(); tick.Unchecked += (_, _) => Update(); }
        Update();
        d.Loaded += (_, _) => rows.SelectMany(r => new[] { r.Wall, r.Ceiling }).FirstOrDefault(b => b.IsEnabled)?.Focus();
        if (enteringHeights != null) d.ContentRendered += (_, _) => enteringHeights(d, rows, replace, total);
        d.Run(() =>
        {
            var plan = Outcome(rows.Select(Typed));
            Commit(plan.Save(), SelectedTrace?.Id);
            Status.Text = plan.Done();
        });
    });
}
