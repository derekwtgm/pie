using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Drywall;

public partial class Main
{
    // Auto heights in the real window, on a drawing with a floor plan and a room finish schedule on the next sheet. Room 203 gets its ceiling
    // height from the schedule: the row starts unticked, says where the height is from, and saves it only once it is ticked. Room 201 has tile.
    async Task SmokeRoomLinks()
    {
        ClearDraft();
        Trace Lid(double x) => new(Guid.NewGuid(), 1, true, [new(x, 150), new(x + 100, 150), new(x + 100, 270), new(x, 270)], 0, 1, []);
        var women = Lid(260); var office = Lid(150);
        await LoadProject(Documents.Sample(true) with { Id = Guid.NewGuid(), Drawing = "links.pdf", Pages = 2, Traces = [women, office], Scales = new() { [1] = new(new(0, 0), new(100, 0), 10) } }, s => s.Write(LinkDrawing()));
        // Esc and the X stop the reading as Cancel does: no list opens, nothing changes and the app can be used again.
        foreach (bool key in new[] { true, false })
        {
            bool opened = false, pressed = true;
            checkingHeights = (d, _) => { opened = true; d.Close(); };
            try
            {
                AutoHeights(this, new RoutedEventArgs());
                var progress = OwnedWindows.OfType<Window>().SingleOrDefault(w => w.Title == "Reading heights");
                Rules.Require(progress != null && busy && !IsEnabled, "Auto heights does not show that it is reading.");
                if (key) pressed = Send(((StackPanel)progress!.Content).Children.OfType<Button>().Single(), System.Windows.Input.Key.Escape); else progress!.Close();
                for (int i = 0; i < 300 && (busy || !IsEnabled); i++) await Task.Delay(100);
                await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                Rules.Require(pressed && !opened && !busy && IsEnabled && !progress.IsVisible && Status.Text == "Height reading cancelled. Nothing changed.",
                    $"{(key ? "Esc" : "The X")} does not stop Auto heights: {(pressed ? opened ? "the list opened" : Status.Text : "the small window did not get the keyboard")}");
            }
            finally { checkingHeights = null; }
        }
        string failure = "The Auto heights window did not open.";
        var done = new TaskCompletionSource();
        checkingHeights = (d, rows) =>
        {
            try
            {
                var row = rows.Single(r => r.Proposal.Trace == women.Id); var tile = rows.Single(r => r.Proposal.Trace == office.Id);
                string Said((CheckBox Box, HeightProposal Proposal) r) => ((TextBlock)r.Box.Content).Text;
                if (row.Box.IsChecked != false || !row.Box.IsEnabled) { failure = "A height from another sheet must start unticked and be free to tick: " + Said(row); return; }
                if (!Said(row).Contains("Ceiling height 9'-0\" from the room finish schedule on page 2, room 203 WOMEN. Check that it is this room.")) { failure = "The row does not say where the height is from: " + Said(row); return; }
                if (tile.Box.IsEnabled || !Said(tile).Contains("acoustic or suspended ceiling 8'-8\"")) { failure = "The tile ceiling is not refused: " + Said(tile); return; }
                row.Box.IsChecked = true;
                Shot("19-heights-from-another-sheet", (FrameworkElement)d.Content);
                failure = d.Press();
            }
            catch (Exception ex) { failure = ex.Message; }
            finally { if (d.IsVisible) d.Close(); done.TrySetResult(); }
        };
        try
        {
            AutoHeights(this, new RoutedEventArgs());
            // A window that never opens must not hold the test up.
            await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(60)));
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
        finally { checkingHeights = null; }
        Rules.Require(failure == "", failure);
        var saved = store.Load(current.Id).Traces;
        Rules.Require(saved.Single(t => t.Id == women.Id) is { CeilingLevel: 9, HeightStatus: HeightStatus.Low } && saved.Single(t => t.Id == office.Id).CeilingLevel == null,
            "The height from the other sheet was not saved: " + Status.Text);
    }
    // Two pages of plain lettering: the rooms WOMEN 203 and OFFICE 201, and their lines in the schedule.
    static byte[] LinkDrawing()
    {
        (string Text, int X, int Y)[][] pages =
        [
            [("OFFICE", 190, 200), ("201", 194, 205), ("WOMEN", 295, 200), ("203", 299, 205), ("LOUNGE", 230, 330), ("204", 235, 335), ("FLOOR PLAN", 300, 480)],
            [("ROOM FINISH SCHEDULE", 170, 90), ("NO.", 100, 103), ("ROOM NAME", 120, 103), ("FLOOR", 170, 103), ("BASE", 200, 103), ("CEILING", 240, 103), ("CEILING HEIGHT", 270, 103), ("REMARKS", 310, 103),
                ("201", 100, 109), ("OFFICE", 120, 109), ("CPT", 170, 109), ("RB", 200, 109), ("ACT-1", 240, 109), ("8'-8\"", 270, 109),
                ("203", 100, 115), ("WOMEN", 120, 115), ("CT", 170, 115), ("CT", 200, 115), ("PT GWB", 240, 115), ("9'-0\"", 270, 115),
                ("204", 100, 121), ("LOUNGE", 120, 121), ("VCT", 170, 121), ("RB", 200, 121), ("PT GWB", 240, 121), ("10'-0\"", 270, 121)],
        ];
        var objects = new List<string> { "<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [4 0 R 6 0 R] /Count 2 >>", "<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>" };
        foreach (var page in pages)
        {
            string text = string.Concat(page.Select(l => $"BT /F 3 Tf {l.X} {700 - l.Y} Td ({l.Text}) Tj ET\n"));
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 1000 700] /Contents {objects.Count + 2} 0 R /Resources << /Font << /F 3 0 R >> >> >>");
            objects.Add($"<< /Length {text.Length} >>\nstream\n{text}endstream");
        }
        string pdf = "%PDF-1.4\n", places = "";
        for (int i = 0; i < objects.Count; i++) { places += $"{pdf.Length:D10} 00000 n \n"; pdf += $"{i + 1} 0 obj\n{objects[i]}\nendobj\n"; }
        return System.Text.Encoding.ASCII.GetBytes(pdf + $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n{places}trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{pdf.Length}\n%%EOF\n");
    }
}
