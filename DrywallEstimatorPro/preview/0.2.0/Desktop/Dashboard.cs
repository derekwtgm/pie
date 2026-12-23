using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Drywall;

// Review dashboard (0.2.3.3 §13): counts by review state, filters, the evidence behind each
// measurement, and what a corrected height would do to the estimate before anything is saved.
public partial class Main
{
    void Dashboard(object sender, RoutedEventArgs e) => Guard(() => ShowDashboard());

    // Project › Building › Floor › Suite › Room › Wall › Face › Layer / Opening, and Room › Ceiling › Plane (§10).
    internal Window ShowHierarchy()
    {
        var root = Hierarchy.Build(current);
        var window = new Window { Owner = this, Title = "Project hierarchy • " + current.Name, Width = 720, Height = 700, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var dock = new DockPanel { Margin = new(10) };
        var info = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new(0, 6, 0, 0), Foreground = Brushes.DimGray,
            Text = "One building per project and one floor per drawing page; a suite is shown when the room name carries one. Ids are built from saved values and stay the same between sessions." };
        DockPanel.SetDock(info, Dock.Bottom); dock.Children.Add(info);
        var go = new Button { Content = "Show selected measurement on the drawing", Margin = new(0, 6, 0, 0), Padding = new(6, 2, 6, 2) };
        DockPanel.SetDock(go, Dock.Bottom); dock.Children.Add(go);
        var view = new TreeView();
        TreeViewItem Item(Node n) { var i = new TreeViewItem { Header = n.ToString(), Tag = n, IsExpanded = n.Kind is not (Hierarchy.Wall or Hierarchy.Face or Hierarchy.Plane), ToolTip = n.Id }; foreach (var c in n.Children) i.Items.Add(Item(c)); return i; }
        view.Items.Add(Item(root));
        dock.Children.Add(view);
        go.Click += async (_, _) =>
        {
            if (view.SelectedItem is not TreeViewItem { Tag: Node n }) return;
            var id = n.Trace ?? n.All().FirstOrDefault(x => x.Trace != null)?.Trace;
            if (id is Guid g && current.Traces.FirstOrDefault(t => t.Id == g) is { } t) { if (page != t.Page) await Navigate(t.Page); if (page == t.Page) { Refresh(t.Id); Draw(); Activate(); } }
        };
        window.Content = dock;
        window.Show();
        return window;
    }

