namespace Drywall;

// The 3D model of a page (0.2.3.3 §12): every wall face, gable, bulkhead side and ceiling
// plane as a real 3D polygon in feet, with placed openings cut out. Areas are measured
// from the 3D polygons themselves (Newell's method) and then reconciled against what the
// estimate charges, so a difference between the picture and the price is reported, never hidden.
public readonly record struct P3(double X, double Y, double Z)
{
    public static P3 operator -(P3 a, P3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
}

// One drawn surface. Id is persistent: it is built from the trace's saved GUID and the
// segment index, so the same face keeps its Id across saves and sessions.
public record Face3(string Id, Guid Trace, int Page, string Kind, int Segment, P3[] Outline, P3[][] Holes,
    int Sides, int HoleCopies, double Area, string? Room, string Note)
{
    // A curved wall face: Outline holds Strips+1 bottom samples then the top samples in reverse,
    // Length is its length in feet, and Cuts are its holes unrolled along it as [from, to, bottom, top] in feet.
    public int Strips { get; init; }
    public double Length { get; init; }
    public double[][] Cuts { get; init; } = [];
    // Drawn from a ceiling measurement, whatever surface type was chosen for it.
    public bool Ceiling { get; init; }
}

// How the 3D window looks at the model. The page runs right and down and heights go up; the window's
// space runs right, up and toward the viewer. So down the page becomes toward the viewer: the other sign
// would show the building as its mirror image.
public static class SceneView
{
    public static P3 World(P3 p) => new(p.X, p.Z, p.Y);
    // From the building toward the camera, for a turn and a tilt in degrees.
    public static P3 Toward(double yaw, double pitch)
    {
        double y = yaw * Math.PI / 180, t = pitch * Math.PI / 180;
        return new(Math.Cos(t) * Math.Sin(y), Math.Sin(t), Math.Cos(t) * Math.Cos(y));
    }
}

// Per measurement: the estimate's area, the area of the drawn 3D faces, and what the
// estimate counts that the model cannot draw (returns, openings with no position).
public record Reconciliation(Guid Trace, string Kind, decimal Estimate, double Rendered, decimal NotDrawn, string Note)
{
    // Relative difference once the parts that cannot be drawn are accounted for.
    public double Difference => Estimate == 0 ? Math.Abs(Rendered) : Math.Abs(Rendered + (double)NotDrawn - (double)Estimate) / (double)Estimate;
}

public record Scene(Face3[] Faces, Reconciliation[] Lines, string[] Notes)
{
    public double Rendered => Faces.Sum(f => f.Area);
    public decimal Estimate => Lines.Sum(l => l.Estimate);
    public decimal NotDrawn => Lines.Sum(l => l.NotDrawn);
    public double WorstDifference => Lines.Length == 0 ? 0 : Lines.Max(l => l.Difference);
}

public static class SceneBuilder
{
    // Area of a planar 3D polygon (Newell's method).
    public static double Area(IReadOnlyList<P3> poly)
    {
        double x = 0, y = 0, z = 0;
        for (int i = 0; i < poly.Count; i++)
        {
            var a = poly[i]; var b = poly[(i + 1) % poly.Count];
            x += (a.Y - b.Y) * (a.Z + b.Z);
            y += (a.Z - b.Z) * (a.X + b.X);
            z += (a.X - b.X) * (a.Y + b.Y);
        }
        return Math.Sqrt(x * x + y * y + z * z) / 2;
    }

    public static Scene Build(Project project, int page) =>
        project.Scales.TryGetValue(page, out var scale) ? Build(project.Traces.Where(t => t.Page == page).ToArray(), scale) : new([], [], ["Page not calibrated."]);

    public static Scene Build(IReadOnlyList<Trace> traces, Calibration scale)
    {
        double f = (double)scale.Factor;
        var faces = new List<Face3>(); var lines = new List<Reconciliation>(); var notes = new List<string>();
        double fallback = traces.Where(t => !t.Ceiling).Select(t => (double)t.Height).DefaultIfEmpty(8).Max();
        foreach (var t in traces)
        {
            Measure m;
            try { m = t.Quantify(scale); }
            catch (ArgumentException e) { notes.Add($"{Name(t)} not drawn: {e.Message}"); continue; }
            if (t.Ceiling)
            {
                var plane = Plane(t, traces, f, fallback, out string note);
                double area = Area(plane);
                faces.Add(new($"{t.Id:N}/plane", t.Id, t.Page, SurfaceKind.Of(t), 0, plane, [], 1, 0, area, t.ScannedRoom, note) { Ceiling = true });
                lines.Add(new(t.Id, SurfaceKind.Of(t), m.Ceiling, area, 0, note));
                continue;
            }
            double rendered = 0; decimal notDrawn = m.Returns; var why = new List<string>();
            if (m.Returns > 0) why.Add($"returns {m.Returns:0.##} sf counted, not drawn");
            double baseZ = (double)(t.CeilingLevel ?? 0);
            if (t.Arc() is WallArc arc)
            {
                // Sampled finely: the drawn chord area is within 1e-6 of the analytical arc length.
                int n = Math.Max(8, (int)Math.Ceiling(Math.Abs(arc.Sweep) * 256));
                double h = (double)t.Height;
                var face = new List<P3>();
                for (int i = 0; i <= n; i++) { var p = arc.At((double)i / n); face.Add(new(p.X * f, p.Y * f, baseZ)); }
                for (int i = n; i >= 0; i--) { var p = arc.At((double)i / n); face.Add(new(p.X * f, p.Y * f, baseZ + h)); }
                var holes = new List<(P3[] Hole, int Copies)>();
                double len = (double)arc.Feet(scale);
                var cuts = new List<double[]>();
                foreach (var o in t.Openings)
                {
                    bool deducted = o.AreaPerOpening() >= o.DeductMinimum;
                    if (o.Segment == null)
                    {
                        if (deducted) { notDrawn -= o.AreaPerOpening() * o.Count * t.Sides; why.Add($"{o.Count} × {o.Width:0.##}×{o.Height:0.##} ft opening deducted, no position to draw"); }
                        continue;
                    }
                    Hole(o, len, s => { var p = arc.At(s / len); return (p.X * f, p.Y * f); }, baseZ, holes, ref notDrawn, why, t.Sides);
                    if (deducted)
                    {
                        double z0 = baseZ + (o.Shape == OpeningShape.FullHeight ? 0 : (double)o.Sill);
                        cuts.Add([(double)o.Offset, (double)(o.Offset + o.Width), z0, z0 + (double)o.Height]);
                    }
                }
                // A curved face is not planar: its area is the sum of the drawn strips between samples,
                // less each placed hole measured unrolled along the curve (its estimate area × count).
                double strips = 0;
                for (int i = 0; i < n; i++) strips += Area([face[i], face[i + 1], face[2 * n + 1 - (i + 1)], face[2 * n + 1 - i]]);
                double cut = t.Openings.Where(o => o.Segment != null && o.AreaPerOpening() >= o.DeductMinimum).Sum(o => (double)o.AreaPerOpening() * o.Count);
                rendered += AddFace(faces, t, 0, face.ToArray(), holes, Name(t), strips - cut);
                faces[^1] = faces[^1] with { Strips = n, Length = len, Cuts = cuts.ToArray() };
            }
            else
            {
                for (int i = 0; i + 1 < t.Points.Length; i++)
                {
                    var p = t.Points[i]; var q = t.Points[i + 1];
                    var outline = new[] { new P3(p.X * f, p.Y * f, baseZ), new P3(q.X * f, q.Y * f, baseZ),
                        new P3(q.X * f, q.Y * f, baseZ + (double)t.At(i + 1)), new P3(p.X * f, p.Y * f, baseZ + (double)t.At(i)) };
                    if (t.At(i) == 0) outline = [outline[0], outline[1], outline[2]];
                    else if (t.At(i + 1) == 0) outline = [outline[0], outline[1], outline[3]];
                    double len = p.Distance(q) * f;
                    var holes = new List<(P3[] Hole, int Copies)>();
                    int seg = i;
                    foreach (var o in t.Openings.Where(o => o.Segment == seg))
                        Hole(o, len, s => (p.X * f + (q.X - p.X) * f * s / len, p.Y * f + (q.Y - p.Y) * f * s / len), baseZ, holes, ref notDrawn, why, t.Sides);
                    rendered += AddFace(faces, t, i, outline, holes, Name(t));
                }
                // An opening with no segment has a size but no position: deducted in the estimate, not drawn.
                foreach (var o in t.Openings.Where(o => o.Segment == null))
                    if (o.AreaPerOpening() >= o.DeductMinimum)
                    {
                        notDrawn -= o.AreaPerOpening() * o.Count * t.Sides;
                        why.Add($"{o.Count} × {o.Width:0.##}×{o.Height:0.##} ft opening deducted, no position to draw");
                    }
            }
            lines.Add(new(t.Id, SurfaceKind.Of(t), m.Net, rendered, notDrawn, string.Join("; ", why)));
        }
        return new(faces.ToArray(), lines.ToArray(), notes.ToArray());
    }

    static string Name(Trace t) => (t.ScannedRoom ?? "Manual") + " • " + SurfaceKind.Of(t);

    static double AddFace(List<Face3> faces, Trace t, int segment, P3[] outline, List<(P3[] Hole, int Copies)> holes, string room, double? curved = null)
    {
        // Area per face × faces boarded, less each cut opening × its count.
        double area = (curved ?? Area(outline) - holes.Sum(h => Area(h.Hole) * h.Copies)) * t.Sides;
        int copies = holes.Sum(h => h.Copies - 1);
        string note = copies > 0 ? $"{copies} identical opening(s) at the same position drawn once, deducted each" : "";
        faces.Add(new($"{t.Id:N}/s{segment}", t.Id, t.Page, SurfaceKind.Of(t), segment, outline, holes.Select(h => h.Hole).ToArray(),
            t.Sides, holes.Sum(h => h.Copies), area, t.ScannedRoom, note));
        return area;
    }

    // Cuts a placed opening; one below the deduction minimum is left uncut, as the estimate does.
    static void Hole(Opening o, double length, Func<double, (double X, double Y)> along, double baseZ,
        List<(P3[] Hole, int Copies)> holes, ref decimal notDrawn, List<string> why, int sides)
    {
        if (o.AreaPerOpening() < o.DeductMinimum) { why.Add($"{o.Width:0.##}×{o.Height:0.##} ft opening below the deduction minimum, not cut"); return; }
        double a = (double)o.Offset, w = (double)o.Width, bottom = baseZ + (double)o.Sill, top = bottom + (double)o.Height;
        if (o.Shape == OpeningShape.FullHeight) { bottom = baseZ; }
        P3 At(double s, double z) { var (x, y) = along(Math.Clamp(s, 0, length)); return new(x, y, z); }
        var hole = new List<P3> { At(a, bottom), At(a + w, bottom) };
        if (o.Shape == OpeningShape.RoundHead)
        {
            double spring = top - w / 2;
            hole.Add(At(a + w, spring));
            const int n = 256; // half circle; polygon area within 0.01% of πr²/2
            for (int i = 1; i < n; i++)
            {
                double th = Math.PI * i / n;
                hole.Add(At(a + w / 2 + w / 2 * Math.Cos(th), spring + w / 2 * Math.Sin(th)));
            }
            hole.Add(At(a, spring));
        }
        else { hole.Add(At(a + w, top)); hole.Add(At(a, top)); }
        holes.Add((hole.ToArray(), o.Count));
    }

    // A flat ceiling sits at its level. A sloped plane rises at its pitch away from its low edge:
    // where it shares an edge with another sloped plane (a vault), that edge is the ridge;
    // otherwise the longest edge is taken as the eave. The plan does not record the slope's direction,
    // so the direction is shown as inferred. The area is the same for any direction.
    static P3[] Plane(Trace t, IReadOnlyList<Trace> all, double f, double fallback, out string note)
    {
        double level = (double)(t.CeilingLevel ?? 0);
        note = t.CeilingLevel == null ? $"No ceiling level; drawn at the highest wall top ({fallback:0.##} ft)" : "";
        if (t.CeilingLevel == null) level = fallback;
        var pts = t.Points;
        if (t.RisePer12 == 0) return pts.Select(p => new P3(p.X * f, p.Y * f, level)).ToArray();
        double s = (double)t.RisePer12 / 12;
        int n = pts.Length, ridge = -1, longest = 0;
        for (int i = 0; i < n; i++)
        {
            var a = pts[i]; var b = pts[(i + 1) % n];
            if (a.Distance(b) > pts[longest].Distance(pts[(longest + 1) % n])) longest = i;
            if (ridge < 0 && all.Any(o => o.Id != t.Id && o.Ceiling && o.RisePer12 > 0 && o.Page == t.Page && Shares(o.Points, a, b))) ridge = i;
        }
        int edge = ridge >= 0 ? ridge : longest;
        var e0 = pts[edge]; var e1 = pts[(edge + 1) % n];
        double ex = e1.X - e0.X, ey = e1.Y - e0.Y, el = Math.Sqrt(ex * ex + ey * ey);
        double Dist(Pt p) => Math.Abs((p.X - e0.X) * ey - (p.Y - e0.Y) * ex) / el * f;
        double far = pts.Max(Dist);
        note = (note.Length > 0 ? note + "; " : "") + (ridge >= 0 ? "Rises to the shared ridge (inferred)" : "Rises away from its longest edge (direction inferred)");
        return pts.Select(p => new P3(p.X * f, p.Y * f, level + s * (ridge >= 0 ? far - Dist(p) : Dist(p)))).ToArray();
    }

    static bool Shares(Pt[] poly, Pt a, Pt b)
    {
        bool Near(Pt x, Pt y) => x.Distance(y) < 1e-6;
        for (int i = 0; i < poly.Length; i++)
        {
            var c = poly[i]; var d = poly[(i + 1) % poly.Length];
            if (Near(c, a) && Near(d, b) || Near(c, b) && Near(d, a)) return true;
        }
        return false;
    }
}
