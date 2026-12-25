// Not part of the app. MouseTrial.ps1 adds this file to a copy of the source: the frame window, the scan review and Pick height used with a real mouse pointer and real keys.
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
    async Task<bool> MouseTrial()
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
        FrameTrial(lines);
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
        await PickTrial(lines);
        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "mouse-trial.txt"), lines);
        var bad = lines.Where(l => l.StartsWith("BAD")).ToArray();
        Rules.Require(bad.Length == 0, $"{bad.Length} of {lines.Count} steps, first: {bad.FirstOrDefault()?.Replace('\t', ' ')}");
        return true;
    }

    // A frame dragged around the plan of page 1, a click that is no drag, a drag beyond the edge of the page, and the buttons, all with the real mouse.
    void FrameTrial(List<string> lines)
    {
        void Report(bool ok, string what, string detail) => lines.Add((ok ? "OK" : "BAD") + "\t" + what + "\t" + detail);
        bool ended = false;
        framingScan = async w =>
        {
            try
            {
                var d = w.Dialog;
                (d.Left, d.Top, d.Topmost) = (5, 5, true); d.Activate();
                for (int i = 0; i < 200 && w.Shown() != 1; i++) await Task.Delay(100);
                d.UpdateLayout(); await Task.Delay(400);
                async Task To(Visual on, double x, double y) { var at = on.PointToScreen(new(x, y)); SetCursorPos((int)Math.Round(at.X), (int)Math.Round(at.Y)); mouse_event(1, 0, 0, 0, UIntPtr.Zero); await Task.Delay(60); }
                async Task Pull(double left, double top, double right, double bottom)
                {
                    await To(w.Sheet, left, top); mouse_event(2, 0, 0, 0, UIntPtr.Zero); await Task.Delay(90);
                    for (int i = 1; i <= 8; i++) await To(w.Sheet, left + (right - left) * i / 8, top + (bottom - top) * i / 8);
                    mouse_event(4, 0, 0, 0, UIntPtr.Zero); await Task.Delay(140);
                }
                async Task Push(FrameworkElement button) { await To(button, button.ActualWidth / 2, button.ActualHeight / 2); mouse_event(2, 0, 0, 0, UIntPtr.Zero); await Task.Delay(90); mouse_event(4, 0, 0, 0, UIntPtr.Zero); await Task.Delay(200); }
                ScanFrame[] Now() => framed.Of(drawing!, 1);
                string Said() => string.Join(" ", Now().Select(f => $"{f.Left:N0},{f.Top:N0},{f.Right:N0},{f.Bottom:N0}"));
                bool Near(ScanFrame f, double left, double top, double right, double bottom) => new[] { f.Left - left, f.Top - top, f.Right - right, f.Bottom - bottom }.All(x => Math.Abs(x) <= 3);
                await Pull(200, 150, 780, 620);
                Report(Now() is [var first] && Near(first, 200, 150, 780, 620), "frame: a drag draws it where the mouse went", $"[{Said()}], page shown {w.Sheet.TransformToAncestor(d).TransformBounds(new(0, 0, w.Sheet.Width, w.Sheet.Height))}");
                await Pull(400, 400, 400, 400);
                Report(Now().Length == 1, "frame: a click without a drag is none", $"[{Said()}]");
                await Pull(850, 300, 1060, 420);
                Report(Now() is [_, var second] && Near(second, 850, 300, 1000, 420), "frame: a drag beyond the page ends at its edge", $"[{Said()}]");
                d.UpdateLayout();
                if (w.Rows.Children.Count == 2) await Push(((Panel)w.Rows.Children[0]).Children.OfType<Button>().Single());
                Report(Now() is [var left] && Near(left, 850, 300, 1000, 420), "frame: Take away takes that frame", $"[{Said()}]");
                await Push(w.Whole);
                Report(Now().Length == 0, "frame: Whole page takes all away", $"[{Said()}]");
            }
            catch (Exception ex) { lines.Add("BAD\tframe: stopped\t" + ex.GetType().Name + " " + ex.Message); }
            finally { ended = true; mouse_event(4, 0, 0, 0, UIntPtr.Zero); if (w.Dialog.IsVisible) w.Dialog.Close(); }
        };
        try { FramePlans(drawing!, [1]); }
        finally { framingScan = null; }
        if (!ended) lines.Add("BAD\tframe: its window closed before the steps had ended\t");
    }

    // Pick height from its button to the saved height: the next page, a click on a printed height, a tick, Save height, and Esc, all with the real mouse and keys.
    async Task PickTrial(List<string> lines)
    {
        void Report(bool ok, string what, string detail) => lines.Add((ok ? "OK" : "BAD") + "\t" + what + "\t" + detail);
        static async Task Click(Visual on, double x, double y)
        {
            var at = on.PointToScreen(new(x, y));
            SetCursorPos((int)Math.Round(at.X), (int)Math.Round(at.Y)); mouse_event(1, 0, 0, 0, UIntPtr.Zero); await Task.Delay(90);
            mouse_event(2, 0, 0, 0, UIntPtr.Zero); await Task.Delay(90); mouse_event(4, 0, 0, 0, UIntPtr.Zero); await Task.Delay(200);
        }
        static Task Push(FrameworkElement item, double right = 0) => Click(item, right > 0 ? right : item.ActualWidth / 2, item.ActualHeight / 2);
        static async Task<bool> Until(Func<bool> done) { for (int i = 0; i < 300 && !done(); i++) await Task.Delay(100); return done(); }
        static IEnumerable<Button> Buttons(DependencyObject parent) => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent)).Select(i => VisualTreeHelper.GetChild(parent, i))
            .SelectMany(child => child is Button found ? [found] : Buttons(child));
        try
        {
            await LoadProject(Documents.Sample(true), s => { using var f = App.SampleStream(); f.CopyTo(s); });
            Topmost = true; Activate(); UpdateLayout(); await Task.Delay(500);
            var wall = current.Traces.Single(t => !t.Ceiling);
            await Push(PickHeightButton);
            Report(mode == Mode.Height, "pick: the button starts it", Hint.Text);
            await Push(Navigation.Children.OfType<Button>().Single(b => b.ToolTip as string == "Next page"));
            bool turned = await Until(() => page == 2 && mode == Mode.Height);
            await Task.Delay(300); UpdateLayout();
            Report(turned, "pick: it goes on after the next page", $"page {page}, {Hint.Text}");
            bool opened = false, closed = false;
            pickingHeight = async (d, w) =>
            {
                opened = true;
                try
                {
                    (d.Left, d.Top, d.Topmost) = (5, 5, true); d.Activate(); d.UpdateLayout(); await Task.Delay(400);
                    Report(w.Box.Text == "12'-0\"", "pick: a click on the printed 12 ft reads it", $"[{w.Box.Text}] {w.Said.Text}");
                    var tick = w.Lines.Single(l => l.Row.Trace == wall.Id).Tick; bool before = tick.IsChecked == true;
                    await Push(tick, 8); bool changed = tick.IsChecked == true != before;
                    if (before) await Push(tick, 8);
                    Report(changed && tick.IsChecked == true, "pick: a click ticks the wall", $"ticked before {before}, now {tick.IsChecked}");
                    await Push(Buttons(d).Single(b => b.Content as string == "Save height"));
                }
                catch (Exception ex) { lines.Add("BAD\tpick: stopped in its window\t" + ex.GetType().Name + " " + ex.Message); }
                finally { closed = true; mouse_event(4, 0, 0, 0, UIntPtr.Zero); if (d.IsVisible) d.Close(); }
            };
            // "12 ft" of the practice drawing, in page units.
            await Click(Sheet, 490 * zoom, 130 * zoom);
            await Until(() => closed); await Until(() => mode == Mode.Pan);
            var saved = store.Load(current.Id).Traces.Single(t => t.Id == wall.Id);
            Report(opened && saved.Height == 12 && saved.HeightSource?.StartsWith("Manual • picked on page 2", StringComparison.Ordinal) == true, "pick: Save height saves it", $"window opened {opened}, {saved.Height} ft, {saved.HeightSource}, {Status.Text}");
            opened = false; pickingHeight = (d, _) => { opened = true; d.Close(); };
            await Click(Sheet, 490 * zoom, 130 * zoom); await Task.Delay(1500);
            Report(!opened && mode == Mode.Pan, "pick: after saving, a click on the plan opens nothing", $"window opened {opened}, {mode}");
            await Push(PickHeightButton); bool on = mode == Mode.Height;
            keybd_event(0x1B, 0, 0, UIntPtr.Zero); await Task.Delay(40); keybd_event(0x1B, 0, 2, UIntPtr.Zero); await Task.Delay(250);
            Report(on && mode == Mode.Pan, "pick: Esc ends it", $"started {on}, now {mode}");
        }
        catch (Exception ex) { lines.Add("BAD\tpick: stopped\t" + ex.GetType().Name + " " + ex.Message); }
        finally { pickingHeight = null; Topmost = false; mouse_event(4, 0, 0, 0, UIntPtr.Zero); }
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

        void Shown(Candidate room, string after, string row) => Report(list.SelectedIndex == room.Number - 1 && detail.Text.StartsWith($"Area {room.Number} "), after + " shows the room", $"{row}: shown {list.SelectedIndex + 1}");
        // One click, a double click and two clicks on the tick or the red line of a room, with the row numbered first at the top of the list.
        async Task Ticks(Candidate room, CheckBox box, string name, string want, string row, int first)
        {
            await Reset(first);
            if (!await Point(box)) return;
            double place = Place();
            await Click();
            Report(State() == want, $"{name}: a click sets it", $"{row}: ticked [{State()}]");
            Report(Place() == place, $"{name}: the list stays", $"{row}: {(Place() == place ? "stayed" : "MOVED")}");
            Shown(room, $"{name}: a click", row);
            await Reset(first); await Point(box);
            await Twice(box, $"{name}: a double click sets it and takes it back", row, async () => { Press(); await Task.Delay(60); Lift(); await Task.Delay(60); Press(); await Task.Delay(60); Lift(); await Task.Delay(250); });
            await Reset(first); await Point(box);
            await Twice(box, $"{name}: two clicks set it and take it back", row, async () => { await Click(); await Click(); });
        }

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
                await Ticks(room, room.Include, "tick", $"{room.Number}", row, first);
                if (room.Checked != null) await Ticks(room, room.Checked, "red line", $"red{room.Number}", row, first);
                await Reset(first);
                if (await Point(((Panel)room.Include.Parent).Children.OfType<Button>().Single(), 20))
                {
                    await Click(); await Task.Delay(150);
                    var opened = d.OwnedWindows.OfType<Window>().ToArray();
                    Report(opened.Length == 1, "Gaps: a click opens the window", $"{row}: {opened.Length} opened");
                    Shown(room, "Gaps: a click", row);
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
                    Shown(room, "board: a click", row);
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
                    Shown(room, "height: a click", row);
                    await Key(0x0D);
                    Report(d.IsVisible, "height: Enter does not end the page", $"{row}: window {(d.IsVisible ? "still open" : "CLOSED")}");
                    if (!d.IsVisible) return;
                    room.Height.Text = before;
                }
            }
        }
        // The red line in a row that is cut off just below it. How high a row is depends on its texts, so the list is made as high as that needs.
        double high = list.Height;
        foreach (var room in rooms.Where(r => r.Checked != null))
        {
            int first = room.Number - 2;
            list.Height = high; await Reset(first);
            list.Height = Math.Round(room.Checked!.TranslatePoint(new(0, 16), view).Y + list.ActualHeight - view.ActualHeight);
            list.BringIntoView(); await Reset(first);
            var whole = Row(room); var seen = Seen(whole);
            if (seen.IsEmpty || seen.Height >= whole.ActualHeight - 1) { Report(false, "red line: its row is cut off below it", $"row {room.Number}, list {list.ActualHeight:N0} high"); continue; }
            await Ticks(room, room.Checked, "red line", $"red{room.Number}", $"list {list.ActualHeight:N0} high, row {room.Number} cut off, {seen.Height:N0} of {whole.ActualHeight:N0}", first);
        }
        list.Height = high; list.BringIntoView();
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
