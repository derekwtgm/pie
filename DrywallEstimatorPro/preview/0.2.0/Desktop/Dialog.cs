using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Drywall;

sealed class Dialog : Window
{
    readonly StackPanel fields = new();
    readonly TextBlock error = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Margin = new(4) };
    readonly Button confirm;
    readonly ScrollViewer scroll;
    // Without enter, the main button must be pressed itself: Enter after a typed value does not end the window.
    public Dialog(Window owner, string title, string label = "Save", int width = 480, bool cancel = true, bool enter = true)
    {
        Title = title; Owner = owner; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Width = width; MaxHeight = Math.Min(SystemParameters.WorkArea.Height - 30, 850);
        SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        FontSize = 14; Foreground = (Brush)FindResource("Navy");
        var pane = new DockPanel { Margin = new(22, 16, 22, 18) };
        Content = pane;
        var header = new TextBlock { Text = title, FontSize = 21, FontWeight = FontWeights.SemiBold, Margin = new(0, 0, 0, 12) };
        DockPanel.SetDock(header, Dock.Top); pane.Children.Add(header);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 10, 0, 0) };
        DockPanel.SetDock(buttons, Dock.Bottom); pane.Children.Add(buttons);
        if (cancel) buttons.Children.Add(new Button { Content = "Cancel", IsCancel = true });
        confirm = new() { Content = label, IsDefault = enter, IsCancel = !cancel, Style = (Style)FindResource("Primary") };
        buttons.Children.Add(confirm);
        DockPanel.SetDock(error, Dock.Bottom); pane.Children.Add(error);
        scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = fields };
        pane.Children.Add(scroll);
        fields.Margin = new(1, 0, 10, 0);
        // A message about the last attempt is no longer true once something is typed or ticked.
        fields.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => error.Text = ""));
        fields.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler((_, _) => error.Text = ""));
    }
    public void Add(UIElement item) => fields.Children.Add(item);
    public TextBlock Note(string label)
    {
        var text = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new(0, 4, 0, 4), Foreground = (Brush)FindResource("Grey") };
        Add(text); return text;
    }
    public TextBox Field(string label, object? value = null, int max = 90)
    {
        Note(label);
        var box = new TextBox { Text = value?.ToString() ?? "", MaxLength = max };
        Add(box); return box;
    }
    public ComboBox Choice(string label, int selected, params string[] options)
    {
        Note(label);
        var box = new ComboBox { ItemsSource = options, SelectedIndex = selected }; Add(box); return box;
    }
    public bool Run(Action save)
    {
        confirm.Click += (_, _) =>
        {
            try { save(); DialogResult = true; }
            catch (Exception ex) { error.Text = ex.Message; }
        };
        return ShowDialog() == true;
    }
    // For the smoke test: whether an item is fully on screen before any scrolling.
    internal bool Shows(FrameworkElement item) => item.TranslatePoint(new Point(0, item.ActualHeight), scroll).Y <= scroll.ViewportHeight;
    // For the smoke test: press the main button and read the message it leaves.
    internal string Press() { confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); return error.Text; }
    // For the smoke test: the message on screen now.
    internal string Message => error.Text;
    public static decimal Number(TextBox box)
    {
        Rules.Require(decimal.TryParse(box.Text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n),
            "Enter a non-negative number using a decimal point. Use decimal feet for dimensions.");
        return n;
    }
    public static decimal? Optional(TextBox box) => string.IsNullOrWhiteSpace(box.Text) ? null : Number(box);
    public static int Integer(TextBox box)
    {
        Rules.Require(int.TryParse(box.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var n), "Enter a whole number.");
        return n;
    }
}
