// Not part of the app. MouseTrial.ps1 adds this file to a copy of the source: the scan review used with a real mouse pointer and real keys.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
namespace Drywall;

public partial class Main
{
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);

    // Twelve rooms on a white page. Every third one is doubtful, and the rows are of several heights, so that all kinds of rows are cut off at the edge of the list.
    bool MouseTrial()
    {
        var scale = current.Scales[page];
        double unit = scale.A.Distance(scale.B) / (double)scale.Feet;
        int tall = Math.Max(1, (int)(400 * ratio));
        var raster = new Raster(Enumerable.Repeat((byte)255, 400 * tall * 4).ToArray(), 400, tall, ratio);
        var spaces = new List<Space>(); var doubts = new List<string?>(); var notes = new List<string?>();
        for (int i = 0; i < 12; i++)
        {
            double x = (1 + i % 5 * 4) * unit, y = (1 + i / 5 * 4) * unit, side = 3 * unit;
            spaces.Add(new([new(x, y), new(x + side, y), new(x + side, y + side), new(x, y + side)], 9, [new(0, .5m, 2)]));
            doubts.Add(i % 3 != 1 ? null : i % 2 == 0 ? "a wall about 6 ft long stands inside it" : "a wall about 6 ft long stands inside it, one side has no wall on the plan for about 9 ft, and the size printed in the room is far from the size of this outline");
            notes.Add(i % 4 == 2 ? "Outline from Find room." : null);
        }
        var lines = new List<string>(); bool ended = false;
        reviewingFloor = async (d, rooms, alarm, good, picked) =>
        {
            try { await MouseSteps(d, rooms, good, picked, lines); }
            catch (Exception ex) { lines.Add("BAD\tthe trial stopped\t" + ex.GetType().Name + " " + ex.Message); }
            finally { ended = true; if (d.IsVisible) d.Close(); }
        };
        try
        {
            ReviewFloor(page, raster, spaces, Enumerable.Range(1, 12).Select(i => $"Room {i}").ToArray(), new([page], 9, 0, 0, -1, false, false), [], [], [],
                OpeningSurvey.Inspect(spaces, scale, 9, [], [], raster), [], doubts.ToArray(),
                scan: new(spaces, notes.ToArray(), doubts.ToArray(), new bool[12], []));
        }
        finally { reviewingFloor = null; }
        if (!ended) lines.Add($"BAD\tthe window closed before the trial had ended\tafter step {lines.Count}");
        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "mouse-trial.txt"), lines);
        var bad = lines.Where(l => l.StartsWith("BAD")).ToArray();
        Rules.Require(bad.Length == 0, $"{bad.Length} of {lines.Count} steps, first: {bad.FirstOrDefault()?.Replace('\t', ' ')}");
        return true;
    }

    static T? Inside<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found || (found = Inside<T>(child)!) != null) return found;
        }
        return null;
    }

    async Task MouseSteps(Dialog d, List<Candidate> rooms, Button good, TextBlock picked, List<string> lines)
    {
        void Report(bool ok, string what, string detail) => lines.Add((ok ? "OK" : "BAD") + "\t" + what + "\t" + detail);
        static FrameworkElement Row(Candidate room) { FrameworkElement at = room.Include; while (at.Parent is not ListBox) at = (FrameworkElement)at.Parent; return at; }
        (d.Left, d.Top, d.Topmost) = (5, 5, true); d.Activate();
        var list = (ListBox)Row(rooms[0]).Parent;
        list.BringIntoView(); d.UpdateLayout(); await Task.Delay(400);
        var bars = Inside<ScrollViewer>(list)!; var view = Inside<ScrollContentPresenter>(bars)!;
        var detail = ((Panel)list.Parent).Children.OfType<TextBlock>().First(t => t.Text.StartsWith("Click a row to check"));
        var outer = (ScrollViewer)((FrameworkElement)list.Parent).Parent;
        Report(d.Shows(list), "the room list is on screen", $"screen {SystemParameters.PrimaryScreenWidth} x {SystemParameters.PrimaryScreenHeight}, window {d.ActualWidth:N0} x {d.ActualHeight:N0}, list {list.ActualHeight:N0} high, {view.ActualHeight:N0} for the rows");

        static void Press() => mouse_event(2, 0, 0, 0, UIntPtr.Zero);
        static void Lift() => mouse_event(4, 0, 0, 0, UIntPtr.Zero);
        async Task Click() { Press(); await Task.Delay(90); Lift(); await Task.Delay(140); }
        async Task Key(byte key) { keybd_event(key, 0, 0, UIntPtr.Zero); await Task.Delay(40); keybd_event(key, 0, 2, UIntPtr.Zero); await Task.Delay(120); }
        // The part of a control that can be seen in the list.
        Rect Seen(FrameworkElement item) => !item.IsDescendantOf(view) ? Rect.Empty : Rect.Intersect(item.TransformToAncestor(view).TransformBounds(new(0, 0, item.ActualWidth, item.ActualHeight)), new(0, 0, view.ActualWidth, view.ActualHeight));
        async Task<bool> Point(FrameworkElement item, double right = 8)
        {
            var seen = Seen(item);
            if (seen.IsEmpty || seen.Height < 5) return false;
            var at = view.PointToScreen(new(seen.X + right, seen.Y + seen.Height / 2));
            SetCursorPos((int)at.X, (int)at.Y); mouse_event(1, 0, 0, 0, UIntPtr.Zero); await Task.Delay(90);
            return true;
        }
        async Task Reset(int first)
        {
            foreach (var room in rooms) { room.Include.IsChecked = false; if (room.Checked != null) room.Checked.IsChecked = false; }
            // Every step starts with nothing in use. Windows remembers the box that was used last, and a click on that one is never lost.
            FocusManager.SetFocusedElement(d, null); Keyboard.ClearFocus(); list.SelectedIndex = -1; bars.ScrollToVerticalOffset(first); d.UpdateLayout(); await Task.Delay(60);
        }
        string State() => string.Join(",", rooms.Where(r => r.Include.IsChecked == true).Select(r => r.Number.ToString()).Concat(rooms.Where(r => r.Checked?.IsChecked == true).Select(r => "red" + r.Number)));
        // Two clicks must set the tick once and take it back once. Nothing ticked at the end alone would also fit two lost clicks.
        async Task Twice(CheckBox box, string what, string row, Func<Task> clicks)
        {
            int on = 0, off = 0;
            void Set(object sender, RoutedEventArgs e) => on++;
            void Back(object sender, RoutedEventArgs e) => off++;
            box.Checked += Set; box.Unchecked += Back;
            await clicks();
            box.Checked -= Set; box.Unchecked -= Back;
            Report(on == 1 && off == 1 && State() == "", what, $"{row}: set {on}, taken back {off}, ticked [{State()}]");
        }
        double Place() => outer.VerticalOffset * 10000 + bars.VerticalOffset + list.TranslatePoint(new(), outer).Y / 1000;

        for (int first = 0; first < rooms.Count; first++)
        {
            await Reset(first);
            if ((int)bars.VerticalOffset != first) break;
            foreach (var room in rooms)
            {
                await Reset(first);
                var whole = Row(room); var seen = Seen(whole);
                // Whole rows once, rows cut off at the lower edge at every position of the list.
                bool cut = seen.Height < whole.ActualHeight - 1;
                if (seen.IsEmpty || seen.Height < 5 || first > 0 && !cut) continue;
                string row = $"top row {first + 1}, row {room.Number} {(cut ? $"cut off, {seen.Height:N0} of {whole.ActualHeight:N0}" : "whole")}";
                void Shown(string after) => Report(list.SelectedIndex == room.Number - 1 && detail.Text.StartsWith($"Area {room.Number} "), after + " shows the room", $"{row}: shown {list.SelectedIndex + 1}");
                foreach (var (box, name, want) in new[] { (room.Include, "tick", $"{room.Number}"), (room.Checked, "red line", $"red{room.Number}") })
                {
                    if (box == null) continue;
                    await Reset(first);
                    if (!await Point(box)) continue;
                    double place = Place();
                    await Click();
                    Report(State() == want, $"{name}: a click sets it", $"{row}: ticked [{State()}]");
                    Report(Place() == place, $"{name}: the list stays", $"{row}: {(Place() == place ? "stayed" : "MOVED")}");
                    Shown($"{name}: a click");
                    await Reset(first); await Point(box);
                    await Twice(box, $"{name}: a double click sets it and takes it back", row, async () => { Press(); await Task.Delay(60); Lift(); await Task.Delay(60); Press(); await Task.Delay(60); Lift(); await Task.Delay(250); });
                    await Reset(first); await Point(box);
                    await Twice(box, $"{name}: two clicks set it and take it back", row, async () => { await Click(); await Click(); });
                }
                await Reset(first);
                if (await Point(((Panel)room.Include.Parent).Children.OfType<Button>().Single(), 20))
                {
                    await Click(); await Task.Delay(150);
                    var opened = d.OwnedWindows.OfType<Window>().ToArray();
                    Report(opened.Length == 1, "Gaps: a click opens the window", $"{row}: {opened.Length} opened");
                    Shown("Gaps: a click");
                    foreach (var window in opened) window.Close();
                    await Task.Delay(120); d.Activate();
                }
                await Reset(first);
                if (await Point(room.Wall, 40))
                {
                    int board = room.Wall.SelectedIndex;
                    await Click(); bool open = room.Wall.IsDropDownOpen; if (open) await Key(0x1B);
                    Report(open && !room.Wall.IsDropDownOpen && d.IsVisible, "board: a click opens the list, Esc closes only the list", $"{row}: {(open ? "opened" : "did NOT open")}, window {(d.IsVisible ? "still open" : "CLOSED")}");
                    if (!d.IsVisible) return;
                    Shown("board: a click");
                    room.Wall.IsDropDownOpen = false; await Point(room.Wall, 40);
                    // Windows changes the choice only while the box has the keyboard, so without it this step proves nothing.
                    double offset = bars.VerticalOffset; bool used = room.Wall.IsKeyboardFocusWithin;
                    mouse_event(0x800, 0, 0, first < 4 ? -120 : 120, UIntPtr.Zero); await Task.Delay(200);
                    Report(used && room.Wall.SelectedIndex == board, "board: the wheel does not change it", $"{row}: board {board} became {room.Wall.SelectedIndex}, box had the keyboard: {used}");
                    Report(bars.VerticalOffset != offset, "board: the wheel scrolls the list", $"{row}: from {offset} to {bars.VerticalOffset}");
                    room.Wall.SelectedIndex = board;
                }
                await Reset(first);
                if (await Point(room.Height, 30))
                {
                    string before = room.Height.Text;
                    await Click(); await Key(0x38);
                    Report(room.Height.Text.Length == before.Length + 1 && room.Height.Text.Contains('8'), "height: click and type 8", $"{row}: \"{before}\" became \"{room.Height.Text}\"");
                    Shown("height: a click");
                    await Key(0x0D);
                    Report(d.IsVisible, "height: Enter does not end the page", $"{row}: window {(d.IsVisible ? "still open" : "CLOSED")}");
                    if (!d.IsVisible) return;
                    room.Height.Text = before;
                }
            }
        }
        // The count under the select button goes with the next tick, also with the keys, and the list stays.
        await Reset(0); good.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); d.UpdateLayout();
        string count = picked.Text; double top = Place();
        rooms[0].Include.Focus(); await Key(0x6D);
        Report(count != "" && rooms[0].Include.IsChecked == false && picked.Text == "", "key -: takes the tick back and the count away", $"\"{count}\" became \"{picked.Text}\", ticked: {rooms[0].Include.IsChecked}");
        Report(Place() == top, "key -: the list stays", Place() == top ? "stayed" : "MOVED");
        await Key(0x20);
        Report(rooms[0].Include.IsChecked == true, "space bar: sets the tick", $"ticked: {rooms[0].Include.IsChecked}");
    }
}
