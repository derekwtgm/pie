using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Drywall;

public partial class Main
{
    sealed record ScanSettings(int[] Pages, decimal Height, int Wall, int Ceiling, int Wet, bool FineLines, bool Diagonals);
    sealed record Candidate(int Number, Space Room, CheckBox Include, TextBox Name, ComboBox Wall, ComboBox Ceiling,
        TextBox Height, List<Opening> Openings)
    {
        public bool Reviewed { get; set; }
        // The user's own tick for an outline that looks doubtful. Null when it does not.
        public CheckBox? Checked { get; init; }
    }

    string[] Products() => current.Catalogue.Select(b => b.Name).Prepend("Project default").Prepend("Exclude").ToArray();

    // Set by the smoke test only, to fill in the plan settings while their window is open.
    Action<Dialog, TextBox, List<(int Number, CheckBox Box)>>? configuringScan;
    ScanSettings? ConfigureBuilding(PlanIndex index)
    {
        var dialog = new Dialog(this, "Building takeoff", "Scan plans", 560, enter: false);
        dialog.Note("Drawing index • title and scale candidates only. Confirm each view and calibrate manually.");
        dialog.Add(new ListBox{Height=100,ItemsSource=index.Sheets});
        dialog.Note("Choose calibrated floor plans once per level. Exclude alternate views, roofs and reflected ceiling plans. Pages with hand traces are protected.");
        var pages = new List<(int Number, CheckBox Box)>();
        foreach (int number in current.Scales.Keys.Order())
        {
            var existing = current.Traces.Where(t => t.Page == number).ToArray();
            bool locked = existing.Any(t => t.ScannedRoom == null);
            var box = new CheckBox { Content = $"Page {number}" + (locked ? "   •   manual measurements" :
                existing.Length > 0 ? "   •   replaces previous scan and its edits" : ""),
                IsEnabled = !locked, IsChecked = !locked && existing.Length == 0 };
            pages.Add((number, box));
            dialog.Add(box);
        }
        dialog.Note($"{index.Sizes.Length} schedule entries • {index.Notes.Length} possible board or height notes. Verify the original sheets. Image-only or unsupported tables may be missed.");
        if (index.Skipped.Length>0) dialog.Note("Skipped pages " + string.Join(", ",index.Skipped));
        if (index.Sizes.Length + index.Notes.Length > 0)
            dialog.Add(new ListBox { Height=120, ItemsSource=index.Sizes.Select(s=>s.ToString()).Concat(index.Notes) });
        if(index.Specifications.Length>0)
        {
            var specs=Specification.Review(index.Specifications);
            var search=dialog.Field("Filter assembly references • check every face against source. No compliance assessment.");
            var results=new ListBox { Height=105,ItemsSource=specs };
            dialog.Add(results);
            search.TextChanged+=(_,_)=>results.ItemsSource=specs.Where(x=>x.Contains(search.Text,StringComparison.OrdinalIgnoreCase)).ToArray();
        }
        if(index.Evidence.Length>0)
        {
            dialog.Note("Height and ceiling notes across all sheets • confirm level and room. No heights are applied automatically.");
            dialog.Add(new ListBox{Height=90,ItemsSource=index.Evidence.Select(e=>$"p{e.Page} • {e.Text}")});
        }
        var fine = new CheckBox { Content="Fine lines • try for thin partitions missed on the first pass" };
        var angled = new CheckBox { Content="Look for continuous 45° walls and wide bay windows" };
        dialog.Add(fine);
        dialog.Add(angled);
        dialog.Note("A bay window up to about 9 ft wide is cut off, and walls at other angles are not followed. Trace those rooms.");
        dialog.Note("Both options can pick up hatching, symbols and sheet borders. Only select verified rooms.");
        var height = dialog.Field("Typical wall height, ft");
        var wall = dialog.Choice("Wall board", 1, Products());
        var ceiling = dialog.Choice("Flat ceiling board", 1, Products());
        var wet = dialog.Choice("Wall board for bathrooms, washrooms, ensuites, powder rooms, WCs and shower rooms, where the name can be read as text in the room", 0, current.Catalogue.Select(x => x.Name).Prepend("Same as other walls").ToArray());
        dialog.Note("One layer per exposed face. Review materials against the specifications. Adjust individual layer stacks after saving.");
        ScanSettings? settings = null;
        if (configuringScan != null) dialog.ContentRendered += (_, _) => configuringScan(dialog, height, pages);
        dialog.Run(() =>
        {
            int[] selected = pages.Where(p => p.Box.IsChecked == true).Select(p => p.Number).ToArray();
            Rules.Require(selected.Length > 0, "Calibrate and select at least one eligible page.");
            decimal feet = Feet.Parse(height.Text);
            Rules.Require(feet is > 0 and <= 500, "Enter a positive wall height.");
            settings = new(selected, feet, wall.SelectedIndex - 1, ceiling.SelectedIndex - 1, wet.SelectedIndex, fine.IsChecked==true, angled.IsChecked==true);
        });
        return settings;
    }

