using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Drywall;

// The 3D model of one page (0.2.3.3 §12): real wall faces, gables, sloped and vaulted planes
// with openings cut out. Drag to rotate, right-drag or Shift-drag to pan, wheel to zoom,
// click to select. "Show on drawing" opens the selected measurement on the plan.
sealed class ModelView : DockPanel
{
    public Scene Scene { get; }
    readonly Viewport3D view = new() { ClipToBounds = true };
    readonly PerspectiveCamera camera = new() { FieldOfView = 45, UpDirection = new(0, 1, 0) };
    readonly ModelVisual3D models = new();
    readonly Dictionary<GeometryModel3D, Face3> faces = new();
    readonly Func<Guid, Color> ink;
    readonly TextBlock info = new() { TextWrapping = TextWrapping.Wrap, Margin = new(0, 6, 0, 6) };
    readonly CheckBox walls = new() { Content = "Walls and gables", IsChecked = true };
    readonly CheckBox ceilings = new() { Content = "Ceilings", IsChecked = true };
    public Face3? Selection { get; private set; }
    // Traces shown when isolated; null shows everything.
    public HashSet<Guid>? Isolated { get; private set; }
    public double Yaw { get; private set; } = 35;
    public double Pitch { get; private set; } = 30;
    public double Distance { get; private set; }
    Point3D target;
    Vector3D pan;
    Point? down; Point last; bool dragged;
    public event Action<Face3>? ShowOnDrawing;

    public static Point3D World(P3 p) { var w = SceneView.World(p); return new(w.X, w.Y, w.Z); }