    internal Window ShowDashboard()
    {
        var window = new Window { Owner = this, Title = "Review dashboard • " + current.Name, Width = 1100, Height = 760, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var root = new DockPanel { Margin = new(10) };
        window.Content = root;
        var head = new StackPanel(); DockPanel.SetDock(head, Dock.Top); root.Children.Add(head);
        var prof = current.Profile;
        head.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray,
            Text = $"Level 4 rate {prof.FinishRate:C2}/sq ft • {prof.Crew}-person crew at {prof.Low:N0}–{prof.High:N0} sq ft/week (change them under Board & pricing). Computed on this computer from the saved project; nothing is uploaded." });
        var counts = new WrapPanel { Margin = new(0, 6, 0, 6) }; head.Children.Add(counts);
        var filters = new WrapPanel(); head.Children.Add(filters);
        var state = new ComboBox { Width = 170, Margin = new(0, 0, 6, 0) };
        var pageBox = new ComboBox { Width = 90, Margin = new(0, 0, 6, 0) };
        var surface = new ComboBox { Width = 200, Margin = new(0, 0, 6, 0) };
        var text = new TextBox { Width = 150, Margin = new(0, 0, 6, 0), ToolTip = "Search room, source or state" };
        var open = new CheckBox { Content = "Open items only", VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in new FrameworkElement[] { new TextBlock { Text = "State ", VerticalAlignment = VerticalAlignment.Center }, state, new TextBlock { Text = "Page ", VerticalAlignment = VerticalAlignment.Center }, pageBox,
            new TextBlock { Text = "Surface ", VerticalAlignment = VerticalAlignment.Center }, surface, new TextBlock { Text = "Search ", VerticalAlignment = VerticalAlignment.Center }, text, open }) filters.Children.Add(c);
        var side = new StackPanel { Width = 320, Margin = new(10, 0, 0, 0) }; DockPanel.SetDock(side, Dock.Right); root.Children.Add(side);
        var list = new ListBox { FontSize = 12 }; root.Children.Add(list);
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap };
        side.Children.Add(detail);
        side.Children.Add(new TextBlock { Text = "Try a corrected height (nothing is saved):", Margin = new(0, 10, 0, 2) });
        var tryBox = new TextBox();
        side.Children.Add(tryBox);
        var effect = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new(0, 4, 0, 8), Foreground = (Brush)FindResource("Teal") };
        side.Children.Add(effect);
        Button B(string label) { var b = new Button { Content = label, Margin = new(0, 3, 0, 0), Padding = new(6, 2, 6, 2) }; side.Children.Add(b); return b; }
        var locate = B("Show on drawing");
        var edit = B("Edit height with its evidence…");
        var source = B("Go to the height's drawing note");
        var model = B("Show page in 3D");
        var tree = B("Project hierarchy…");
        tree.Click += (_, _) => ShowHierarchy();
        ReviewItem[] items = [];
        string? chosenState = null;
        void Load()
        {
            items = ReviewBoard.Items(current);
            counts.Children.Clear();
            foreach (var (s, n, area) in ReviewBoard.Counts(items).Where(c => c.Count > 0))
            {
                var b = new Button { Content = $"{s}: {n} • {area:N0} sf", Margin = new(0, 0, 6, 4), Padding = new(6, 2, 6, 2), Tag = s,
                    Background = s is HeightStatus.Conflict or HeightStatus.Ambiguous ? Brushes.MistyRose : s is HeightStatus.Confirmed or ReviewBoard.Checked ? Brushes.Honeydew : Brushes.WhiteSmoke };
                b.Click += (_, _) => { state.SelectedItem = s; };
                counts.Children.Add(b);
            }
            counts.Children.Add(new TextBlock { VerticalAlignment = VerticalAlignment.Center, Text = $"{items.Length} measurements • {items.Count(i => i.Open)} open" });
            state.ItemsSource = ReviewBoard.States.Prepend("All").ToArray(); state.SelectedItem = chosenState ?? "All";
            pageBox.ItemsSource = items.Select(i => i.Page.ToString()).Distinct().OrderBy(x => int.Parse(x)).Prepend("All").ToArray(); pageBox.SelectedIndex = 0;
            surface.ItemsSource = items.Select(i => i.Surface).Distinct().Order().Prepend("All").ToArray(); surface.SelectedIndex = 0;
            Apply();
        }
        void Apply()
        {
            chosenState = state.SelectedItem as string is { } s && s != "All" ? s : null;
            int? pg = pageBox.SelectedItem as string is { } p && p != "All" ? int.Parse(p) : null;
            string? sf = surface.SelectedItem as string is { } x && x != "All" ? x : null;
            list.ItemsSource = ReviewBoard.Filter(items, chosenState, pg, sf, text.Text, open.IsChecked == true);
            if (list.Items.Count > 0) list.SelectedIndex = 0; else { detail.Text = "No measurement matches these filters."; effect.Text = ""; }
        }
        Trace? Selected() => list.SelectedItem is ReviewItem i ? current.Traces.FirstOrDefault(t => t.Id == i.Trace) : null;
        void Preview()
        {
            if (Selected() is not { } t) return;
            try
            {
                if (string.IsNullOrWhiteSpace(tryBox.Text)) { effect.Text = "Enter a height to see its effect on area, sheets and price."; return; }
                effect.Text = "If changed: " + ReviewBoard.Preview(current, ReviewBoard.WithHeight(t, Vertical.Dimension(tryBox.Text)));
            }
            catch (Exception ex) { effect.Text = ex.Message; }
        }
        list.SelectionChanged += (_, _) =>
        {
            if (Selected() is not { } t || list.SelectedItem is not ReviewItem i) return;
            detail.Text = $"{i.Room} • {i.Surface} • page {i.Page}\n{i.Area:N2} sq ft • {(t.Ceiling ? "ceiling level" : "height")} {i.Height:0.###} ft • {i.State}\n{SourceText(t)}";
            tryBox.Text = ""; Preview();
        };
        tryBox.TextChanged += (_, _) => Preview();
        state.SelectionChanged += (_, _) => Apply(); pageBox.SelectionChanged += (_, _) => Apply(); surface.SelectionChanged += (_, _) => Apply();
        text.TextChanged += (_, _) => Apply(); open.Click += (_, _) => Apply();
        async Task Go(Trace t) { if (page != t.Page) await Navigate(t.Page); if (page == t.Page) { Refresh(t.Id); Draw(); Activate(); } }
        locate.Click += async (_, _) => { if (Selected() is { } t) await Go(t); };
        edit.Click += async (_, _) => { if (Selected() is { } t) { await Go(t); if (SelectedTrace?.Id == t.Id) { HeightReview(this, new RoutedEventArgs()); Load(); } } };
        source.Click += async (_, _) => { if (Selected() is { } t && t.Evidence().FirstOrDefault(x => x.At != null) is { } at) await ShowSource(at); else Status.Text = "No recorded drawing position for this height."; };
        model.Click += async (_, _) => { if (Selected() is { } t) { await Go(t); RoomPreview(this, new RoutedEventArgs()); } };
        Load();
        window.Show();
        return window;
    }
}