    async void ScanBuilding(object sender, RoutedEventArgs e) => await ScanPlans();
    async Task ScanPlans()
    {
        if (drawing == null || !Discard()) return;
        if (current.Scales.Count == 0)
        {
            MessageBox.Show(this, "Calibrate the floor plan pages first.", "Building takeoff");
            return;
        }
        var source = drawing;
        var selected = new List<RoomSelection>();
        var findings=new List<OpeningFinding>();
        var summary = new List<string>();
        using var cancel = new CancellationTokenSource();
        void Stop(object s, System.Windows.Input.KeyEventArgs key)
        {
            if (key.Key == System.Windows.Input.Key.Escape && busy) cancel.Cancel();
        }
        PreviewKeyDown += Stop;
        try
        {
            PlanIndex? index = null;
            await Run("Reading schedules and notes • Esc cancels", async () =>
            {
                try { index = await Task.Run(() => source.IndexPlans(cancel.Token)); }
                catch (OperationCanceledException) { Status.Text = "Scan cancelled."; }
            });
            if (cancel.IsCancellationRequested) Status.Text = "Scan cancelled.";
            if (index == null || cancel.IsCancellationRequested) return;
            Status.Text = "Review plan settings.";
            var settings = ConfigureBuilding(index);
            if (settings == null) { Status.Text = "Scan cancelled."; return; }
            foreach (int number in settings.Pages)
            {
                Raster? raster = null;
                List<Space>? spaces = null;
                string[]? labels = null;
                PageScan? scan = null;
                IReadOnlyList<TextPiece>? words = null;
                List<RoomConflict> overlaps=[];
                PlanMark[] marks = [];
                OpeningSurvey? survey=null;
                await Run($"Scanning page {number} • Esc cancels", async () =>
                {
                    try
                    {
                        raster = await source.Render(number);
                        words = await Task.Run(() => RoomWords.Of(source, number));
                        var shown = new Progress<string>(done => Status.Text = $"Scanning page {number} • {done} places checked • Esc cancels");
                        // What the review says about the outlines is not saved.
                        scan = await Task.Run(() => ScanRooms.Detect(raster, current.Scales[number], words, PlanInk.Of(source, number), cancel.Token,
                            settings.FineLines, settings.Diagonals, shown));
                        spaces = scan.Rooms;
                        overlaps = await Task.Run(() => Footprints.Conflicts(spaces,current.Scales[number],cancel.Token));
                        marks = await Task.Run(() => source.OpeningMarks(number,raster.Ratio,index.Sizes,cancel.Token));
                        spaces = await Task.Run(() => OpeningPlacement.ProjectWindows(spaces,current.Scales[number],marks,index.Sizes,cancel.Token));
                        survey=await Task.Run(()=>OpeningSurvey.Inspect(spaces,current.Scales[number],settings.Height,marks,index.Sizes,raster,cancel.Token));
                        labels = await Task.Run(() => source.RoomLabels(number, spaces, raster.Ratio));
                    }
                    catch (OperationCanceledException) { /* Esc is no mistake, so no message box. */ }
                    // The scan works on several large copies of the page. Windows gets that memory back before the review opens.
                    finally { await Task.Run(() => GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true)); }
                });
                if (cancel.IsCancellationRequested) Status.Text = "Scan cancelled.";
                if (cancel.IsCancellationRequested || raster == null || spaces == null || labels == null || survey == null || scan == null) return;
                if (spaces.Count == 0) { summary.Add($"Page {number} • no rooms detected" + (scan.Missed.Length > 0 ? $" • named on the plan: {string.Join(", ", scan.Missed.Select(m => m.Text.Trim()).Distinct())}" : "")); continue; }
                Status.Text = $"Review page {number}.";
                var picks = ReviewFloor(number, raster, spaces, labels, settings, index.Sizes, marks, index.Evidence, survey, overlaps, scan.Doubts, words, scan);
                if (picks == null) { Status.Text = "Scan cancelled."; return; }
                selected.AddRange(picks);
                if(picks.Count>0) findings.AddRange(survey.Findings(number));
                var pairs = BuildingTakeoff.Shared(picks.Where(x=>x.WallBoard>=0).Select(x=>x.Room).ToArray(),current.Scales[number]);
                summary.Add($"Page {number} • {picks.Count} of {spaces.Count} areas • {pairs.Sum(p=>p.Length):N1} ft possible shared partitions");
            }
            if (selected.Count == 0)
            {
                Status.Text = "No measurements selected.";
                string none = string.Join(Environment.NewLine, summary);
                if (answering?.Invoke(none) == null) MessageBox.Show(this, none, "No measurements selected");
                return;
            }
            var next = BuildingTakeoff.Apply(current, selected);
            var savedPages=selected.Select(x=>x.Page).ToHashSet();
            next=next with {Findings=[..current.Findings.Where(f=>!savedPages.Contains(f.Page)),..findings]};
            var q = next.Calculate();
            string replacement = current.Traces.Any(t => selected.Any(s => s.Page == t.Page))
                ? "Saving replaces every prior scan and its edits on the accepted pages.\n" : "";
            if (Ask(string.Join(Environment.NewLine, summary) + $"\n\n{replacement}Project after saving: {q.Area.Installed:N2} sq ft finish after {q.Area.Deduction:N2} sq ft deductions, {q.Sheets:N0} sheets, {Cash(q.Subtotal)} subtotal.\nEach room contributes its own wall face. Check missing areas and unconfirmed gaps. Save together?"))
            {
                Commit(next);
                Status.Text = "Scan saved.";
            }
            else Status.Text = "Scan not saved.";
        }
        catch (Exception ex) { Status.Text = "Action could not be completed."; Error(ex); }
        finally { PreviewKeyDown -= Stop; }
    }

    // Set by the smoke test only, to look at the scan review while it is open.
    Action<Dialog, List<Candidate>, TextBlock?, Button, TextBlock>? reviewingFloor;
    List<RoomSelection>? ReviewFloor(int number, Raster raster, List<Space> spaces, string[] labels, ScanSettings settings, ScheduleSize[] sizes, PlanMark[] marks, PlanEvidence[] evidence, OpeningSurvey survey, List<RoomConflict> overlaps, string?[] doubts, IReadOnlyList<TextPiece>? words = null, PageScan? scan = null)
    {
        // There is no way back to a page, so Enter in a box must not go on to the next one.
        var dialog = new Dialog(this, $"Review page {number}", "Continue", 880, enter: false);
        // First on the page, so it is on screen without scrolling.
        int doubtful = doubts.Count(d => d != null);
        TextBlock? alarm = null;
        if (doubtful > 0)
            dialog.Add(alarm = new TextBlock { Text = $"{doubtful} of {spaces.Count} outlines look doubtful. They are dashed and labelled check on the plan. " +
                "Scroll down to the room list for the reasons. To keep one, tick its red line and the box beside its area.", TextWrapping = TextWrapping.Wrap,
                FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Brushes.Firebrick, Margin = new(0, 0, 0, 8) });
        dialog.Note("Select verified outlines only. Click a row in the list to zoom in on that room; orange then marks its possible openings. Hover over a coloured height for its source notes: pink means the notes conflict. Review each deduction on both faces of a shared wall. Skip title blocks and duplicate views.");
        dialog.Note($"Whole page • {survey.Physical.Length} possible physical openings • {survey.Faces.Length} face matches • {survey.Unhosted.Length} partition or span checks. Open Inventory after saving to locate suggestions. Only confirmed deductions affect costs.");
        var flags = overlaps.SelectMany(c=>new[]{c.First,c.Second}).ToHashSet();
        if (overlaps.Count>0)
            dialog.Note("Red outlines overlap. Exclude repeated walls or ceilings. " +
                string.Join(" • ",overlaps.Take(3).Select(c=>c.Description)));
        if (spaces.Any(s=>s.RepairedEntry))
            dialog.Note("Gold outlines include a reconstructed entry. Check the doorway, return and closet before including it.");
        // Rooms the plan names and nothing outlines would otherwise be missing from the takeoff without a word.
        if (scan is { Missed.Length: > 0 and var missing })
            dialog.Add(new TextBlock { Text = $"{missing} room {(missing == 1 ? "name" : "names")} on this page {(missing == 1 ? "is" : "are")} in no outline: {string.Join(", ", scan.Missed.Select(m => m.Text.Trim()).GroupBy(t => t).Select(g => g.Count() == 1 ? g.Key : $"{g.Key} ({g.Count()} times)"))}. " +
                "The plan marks them in brown while all outlines are shown. Use Find room or trace these rooms after saving.", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Foreground = Brushes.SaddleBrown, Margin = new(0, 0, 0, 8) });
        // Always two lines high: the list below must not move while it is clicked. The rest of a long text is in the room list too.
        var detail=dialog.Note("Click a row to check its perimeter and corners.");
        (detail.Height, detail.TextTrimming) = (40, TextTrimming.CharacterEllipsis);
        var bitmap = ImageOf(raster);
        var canvas = new Canvas { Width = 780, Height = 320, Background = Brushes.White, ClipToBounds = true };
        dialog.Add(canvas);
        var list = new ListBox { Height = 170 };
        var items = new List<Candidate>();
        var products = Products();
        var baths = new List<string>();
        for (int i = 0; i < spaces.Count; i++)
        {
            var space = spaces[i];
            var label = string.IsNullOrWhiteSpace(labels[i]) ? $"Area {i+1}" : labels[i];
            var include = new CheckBox { Content = $"{i+1}   {space.Area:N1} sf", Width = 122, VerticalAlignment = VerticalAlignment.Center };
            var name = new TextBox { Text = label, Width = 160, MaxLength = 48 };
            bool bath = settings.Wet > 0 && (RoomWords.Bathroom(label) || RoomWords.Bathroom(words, space.Corners));
            if (bath) baths.Add($"{i+1} {label}");
            int wall = bath ? settings.Wet : settings.Wall;
            ComboBox Board(int id) => new() { ItemsSource = products, SelectedIndex = id + 1, Width = 145 };
            var item = new Candidate(i+1, space, include, name, Board(wall), Board(settings.Ceiling), new TextBox { Width=64, Text=settings.Height.ToString(System.Globalization.CultureInfo.InvariantCulture), ToolTip="Wall height in feet" }, [])
            {
                Checked = doubts[i] is not string doubt ? null : new CheckBox { Margin = new(18, 0, 0, 6), Content = new TextBlock { MaxWidth = 750,
                    TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Firebrick, FontWeight = FontWeights.SemiBold,
                    // A bathroom run together with another room: the board goes on the walls of both.
                    Text = $"I checked this outline against the plan. Doubtful because {doubt}." + (bath && RoomWords.Apart(words, space.Corners, 1 / (double)current.Scales[number].Factor) != null
                        ? $" The bathroom board {products[settings.Wet + 1]} was set for all its walls." : "") } }
            };
            var advice=PlanEvidence.Advice(evidence,label);
            if(advice.Length>0)
            {
                item.Height.ToolTip=string.Join(Environment.NewLine,advice);
                item.Height.Background=advice[0].StartsWith("Conflicting")?Brushes.MistyRose:Brushes.LemonChiffon;
            }
            items.Add(item);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            var edit = new Button { Content = $"Gaps ({space.Gaps.Length})", IsEnabled = space.Gaps.Length > 0 };
            edit.Click += (_, _) =>
            {
                list.SelectedIndex = item.Number - 1;
                try { EditGaps(dialog, item, Feet.Parse(item.Height.Text), current.Scales[number], sizes, number, raster, marks); }
                catch (Exception ex) { MessageBox.Show(dialog,ex.Message,"Check height and openings"); }
                edit.Content = $"Gaps {item.Openings.Count}/{item.Room.Gaps.Length}";
            };
            foreach (UIElement control in new UIElement[]{include,name,item.Wall,item.Ceiling,item.Height,edit}) row.Children.Add(control);
            var both = new StackPanel();
            // Whatever is clicked in a row, the plan shows that room. A row cut off at the edge of the list must not scroll at that moment, or the click is lost.
            both.GotKeyboardFocus += (_, _) => list.SelectedIndex = item.Number - 1;
            both.RequestBringIntoView += (_, e) => e.Handled = System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed;
            both.Children.Add(row);
            if (scan?.Notes[i] is string note) both.Children.Add(new TextBlock { Text = note, Margin = new(18, 0, 0, 6), MaxWidth = 750, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Left });
            if (item.Checked != null) both.Children.Add(item.Checked);
            list.Items.Add(both);
        }
        void Show(int index)
        {
            canvas.Children.Clear();
            detail.Text="Click a row to check its perimeter and corners.";
            if (index>=0)
            {
                var room=spaces[index];
                var perimeter=Geometry.Measure([..room.Corners,room.Corners[0]],false,current.Scales[number]);
                detail.Text=$"Area {index+1} • {room.Corners.Length} corners • {perimeter:N2} ft perimeter • {room.Area:N2} sq ft" +
                    (room.RepairedEntry ? " • Check entry return" : "") +
                    string.Concat(overlaps.Where(c=>c.First==index || c.Second==index).Take(3).Select(c=>" • "+c.Description)) +
                    (scan?.Notes[index] is string from ? $" • {from}" : "") +
                    (doubts[index] is string doubt ? $" • Doubtful: {doubt}" : "");
            }
            var points = (index < 0 ? spaces.SelectMany(s=>s.Corners).Concat((scan?.Missed ?? []).Select(m=>m.At)) : spaces[index].Corners).ToArray();
            double x = points.Min(p=>p.X), y = points.Min(p=>p.Y);
            double width = points.Max(p=>p.X)-x, height = points.Max(p=>p.Y)-y;
            double zoom = Math.Min(740/width,280/height);
            Point At(Pt p) => new(390+(p.X-x-width/2)*zoom,160+(p.Y-y-height/2)*zoom);
            void Add(UIElement control,Point point)
            {
                Canvas.SetLeft(control,point.X); Canvas.SetTop(control,point.Y); canvas.Children.Add(control);
            }
            Add(new Image { Source=bitmap, Width=1000*zoom, Height=raster.Ratio*1000*zoom, Stretch=Stretch.Fill },At(new(0,0)));
            foreach (var name in index < 0 ? scan?.Missed ?? [] : [])
            {
                // In the middle of the printed name, and whole also at the edge of the plan.
                var tag = new TextBlock { Text=$" {name.Text.Trim()} ",Background=Brushes.SaddleBrown,Foreground=Brushes.White,FontSize=9 };
                tag.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var at = At(name.At);
                Add(tag,new(Math.Clamp(at.X-tag.DesiredSize.Width/2,0,Math.Max(0,canvas.Width-tag.DesiredSize.Width)),
                    Math.Clamp(at.Y-tag.DesiredSize.Height/2,0,Math.Max(0,canvas.Height-tag.DesiredSize.Height))));
            }
            foreach (var item in items)
            {
                if (index >= 0 && item.Number != index + 1) continue;
                var outline = item.Room.Corners;
                var ink=flags.Contains(item.Number-1) ? Brushes.Crimson : item.Room.RepairedEntry ? Brushes.DarkGoldenrod : Brushes.Teal;
                var shape = new Polygon { Points=new PointCollection(outline.Select(At)), Stroke=ink,
                    Fill=new SolidColorBrush(Color.FromArgb(35,0,155,130)), StrokeThickness=2 };
                if (item.Checked != null) (shape.StrokeDashArray, shape.StrokeThickness) = ([3, 2], 3);
                canvas.Children.Add(shape);
                Add(new TextBlock { Text=item.Checked == null ? $" {item.Number} " : $" {item.Number} check ", Background=item.Checked == null ? ink : Brushes.Firebrick, Foreground=Brushes.White }, At(outline[0]));
                if (index < 0) continue;
                for(int j=0;j<item.Room.Gaps.Length;j++)
                {
                    var gap = item.Room.Gaps[j];
                    Pt a=outline[gap.Edge], b=outline[(gap.Edge+1)%outline.Length];
                    double length=a.Distance(b)*(double)current.Scales[number].Factor;
                    Point Pos(decimal feet) => At(new(a.X+(b.X-a.X)*(double)feet/length,a.Y+(b.Y-a.Y)*(double)feet/length));
                    var start=Pos(gap.Offset);
                    var end=Pos(gap.Offset+gap.Width);
                    canvas.Children.Add(new Line { X1=start.X,Y1=start.Y,X2=end.X,Y2=end.Y,Stroke=Brushes.DarkOrange,StrokeThickness=4 });
                    Add(new TextBlock { Text=$" G{j+1} ",Background=Brushes.DarkOrange,Foreground=Brushes.White },Pos(gap.Offset+gap.Width/2));
                }
            }
        }
        var all = new Button { Content = "Show all outlines" };
        all.Click += (_,_) => { list.SelectedIndex=-1; Show(-1); };
        dialog.Add(all);
        // The good rooms in one step. Red and gold outlines and rooms added by Find room have a question of their own, so they stay as the user has them.
        var good = new Button { Content = "Select all rooms except red, gold, unticked doubtful and added ones" };
        dialog.Add(good);
        var picked = dialog.Note("");
        good.Click += (_, _) =>
        {
            var skipped = new List<int>(); var kept = new List<int>();
            foreach (var item in items)
                if (item.Checked is { IsChecked: not true }) { item.Include.IsChecked = false; skipped.Add(item.Number); }
                else if (flags.Contains(item.Number-1) || item.Room.RepairedEntry || scan?.Loose[item.Number-1] == true) kept.Add(item.Number);
                else item.Include.IsChecked = true;
            picked.Text = $"{items.Count(x => x.Include.IsChecked == true)} of {items.Count} rooms are selected."
                + (skipped.Count == 0 ? "" : $" Left out as doubtful: {string.Join(", ", skipped)}.")
                + (kept.Count == 0 ? "" : $" Not changed, decide yourself (red or gold outline, or added by Find room): {string.Join(", ", kept)}.");
            // The next tick takes this text away, but not its space, so the list stays where it is.
            picked.MinHeight = 0; picked.UpdateLayout(); picked.MinHeight = picked.ActualHeight;
        };
        // The numbers above are only true until the next tick.
        foreach (var box in items.SelectMany(x => new[] { x.Include, x.Checked }).OfType<CheckBox>())
        {
            box.Checked += (_, _) => picked.Text = "";
            box.Unchecked += (_, _) => picked.Text = "";
        }
        if (settings.Wet > 0)
            dialog.Note(baths.Count == 0 ? $"No bathroom name could be read inside a room here, so {products[settings.Wet + 1]} is not set for any room. Choose it in the list where it is needed."
                : $"Bathroom board {products[settings.Wet + 1]} was set for: {string.Join(", ", baths)}. A bathroom whose name could not be read has the other wall board. Change it in the list.");
        dialog.Note("Include and area              Room name                     Wall board                  Ceiling board             Height");
        dialog.Add(list);
        var mirror = new CheckBox { Content = "Mirror confirmed through-openings onto matched opposite faces (within 15 in)" };
        dialog.Add(mirror);
        list.SelectionChanged += (s,e) => { if (e.OriginalSource == list) Show(list.SelectedIndex); };
        Show(-1);
        List<RoomSelection>? accepted = null;
        if (reviewingFloor != null) dialog.ContentRendered += (_, _) => reviewingFloor(dialog, items, alarm, good, picked);
        dialog.Run(() =>
        {
            var open = items.Where(x => x.Include.IsChecked == true && x.Checked is { IsChecked: not true }).Select(x => x.Number).ToArray();
            Rules.Require(open.Length == 0, $"Check the doubtful outline of area {string.Join(", ", open)} against the plan and tick its red line, or leave it out.");
            // A tick on the red line alone looks like a yes, but saves nothing.
            var half = items.Where(x => x.Include.IsChecked != true && x.Checked is { IsChecked: true }).Select(x => x.Number).ToArray();
            Rules.Require(half.Length == 0, $"The red line of area {string.Join(", ", half)} is ticked, but not the box beside its area. Tick that box to keep the room, or untick the red line to leave it out.");
            accepted=items.Where(x=>x.Include.IsChecked==true).Select(x=>new RoomSelection(number,
                $"{x.Number} {x.Name.Text.Trim()}",x.Room,Feet.Parse(x.Height.Text),x.Wall.SelectedIndex-1,x.Ceiling.SelectedIndex-1,x.Openings.ToArray()){HeightTyped=Feet.Parse(x.Height.Text)!=settings.Height}).ToList();
            if (accepted.Count > 0)
            {
                if (mirror.IsChecked == true)
                    accepted = BuildingTakeoff.Mirror(accepted.ToArray(), current.Scales[number]).ToList();
                BuildingTakeoff.Apply(current,accepted);
            }
        });
        return dialog.DialogResult == true ? accepted : null;
    }

    void EditGaps(Window owner, Candidate item, decimal height, Calibration scale, ScheduleSize[] sizes, int page, Raster raster, PlanMark[] marks)
    {
        var d = new Dialog(owner,"Opening deductions","Apply",460,enter:false);
        d.WindowStartupLocation = WindowStartupLocation.Manual;
        d.Left = SystemParameters.WorkArea.Right - d.Width;
        d.Top = SystemParameters.WorkArea.Top + 30;
        d.Note("Confirm against the opening schedule. Enter height and sill in feet. Leave height blank to skip a gap.");
        var inputs = new List<Func<Opening?>>();
        foreach(var gap in item.Room.Gaps)
        {
            var prior=item.Openings.FirstOrDefault(o=>o.Segment==gap.Edge && o.Offset==gap.Offset);
            d.Note($"G{inputs.Count+1}   •   segment {gap.Edge+1}   •   offset {gap.Offset:G29} ft");
            var match=OpeningPlacement.Match(item.Room,gap,scale,height,marks,sizes,raster);
            d.Note((match.Strong?"Suggested • ":"Review • ")+match.Evidence);
            var suggested=match.Strong && !item.Reviewed ? match.Size : null;
            string? row=prior?.Source?.ScheduleRow ?? suggested?.ToString();
            var width = d.Field("Width",prior?.Width??suggested?.WidthInches/12??gap.Width);
            var openingHeight = d.Field("Height",prior?.Height??suggested?.HeightInches/12);
            var sill = d.Field("Sill",prior?.Sill??(match.Size?.Kind=="Window"?match.Size.SillInches/12:(decimal?)0));
            var shape=d.Choice("Opening profile • height to crown",(int)(prior?.Shape??OpeningShape.Rectangle),
                "Rectangular","Semicircular arch","Full height without head");
            var threshold=d.Field("Minimum area to deduct (sq ft)",prior?.DeductMinimum??0);
            var depth=d.Field("Return depth in feet (0 for none, enter on one face only)",prior?.ReturnDepth??0);
            var bottom=d.Choice("Return edges",prior?.BottomReturn==true?1:0,"Head and jambs","Head, jambs and sill");
            if (sizes.Length > 0)
            {
                var sorted = sizes.OrderByDescending(x=>x==match.Size).ThenBy(x=>Math.Abs(x.WidthInches-gap.Width*12)).ToArray();
                var choice = d.Choice("Schedule • proposed match first, then nearest widths",0,
                    sorted.Select(x=>x.ToString()).Prepend("Manual / restore original").ToArray());
                choice.SelectionChanged += (_,_) =>
                {
                    if (choice.SelectedIndex <= 0)
                    {
                        row=prior?.Source?.ScheduleRow;
                        width.Text = (prior?.Width??gap.Width).ToString();
                        openingHeight.Text = prior?.Height.ToString()??"";
                        sill.Text = (prior?.Sill??0).ToString();
                        return;
                    }
                    var size = sorted[choice.SelectedIndex-1];
                    row=size.ToString();
                    width.Text = ScheduleSize.FeetText(size.WidthInches);
                    openingHeight.Text = ScheduleSize.FeetText(size.HeightInches);
                    sill.Text = size.Kind=="Window" ? (size.SillInches is decimal inches?ScheduleSize.FeetText(inches):"") : "0";
                    sill.Focus();
                };
            }
            inputs.Add(()=>string.IsNullOrWhiteSpace(openingHeight.Text)?null:
                new Opening(Feet.Parse(width.Text),Feet.Parse(openingHeight.Text),1)
                {
                    Shape=(OpeningShape)shape.SelectedIndex, Segment=gap.Edge, Offset=gap.Offset, Sill=Feet.Parse(sill.Text),
                    ReturnDepth=Feet.Parse(depth.Text), BottomReturn=bottom.SelectedIndex==1,
                    DeductMinimum=decimal.Parse(threshold.Text,System.Globalization.CultureInfo.InvariantCulture),
                    Source=new(page,match.Center,match.Strong?"Strong":"Review",match.Evidence,gap.Width,row)
                });
        }
        d.Run(() =>
        {
            var openings=inputs.Select(read=>read()).OfType<Opening>().ToArray();
            var p=item.Room.Corners;
            new Trace(Guid.NewGuid(),1,false,[..p,p[0]],height,1,openings).Quantify(scale);
            item.Reviewed=true;
            item.Openings.Clear();
            item.Openings.AddRange(openings);
        });
    }
}