    public ModelView(Scene scene, Func<Guid, Color> ink)
    {
        Scene = scene; this.ink = ink;
        var side = new StackPanel { Width = 300, Margin = new(8) };
        SetDock(side, Dock.Right);
        Children.Add(side);
        double drawn = scene.Rendered, notDrawn = (double)scene.NotDrawn;
        side.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold,
            Text = $"Drawn {drawn:N2} sq ft" + (notDrawn != 0 ? $" {(notDrawn > 0 ? "+" : "−")} {Math.Abs(notDrawn):N2} not drawn" : "") +
                   $"\nEstimate {scene.Estimate:N2} sq ft • largest difference {scene.WorstDifference:P3}" });
        side.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray, Margin = new(0, 4, 0, 4),
            Text = "Areas are measured from the drawn faces and compared with the estimate. Slope directions the plan does not record are inferred and marked." });
        side.Children.Add(walls); side.Children.Add(ceilings);
        walls.Click += (_, _) => Rebuild(); ceilings.Click += (_, _) => Rebuild();
        Button B(string text, Action act) { var b = new Button { Content = text, Margin = new(0, 3, 0, 0), Padding = new(6, 2, 6, 2) }; b.Click += (_, _) => act(); side.Children.Add(b); return b; }
        B("Isolate room", () => IsolateRoom());
        B("Isolate measurement", () => IsolateTrace());
        B("Show all", () => ShowAll());
        B("Show on drawing", () => { if (Selection != null) ShowOnDrawing?.Invoke(Selection); });
        B("Reset view", () => { Yaw = 35; Pitch = 30; pan = default; Frame(); Place(); });
        side.Children.Add(info);
        var list = new ListBox { Height = 180, FontSize = 11, ItemsSource = scene.Lines.Select(l => $"{l.Kind}: estimate {l.Estimate:N2} • drawn {l.Rendered:N2}" + (l.NotDrawn != 0 ? $" • not drawn {l.NotDrawn:N2}" : "") + $" • {l.Difference:P3}" + (l.Note.Length > 0 ? $"\n   {l.Note}" : "")).Concat(scene.Notes).ToArray() };
        side.Children.Add(list);
        view.Camera = camera;
        view.Children.Add(new ModelVisual3D { Content = new Model3DGroup { Children = { new AmbientLight(Color.FromRgb(90, 90, 90)), new DirectionalLight(Colors.White, new(-0.4, -1, -0.6)), new DirectionalLight(Color.FromRgb(110, 110, 110), new(0.6, 0.3, 0.8)) } } });
        view.Children.Add(models);
        var host = new Border { Background = Brushes.White, Child = view };
        Children.Add(host);
        host.MouseLeftButtonDown += (_, e) => { down = e.GetPosition(view); last = down.Value; dragged = false; host.CaptureMouse(); };
        host.MouseRightButtonDown += (_, e) => { down = e.GetPosition(view); last = down.Value; dragged = true; host.CaptureMouse(); };
        host.MouseMove += (_, e) =>
        {
            if (down == null) return;
            var p = e.GetPosition(view); var d = p - last; last = p;
            if ((p - down.Value).Length > 3) dragged = true;
            if (e.RightButton == MouseButtonState.Pressed || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) Pan(d.X, d.Y);
            else if (e.LeftButton == MouseButtonState.Pressed) Rotate(d.X * .4, d.Y * .4);
        };
        host.MouseLeftButtonUp += (_, e) => { if (!dragged) Select(Pick(e.GetPosition(view))); down = null; host.ReleaseMouseCapture(); };
        host.MouseRightButtonUp += (_, _) => { down = null; host.ReleaseMouseCapture(); };
        host.MouseWheel += (_, e) => Zoom(e.Delta > 0 ? .85 : 1 / .85);
        Rebuild(); Frame(); Place();
    }

    public int Visible => faces.Count;

    void Frame()
    {
        var pts = Scene.Faces.SelectMany(f => f.Outline).Select(World).ToArray();
        if (pts.Length == 0) { target = new(0, 0, 0); Distance = 50; return; }
        target = new(pts.Average(p => p.X), pts.Average(p => p.Y), pts.Average(p => p.Z));
        double r = pts.Max(p => (p - target).Length);
        Distance = Math.Max(10, r / Math.Tan(22.5 * Math.PI / 180) * 1.1);
    }

    void Place()
    {
        var toward = SceneView.Toward(Yaw, Pitch);
        var dir = new Vector3D(toward.X, toward.Y, toward.Z);
        var centre = target + pan;
        camera.Position = centre + dir * Distance;
        camera.LookDirection = -dir * Distance;
        camera.NearPlaneDistance = Math.Max(.05, Distance / 500);
        camera.FarPlaneDistance = Distance * 20;
    }

    public void Rotate(double yaw, double pitch) { Yaw = (Yaw - yaw) % 360; Pitch = Math.Clamp(Pitch + pitch, -85, 89); Place(); }
    public void Zoom(double factor) { Distance = Math.Clamp(Distance * factor, 1, 1e6); Place(); }
    public void Pan(double dx, double dy)
    {
        var look = camera.LookDirection; look.Normalize();
        var right = Vector3D.CrossProduct(look, new Vector3D(0, 1, 0)); right.Normalize();
        var up = Vector3D.CrossProduct(right, look);
        double k = Distance / Math.Max(200, view.ActualHeight);
        pan += -right * dx * k + up * dy * k; Place();
    }

    public void IsolateRoom()
    {
        if (Selection == null) return;
        Isolated = Selection.Room is string room ? Scene.Faces.Where(f => f.Room == room).Select(f => f.Trace).ToHashSet() : [Selection.Trace];
        Rebuild();
    }
    public void IsolateTrace() { if (Selection != null) { Isolated = [Selection.Trace]; Rebuild(); } }
    public void ShowAll() { Isolated = null; Rebuild(); }

    public void Select(Face3? face)
    {
        Selection = face; Rebuild();
        if (face == null) { info.Text = "Click a surface to select it."; return; }
        var line = Scene.Lines.FirstOrDefault(l => l.Trace == face.Trace);
        info.Text = $"{face.Kind} • {face.Room ?? "Manual"} • page {face.Page}" + (face.Strips > 0 ? " • curved" : $" • segment {face.Segment + 1}") +
            $"\nFace {face.Area:N2} sq ft ({face.Sides} side{(face.Sides == 1 ? "" : "s")}, {face.Holes.Length} opening(s) cut)" +
            (line != null ? $"\nMeasurement: estimate {line.Estimate:N2} • drawn {line.Rendered:N2} sq ft" : "") +
            (face.Note.Length > 0 ? "\n" + face.Note : "") + $"\nID {face.Id}";
    }

    public Face3? Pick(Point at)
    {
        Face3? hit = null;
        VisualTreeHelper.HitTest(view, null, r =>
        {
            if (r is RayMeshGeometry3DHitTestResult m && m.ModelHit is GeometryModel3D g && faces.TryGetValue(g, out var f)) { hit = f; return HitTestResultBehavior.Stop; }
            return HitTestResultBehavior.Continue;
        }, new PointHitTestParameters(at));
        return hit;
    }

    // Screen position of a face's centre, for tests and for pointing at a face.
    public Point? ScreenOf(Face3 face)
    {
        var tri = Mesh.Triangles(face);
        if (tri.Length < 3) return null;
        var c = World(new((tri[0].X + tri[1].X + tri[2].X) / 3, (tri[0].Y + tri[1].Y + tri[2].Y) / 3, (tri[0].Z + tri[1].Z + tri[2].Z) / 3));
        var t = models.TransformToAncestor(view);
        return t.TryTransform(c, out var p) ? p : null;
    }

    void Rebuild()
    {
        var group = new Model3DGroup(); faces.Clear();
        foreach (var face in Scene.Faces)
        {
            if (face.Ceiling ? ceilings.IsChecked != true : walls.IsChecked != true) continue;
            if (Isolated != null && !Isolated.Contains(face.Trace)) continue;
            var mesh = new MeshGeometry3D();
            foreach (var p in Mesh.Triangles(face)) { mesh.Positions.Add(World(p)); mesh.TriangleIndices.Add(mesh.Positions.Count - 1); }
            if (mesh.Positions.Count == 0) continue;
            var c = face.Trace == Selection?.Trace ? Color.FromRgb(255, 200, 40) : ink(face.Trace);
            var material = new DiffuseMaterial(new SolidColorBrush(Color.FromArgb(face.Trace == Selection?.Trace ? (byte)255 : (byte)215, c.R, c.G, c.B)));
            var model = new GeometryModel3D(mesh, material) { BackMaterial = material };
            faces[model] = face; group.Children.Add(model);
        }
        models.Content = group;
    }
}

