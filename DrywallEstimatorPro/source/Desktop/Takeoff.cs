using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Controls;
namespace Drywall;

public partial class Main
{
    enum Mode { Pan, Scale, Wall, Arc, Ceiling, Room, Guide, MovePoint, Height }
    Mode mode;
    readonly List<Pt> draft = [];
    int? movingPoint;
    Point? drag;
    double scrollX, scrollY, zoom = 1;
    bool fitted = true;
    Polyline? rubber;
    bool Discard()
    {
        if (draft.Count > 0 && !Ask("Discard the unfinished trace? Saved measurements will stay.")) return false;
        ClearDraft(); return true;
    }
    void ClearDraft() { mode = Mode.Pan; movingPoint = null; draft.Clear(); Tools(); Draw(); }
    void Tools()
    {
        bool calibrated = current.Scales.ContainsKey(page);
        ArcButton.IsEnabled = GuideButton.IsEnabled = RoomButton.IsEnabled = WallButton.IsEnabled = CeilingButton.IsEnabled = calibrated;
        Actions.Visibility = mode is Mode.Pan or Mode.Scale ? Visibility.Collapsed : Visibility.Visible;
        UndoPoint.Visibility = FinishTrace.Visibility = mode is Mode.MovePoint or Mode.Room or Mode.Height ? Visibility.Collapsed : Visibility.Visible;
        CloseWall.Visibility = mode == Mode.Wall ? Visibility.Visible : Visibility.Collapsed;
        Sheet.Cursor = mode == Mode.Pan ? Cursors.Hand : Cursors.Cross;
        Hint.Text = mode switch
        {
            Mode.MovePoint when movingPoint == null => "Click a point on the selected trace. Esc cancels.",
            Mode.MovePoint => "Click the new location for the highlighted point. Esc cancels.",
            Mode.Guide => (forceAngles?"Free angles • ":"")+$"Mark every inside corner, including bends ({draft.Count} marked). Finish to fit the outline. Backspace undoes.",
            Mode.Room => "Click a blank spot inside a room with square corners. Avoid labels and door gaps. Esc cancels.",
            Mode.Height when upperMark != null => $"Click the mark of the floor below {upperMark.Print.Print} on this page. Esc cancels.",
            Mode.Height => "Click a height printed on the drawing, for example 8'-0\" or 2440. Esc cancels.",
            Mode.Scale => "Click both ends of a known dimension. Enter its length in feet. Esc cancels.",
            Mode.Arc => draft.Count switch
            {
                0 => "Curved wall • click the start of one circular face.",
                1 => "Click a point on the curve between the two ends.",
                2 => "Click the end of this face to preview the arc.",
                _ => "Check the curve, then Finish. Backspace moves back one point."
            },
            Mode.Wall => $"Wall   •   {draft.Count} points. Finish an open run or close a room. Right-drag to pan.",
            Mode.Ceiling => $"Ceiling   •   {draft.Count} points. Click each corner once, then Finish. Esc cancels.",
            _ when drawing == null => "Import one multipage PDF per project.",
            _ when !calibrated => "Calibrate this page first. Wheel zooms. Drag to pan. Use one scale per page.",
            _ => $"Calibrated   •   {current.Scales[page].Feet:G29} ft reference. Drag to pan. Wheel to zoom. Select a wall to deduct openings."
        };
    }
    void Begin(Mode next)
    {
        if (drawing == null || !Discard()) return;
        mode = next; Tools(); Draw();
    }
    void Calibrate(object sender, RoutedEventArgs e) => Begin(Mode.Scale);
    void Wall(object sender, RoutedEventArgs e) => Begin(Mode.Wall);
    void CurvedWall(object sender, RoutedEventArgs e) => Begin(Mode.Arc);
    void Ceiling(object sender, RoutedEventArgs e) => Begin(Mode.Ceiling);
    Pt[] vertices = [];
    void ResetSnap()
    {
        vertices = [];
        SnapButton.Content = "Snap off";
    }
    async void ToggleSnap(object sender, RoutedEventArgs e)
    {
        if (drawing == null) return;
        if (vertices.Length > 0) { ResetSnap(); return; }
        await Run("Reading vector endpoints…", async () =>
        {
            vertices = await drawing.Vertices(page);
            SnapButton.Content = vertices.Length == 0 ? "Snap off" : "Snap on";
            Status.Text = vertices.Length == 0 ? "No vector endpoints found." : $"Snap enabled • {vertices.Length:N0} points within 8 screen units of a click are eligible.";
        });
    }
    bool forceAngles;
    void GuideRoom(object sender, RoutedEventArgs e)
    {
        forceAngles=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        Begin(Mode.Guide);
    }
    void FindRoom(object sender, RoutedEventArgs e) => Begin(Mode.Room);
    // Doubtful edges of a room outline: wide and solid, so they cover the purple line and do not
    // look like the red of a selected measurement.
    static readonly Brush FlaggedInk = Brushes.DarkOrange;
    void FlagEdges(Pt[] corners, int[] edges)
    {
        foreach (int edge in edges)
        {
            Pt a = corners[edge], b = corners[(edge + 1) % corners.Length];
            Overlay.Children.Add(new Polyline { Points = new() { new(a.X * zoom, a.Y * zoom), new(b.X * zoom, b.Y * zoom) },
                Stroke = FlaggedInk, StrokeThickness = 8 });
        }
    }
    // Set by the smoke test only, to look at the review window while it is open.
    Action<Dialog, RoomCandidate, CheckBox>? reviewing;
    void ReviewRoom(Pt? seed)
    {
        var image = (System.Windows.Media.Imaging.BitmapSource)Plan.Source;
        var pixels = new byte[checked(image.PixelWidth * image.PixelHeight * 4)];
        image.CopyPixels(pixels, image.PixelWidth * 4, 0);
        var raster = new Raster(pixels, image.PixelWidth, image.PixelHeight, ratio);
        var scale = current.Scales[page];
        var sketch = draft.ToList();
        if (sketch.Count > 1 && sketch[0] == sketch[^1]) sketch.RemoveAt(sketch.Count - 1);
        RoomCandidate candidate;
        // Find room compares its outline with a scan of the page, which takes about a second.
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            candidate = seed.HasValue ? RoomFinder.Find(raster, seed.Value, scale, words: RoomWords.Of(drawing, page), ink: PlanInk.Of(drawing, page))
                : forceAngles || AngledRoom.NeedsAngles(sketch.ToArray()) ? AngledRoom.Fit(raster,sketch.ToArray(),scale)
                : GuidedRoom.Fit(raster, sketch.ToArray(), scale, vertices);
        }
        finally { Mouse.OverrideCursor = null; }
        var corners = candidate.Corners;
        decimal area = Geometry.Measure(corners, true, scale);
        decimal perimeter = Geometry.Measure([.. corners, corners[0]], false, scale);
        Draw();
        Plot([.. corners, corners[0]], Brushes.DarkMagenta, false, true, false);
        FlagEdges(corners, candidate.Unconfirmed);
        var d = new Dialog(this, "Review room", "Continue", 390);
        d.WindowStartupLocation = WindowStartupLocation.Manual;
        d.Left = Math.Max(0, SystemParameters.WorkArea.Right - d.Width - 10);
        d.Top = SystemParameters.WorkArea.Top + 100;
        if (candidate.Warning is string warning)
            d.Add(new TextBlock { Text = "Check this outline. " + warning, TextWrapping = TextWrapping.Wrap,
                FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Brushes.Firebrick, Margin = new(0, 0, 0, 8) });
        // The tick box comes right after the warning, so it is on screen without scrolling.
        var confirm = new CheckBox { Margin = new(0, 2, 0, 8), Content = new TextBlock { TextWrapping = TextWrapping.Wrap,
            Text = candidate.Warning == null ? "I checked the flagged edges against the plan." : "I checked this outline and its area against the plan." } };
        bool verify = candidate.Unconfirmed.Length > 0 || candidate.Warning != null;
        if (candidate.Warning == null && candidate.Unconfirmed.Length > 0)
            d.Note("Weak edges in orange (counting from the first click): " + string.Join(", ", candidate.Unconfirmed.Select(i => i + 1))
                + ". Edges below 40% use your sketch. Check doorways and printed dimensions.");
        if (verify) d.Add(confirm);
        d.Note($"{corners.Length} corners • {area:N2} sq ft • {perimeter:N2} ft perimeter. {(candidate.Support > 0 ? $"Lines were found along at least {candidate.Support}% of every edge; a line is not always a wall." : "At least one edge runs where no wall was found, such as across a closet door.")}");
        d.Note((seed.HasValue ? "Closets and walled-off corners are left out where they are recognized. Measure them separately. " : "") + "Check the purple outline. Deduct openings separately. Shared walls can be counted twice.");
        var kind = d.Choice("Save as", 0, "Closed wall run", "Flat ceiling");
        var selected = corners;
        Action validate = () => { };
        if (corners.Length==4 && corners.Select(p=>p.X).Distinct().Count()==2 && corners.Select(p=>p.Y).Distinct().Count()==2)
        {
            decimal width = Geometry.Measure([corners[0], corners[1]], false, scale);
            decimal depth = Geometry.Measure([corners[1], corners[2]], false, scale);
            d.Note($"First edge {width:N3} ft, second {depth:N3} ft. Optional printed dimensions resize the outline from corner 1. Use decimal feet or 5' 2 1/2\".");
            var w = d.Field("Printed first edge");
            var h = d.Field("Printed second edge");
            var delta = d.Note("");
            Pt[] Adjust()
            {
                if (string.IsNullOrWhiteSpace(w.Text) && string.IsNullOrWhiteSpace(h.Text)) return corners;
                var adjusted = GuidedRoom.Resize(corners, scale, Feet.Parse(w.Text), Feet.Parse(h.Text), ratio);
                decimal revised = Geometry.Measure(adjusted, true, scale);
                delta.Text = $"Revised {revised:N2} sq ft • {100 * (revised / area - 1):+0.00;-0.00;0.00}% change";
                return adjusted;
            }
            void Preview()
            {
                Draw();
                delta.Text = "";
                confirm.IsChecked = false;
                try
                {
                    var pts = Adjust();
                    Plot([.. pts, pts[0]], Brushes.DarkMagenta, false, true, false);
                    FlagEdges(pts, candidate.Unconfirmed);
                }
                catch (Exception ex) { delta.Text = ex.Message; }
            }
            w.TextChanged += (_, _) => Preview();
            h.TextChanged += (_, _) => Preview();
            validate = () => selected = Adjust();
        }
        if (reviewing != null) d.ContentRendered += (_, _) => reviewing(d, candidate, confirm);
        bool accept = d.Run(() =>
        {
            Rules.Require(!verify || confirm.IsChecked == true, candidate.Warning == null ? "Verify the flagged edges before saving."
                : "Check the outline against the plan and tick the box before saving.");
            validate();
        });
        Draw();
        if (!accept) return;
        mode = kind.SelectedIndex == 0 ? Mode.Wall : Mode.Ceiling;
        draft.Clear();
        draft.AddRange(selected);
        Tools(); Draw();
        Complete(mode == Mode.Wall);
    }
    void StartMovePoint(object sender, RoutedEventArgs e)
    {
        if (SelectedTrace != null) Begin(Mode.MovePoint);
    }
    void PickMovePoint(Pt point)
    {
        if (SelectedTrace is not Trace trace) { ClearDraft(); return; }
        if (movingPoint is int index)
        {
            SaveMovedPoint(trace, index, point);
            return;
        }
        double nearest = 12;
        Pt[] handles=trace.ArcThrough is Pt bend ? [..trace.Points,bend] : trace.Points;
        for (int i = 0; i < handles.Length; i++)
        {
            double distance = handles[i].Distance(point) * zoom;
            if (distance >= nearest) continue;
            nearest = distance;
            movingPoint = i;
        }
        Tools(); Draw();
    }
    void SaveMovedPoint(Trace trace, int index, Pt point)
    {
        var points = (Pt[])trace.Points.Clone();
        bool closedWall = !trace.Ceiling && points[0] == points[^1];
        if (trace.ArcThrough!=null && index==2)
        {
            var adjusted=trace with { ArcThrough=point };
            adjusted.Arc()?.CheckBounds(1000*ratio);
            Replace(adjusted,clear:true);
            return;
        }
        points[index] = point;
        if (closedWall && index == 0) points[^1] = point;
        if (closedWall && index == points.Length - 1) points[0] = point;
        var changed=trace with { Points=points };
        changed.Arc()?.CheckBounds(1000*ratio);
        Replace(changed,clear:true);
    }
    void Undo(object sender, RoutedEventArgs e)
    {
        if (draft.Count > 0) draft.RemoveAt(draft.Count - 1);
        Tools(); Draw();
    }
    void Cancel(object sender, RoutedEventArgs e) => ClearDraft();
    void Finish(object sender, RoutedEventArgs e) => Guard(() => Complete(false));
    void CloseRoom(object sender, RoutedEventArgs e) => Guard(() => Complete(true));
    void Complete(bool close)
    {
        if (mode == Mode.Guide) { ReviewRoom(null); return; }
        if (mode == Mode.Arc)
        {
            Rules.Require(draft.Count==3,"Mark the start, one point along the curve and the end.");
            var arc=new Trace(Guid.NewGuid(),page,false,[draft[0],draft[2]],0,1,[]){ArcThrough=draft[1]};
            arc.Arc()?.CheckBounds(1000*ratio);
            WallForm(arc,true);
            return;
        }
        if (mode is not (Mode.Ceiling or Mode.Wall)) return;
        var pts = draft.ToList();
        if (close)
        {
            Rules.Require(pts.Count >= 3, "Click at least three corners.");
            if (pts[^1] != pts[0]) pts.Add(pts[0]);
        }
        if (mode == Mode.Ceiling && pts.Count > 1 && pts[^1] == pts[0]) pts.RemoveAt(pts.Count - 1);
        var tr = new Trace(Guid.NewGuid(), page, mode == Mode.Ceiling, pts.ToArray(), 0, 1, []);
        var size = Geometry.Measure(tr.Points, tr.Ceiling, current.Scales[page]);
        if (tr.Ceiling)
        {
            if (Ask($"Save this ceiling of {size:N2} sq ft?")) Commit(current.Add(tr), tr.Id, true);
        }
        else WallForm(tr, true);
    }
    void Shortcut(object sender, KeyEventArgs e)
    {
        if (busy || drawing == null) return;
        switch (e.Key)
        {
            case Key.Z when Keyboard.Modifiers==ModifierKeys.Control: UndoEdit(this,e); break;
            case Key.Y when Keyboard.Modifiers==ModifierKeys.Control: RedoEdit(this,e); break;
            case Key.Escape: ClearDraft(); break;
            case Key.Back when mode is Mode.Scale or Mode.Wall or Mode.Ceiling or Mode.Guide or Mode.Arc: Undo(this, e); break;
            case Key.Enter when mode is Mode.Wall or Mode.Ceiling or Mode.Guide or Mode.Arc: Finish(this, e); break;
            case Key.PageDown: Next(this, e); break;
            case Key.PageUp: Previous(this, e); break;
            default: return;
        }
        e.Handled = true;
    }
    async void Previous(object sender, RoutedEventArgs e) => await Navigate(page - 1);
    async void Next(object sender, RoutedEventArgs e) => await Navigate(page + 1);
    async void GoToPage(object sender, RoutedEventArgs e)
    {
        var d = new Dialog(this, "Go to page", "Go");
        var n = d.Field($"Page number, 1 to {current.Pages}", page);
        int target = page;
        if (d.Run(() => { target = Dialog.Integer(n); Rules.Require(target > 0 && target <= current.Pages, "Page outside this document."); }))
            await Navigate(target);
    }
    async Task Navigate(int target)
    {
        bool picking = mode == Mode.Height;
        if (target == page || target < 1 || target > current.Pages || !Discard()) return;
        await Run("Rendering page…", () => Turn(target));
        // Heights are often printed on another page than the measurement: Pick height goes on there.
        if (picking && page == target) { upperMark = null; Begin(Mode.Height); }
    }
    async Task Turn(int target)
    {
        var rendered = await drawing!.Render(target);
        ResetSnap();
        page = target; Plan.Source = ImageOf(rendered); ratio = rendered.Ratio;
        Refresh(); FitPage();
    }
    void Fit(object sender, RoutedEventArgs e) => FitPage();
    void FitPage()
    {
        if (drawing == null || Viewport.ActualHeight < 10 || Viewport.ActualWidth < 10) return;
        fitted = true;
        SetWidth(Math.Min(Viewport.ActualWidth - 8, (Viewport.ActualHeight - 8) / ratio));
        Viewport.ScrollToHome();
    }
    void Resize(object sender, SizeChangedEventArgs e) { if (fitted) FitPage(); }
    void SetWidth(double width)
    {
        Sheet.Width = Math.Max(1, width); Sheet.Height = Sheet.Width * ratio;
        zoom = Sheet.Width / 1000;
        FitButton.Content = $"Fit  {zoom:P0}"; Draw();
    }
    void ZoomIn(object sender, RoutedEventArgs e) => Zoom(1.3, new Point(Viewport.ViewportWidth / 2, Viewport.ViewportHeight / 2));
    void ZoomOut(object sender, RoutedEventArgs e) => Zoom(1 / 1.3, new Point(Viewport.ViewportWidth / 2, Viewport.ViewportHeight / 2));
    void Wheel(object sender, MouseWheelEventArgs e)
    {
        Zoom(e.Delta > 0 ? 1.2 : 1 / 1.2, e.GetPosition(Viewport)); e.Handled = true;
    }
    void Zoom(double factor, Point focus)
    {
        if (drawing == null) return;
        var pos = Viewport.TranslatePoint(focus, Sheet);
        double prev = zoom;
        fitted = false;
        double min = Math.Min(.15, Math.Min(Viewport.ActualWidth, Viewport.ActualHeight / ratio) / 1100);
        SetWidth(1000 * Math.Clamp(prev * factor, min, Math.Min(16, 160 / ratio)));
        Viewport.UpdateLayout();
        Viewport.ScrollToHorizontalOffset(pos.X * zoom / prev - focus.X);
        Viewport.ScrollToVerticalOffset(pos.Y * zoom / prev - focus.Y);
    }
    void Pan(object sender, MouseButtonEventArgs e)
    {
        drag = e.GetPosition(Viewport); scrollX = Viewport.HorizontalOffset; scrollY = Viewport.VerticalOffset;
        Sheet.CaptureMouse(); e.Handled = true;
    }
    void Release(object sender, MouseButtonEventArgs e) { drag = null; Sheet.ReleaseMouseCapture(); }
    void Motion(object sender, MouseEventArgs e)
    {
        if (drag is Point down && Sheet.IsMouseCaptured)
        {
            var delta = e.GetPosition(Viewport) - down;
            Viewport.ScrollToHorizontalOffset(scrollX - delta.X);
            Viewport.ScrollToVerticalOffset(scrollY - delta.Y);
        }
        else if (rubber != null && draft.Count > 0)
        {
            rubber.Points[1] = e.GetPosition(Sheet);
        }
    }
    void Pick(object sender, MouseButtonEventArgs e)
    {
        if (mode == Mode.Pan) { Pan(sender, e); return; }
        if (e.ClickCount > 1) return;
        var a = e.GetPosition(Sheet);
        Pt pt = new(Math.Clamp(a.X / zoom, 0, 1000), Math.Clamp(a.Y / zoom, 0, ratio * 1000));
        if (mode == Mode.Room)
        {
            e.Handled = true;
            Guard(() => ReviewRoom(pt));
            return;
        }
        if (mode == Mode.Height)
        {
            e.Handled = true;
            _ = PickHeightAt(pt);
            return;
        }
        if (vertices.Length > 0 && mode != Mode.Guide && (mode != Mode.MovePoint || movingPoint.HasValue))
        {
            var nearest = vertices.MinBy(v => v.Distance(pt));
            if (nearest.Distance(pt) * zoom <= 8) pt = nearest;
        }
        if (mode == Mode.MovePoint)
        {
            e.Handled = true;
            Guard(() => PickMovePoint(pt));
            return;
        }
        if (mode==Mode.Arc && draft.Count==3) return;
        if (draft.Count > 0 && draft[^1].Distance(pt) * zoom < 2) return;
        if (draft.Count >= 3 && pt.Distance(draft[0]) * zoom < 6) pt = draft[0];
        draft.Add(pt); Tools(); Draw();
        if (mode == Mode.Scale && draft.Count == 2) Guard(Reference);
        e.Handled = true;
    }
    void Draw()
    {
        if (Overlay == null) return;
        Overlay.Children.Clear(); rubber = null;
        if (drawing == null) return;
        if (current.Scales.TryGetValue(page, out var c))
            Plot([c.A, c.B], Brushes.DarkOrange, false, false, true);
        foreach (var tr in current.Traces.Where(t => t.Page == page && (t.Ceiling?CeilingsVisible:WallsVisible).IsChecked==true))
        {
            if (tr.Arc() is WallArc arc)
            {
                Plot(arc.Display(),TraceInk(tr),false,tr.Id==SelectedTrace?.Id,false,false);
                foreach (var p in tr.Points.Append(tr.ArcThrough!.Value)) Plot([p],TraceInk(tr),false,false,false);
            }
            else Plot(tr.Points, TraceInk(tr), tr.Ceiling, tr.Id == SelectedTrace?.Id, false);
            if(tr.Id==SelectedTrace?.Id)
            {
                for(int i=0;i<tr.Points.Length;i++)
                {
                    var pt=tr.Points[i];
                    var caption=tr.Ceiling && i>0?$"Edge {i+1}":tr.Ceiling?$"1 • CLG {tr.CeilingLevel?.ToString("0.##")??"?"} ft • {tr.RisePer12}/12":$"{i+1} • {HeightCaption.Wall(tr,i)}";
                    if(i==0) caption+=$" • {HeightLabel(tr)}";
                    var tag=new TextBlock{Text=caption,Background=Brushes.White,Foreground=HeightInk(tr),FontWeight=HeightCaption.Bold(tr,i)?FontWeights.Bold:FontWeights.Normal,IsHitTestVisible=false};
                    Canvas.SetLeft(tag,pt.X*zoom); Canvas.SetTop(tag,pt.Y*zoom-20); Overlay.Children.Add(tag);
                }
            }
        }
        foreach (var wall in current.Traces.Where(t => t.Page == page && !t.Ceiling && OpeningsVisible.IsChecked==true))
            DrawOpenings(wall);
        if (sourceMark is { } mark && mark.Page == page)
        {
            var ring = new System.Windows.Shapes.Ellipse { Width = 36, Height = 36, Stroke = Brushes.Magenta, StrokeThickness = 3, IsHitTestVisible = false };
            Canvas.SetLeft(ring, mark.At.X * zoom - 18); Canvas.SetTop(ring, mark.At.Y * zoom - 18); Overlay.Children.Add(ring);
        }
        if (movingPoint is int index && SelectedTrace is Trace selected)
            Plot([index==2 && selected.ArcThrough is Pt bend ? bend : selected.Points[index]], Brushes.DarkOrange, false, true, false);
        if (draft.Count > 0)
        {
            if (mode==Mode.Arc && draft.Count==3)
            {
                try
                {
                    var arc=WallArc.Through(draft[0],draft[1],draft[2]);
                    arc.CheckBounds(1000*ratio);
                    Plot(arc.Display(),Brushes.DarkOrange,false,true,false,false);
                    foreach (var p in draft) Plot([p],Brushes.DarkOrange,false,true,false);
                    Hint.Text=$"Curve • {arc.Feet(current.Scales[page]):N2} ft along one face. Finish to set height or Backspace to adjust.";
                }
                catch (ArgumentException ex) { Hint.Text=ex.Message+" Backspace to adjust."; }
                return;
            }
            Plot(draft, Brushes.DarkOrange, false, true, false);
            var last = new Point(draft[^1].X * zoom, draft[^1].Y * zoom);
            rubber = new Polyline { Points = new() { last, last }, Stroke = Brushes.DarkOrange, StrokeThickness = 2, StrokeDashArray = new() { 3, 2 } };
            Overlay.Children.Add(rubber);
        }
    }
    void DrawOpenings(Trace wall)
    {
        if (wall.Id == SelectedTrace?.Id)
        {
            for (int i = 0; i < wall.Points.Length - 1; i++)
            {
                var a = wall.Points[i];
                var b = wall.Points[i + 1];
                var label = new TextBlock { Text = $"S{i + 1}", Background = Brushes.White, Foreground = Brushes.Teal };
                Pt at=wall.Arc()?.At(.12) ?? new Pt(a.X+.12*(b.X-a.X),a.Y+.12*(b.Y-a.Y));
                Canvas.SetLeft(label,at.X*zoom);
                Canvas.SetTop(label,at.Y*zoom);
                Overlay.Children.Add(label);
            }
        }
        foreach (var opening in wall.Openings)
        {
            if (opening.Segment is not int i) continue;
            var a = wall.Points[i];
            var b = wall.Points[i + 1];
            decimal length = wall.SegmentFeet(i, current.Scales[page]);
            if (wall.Arc() is WallArc arc)
            {
                Plot(arc.Display((double)(opening.Offset/length),(double)((opening.Offset+opening.Width)/length)),
                    Brushes.DarkMagenta,false,true,false,false);
                continue;
            }
            Pt At(decimal feet) => new(a.X + (b.X - a.X) * (double)(feet / length),
                                       a.Y + (b.Y - a.Y) * (double)(feet / length));
            Plot([At(opening.Offset), At(opening.Offset + opening.Width)], Brushes.DarkMagenta, false, true, false);
        }
    }
    void Plot(IEnumerable<Pt> pts, Brush colour, bool fill, bool selected, bool dashed, bool handles=true)
    {
        var points = new PointCollection(pts.Select(v => new Point(v.X * zoom, v.Y * zoom)));
        Shape line = fill ? new Polygon { Points = points, Fill = new SolidColorBrush(Color.FromArgb(48, 56, 112, 227)) } : new Polyline { Points = points };
        line.Stroke = colour; line.StrokeThickness = selected ? 4 : 2.5;
        if (dashed) line.StrokeDashArray = new() { 4, 3 };
        Overlay.Children.Add(line);
        if (!handles) return;
        foreach (var v in points)
        {
            var dot = new Ellipse { Width = 8, Height = 8, Fill = colour, Stroke = Brushes.White, StrokeThickness = 1 };
            Canvas.SetLeft(dot, v.X - 4); Canvas.SetTop(dot, v.Y - 4); Overlay.Children.Add(dot);
        }
    }
}