public partial class Main
{
    void RoomPreview(object sender, RoutedEventArgs args) => Guard(() =>
    {
        if (!current.Scales.TryGetValue(page, out var scale)) throw new ArgumentException("Calibrate this page first.");
        var traces = current.Traces.Where(t => t.Page == page).ToList();
        Rules.Require(traces.Count > 0, "Trace walls or ceilings on this page first.");
        var window = new Window { Owner = this, Title = "3D model • page " + page, Width = 1150, Height = 760, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var model = ModelFor(SceneBuilder.Build(traces, scale));
        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "3D model", Content = model });
        tabs.Items.Add(new TabItem { Header = "Sketch", Content = Sketch(traces.Where(t => t.ArcThrough == null).ToList(), scale) });
        window.Content = tabs;
        window.Show();
    });

    ModelView ModelFor(Scene scene)
    {
        var byId = current.Traces.ToDictionary(t => t.Id);
        var model = new ModelView(scene, id => byId.TryGetValue(id, out var t) ? ((SolidColorBrush)HeightInk(t)).Color : Colors.Gray);
        model.ShowOnDrawing += async face => await ShowTrace(face);
        return model;
    }

    // Opens the page of a 3D face, selects its measurement and centres it on screen.
    async Task ShowTrace(Face3 face)
    {
        if (page != face.Page) await Navigate(face.Page);
        if (page != face.Page) return;
        Refresh(face.Trace);
        var t = current.Traces.FirstOrDefault(x => x.Id == face.Trace);
        if (t != null)
        {
            Viewport.UpdateLayout();
            Viewport.ScrollToHorizontalOffset(t.Points.Average(p => p.X) * zoom - Viewport.ViewportWidth / 2);
            Viewport.ScrollToVerticalOffset(t.Points.Average(p => p.Y) * zoom - Viewport.ViewportHeight / 2);
        }
        Draw();
        Activate();
        Status.Text = $"3D selection on page {face.Page}: {face.Kind} • {face.Room ?? "Manual"}.";
    }

    // The 0.2.3.1 rotating sketch, kept as a second tab.
    FrameworkElement Sketch(List<Trace> traces, Calibration scale)
    {
        var dock = new DockPanel();
        var angle = new Slider { Minimum = 0, Maximum = 360, Value = 35, Margin = new(10) };
        DockPanel.SetDock(angle, Dock.Bottom); dock.Children.Add(angle);
        var legend = new TextBlock { Margin = new(10, 4, 10, 0), TextWrapping = TextWrapping.Wrap, Text = "Sketch: walls use their recorded heights and profiles; ceilings are drawn flat at their recorded level, or on the floor if they have none. Curved walls are not shown. Green: locked. Teal: medium or high confidence. Gold: low confidence. Magenta: conflict. Red: missing. Orange: no height source. Blue: entered by hand." };
        DockPanel.SetDock(legend, Dock.Top); dock.Children.Add(legend);
        var canvas = new Canvas { Background = Brushes.White, ClipToBounds = true };
        dock.Children.Add(canvas);
        void Render() => DrawPreview(canvas, traces, scale, angle.Value, Math.Max(canvas.ActualWidth, 400), Math.Max(canvas.ActualHeight, 300));
        angle.ValueChanged += (_, _) => Render();
        canvas.SizeChanged += (_, _) => Render();
        return dock;
    }
}
