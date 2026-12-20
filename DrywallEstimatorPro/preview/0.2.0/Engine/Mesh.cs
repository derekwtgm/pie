namespace Drywall;

// Turns a 3D face into triangles for display. Planar faces are triangulated in their own plane
// by ear clipping, with each opening bridged into the outline so it shows as a real hole.
// Curved faces are drawn as vertical strips with the openings left out. The checks compare
// the triangle area against the face area, so a hole that is filled or a gap that appears is caught.
public static class Mesh
{
    public static P3[] Triangles(Face3 face)
    {
        if (face.Strips > 0) return Curved(face);
        if (Vertical(face.Outline)) return Slabs(face);
        Rules.Require(face.Holes.Length == 0, "Only wall faces carry openings.");
        var verts = new List<P3>(face.Outline);
        var flat = Flatten(verts, face.Outline);
        return Clip(flat, Enumerable.Range(0, verts.Count).ToList()).Select(i => verts[i]).ToArray();
    }

    public static double Area(P3[] triangles)
    {
        double a = 0;
        for (int i = 0; i + 2 < triangles.Length; i += 3) a += SceneBuilder.Area([triangles[i], triangles[i + 1], triangles[i + 2]]);
        return a;
    }

    static P3[] Curved(Face3 face)
    {
        int n = face.Strips; var o = face.Outline; var tri = new List<P3>();
        P3 Mix(P3 a, P3 b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        for (int i = 0; i < n; i++)
        {
            P3 b0 = o[i], b1 = o[i + 1], t1 = o[2 * n + 1 - (i + 1)], t0 = o[2 * n + 1 - i];
            double s0 = face.Length * i / n, s1 = face.Length * (i + 1) / n, z0 = b0.Z, z1 = t0.Z;
            // The strip is split again at every opening edge inside it, so openings are cut exactly.
            var breaks = face.Cuts.SelectMany(c => new[] { c[0], c[1] }).Where(x => x > s0 && x < s1).Append(s0).Append(s1).Distinct().Order().ToArray();
            for (int k = 0; k + 1 < breaks.Length; k++)
            {
                double u0 = (breaks[k] - s0) / (s1 - s0), u1 = (breaks[k + 1] - s0) / (s1 - s0), mid = (breaks[k] + breaks[k + 1]) / 2;
                P3 lb = Mix(b0, b1, u0), rb = Mix(b0, b1, u1), lt = Mix(t0, t1, u0), rt = Mix(t0, t1, u1);
                var gaps = face.Cuts.Where(c => c[0] <= mid && mid <= c[1]).Select(c => (Lo: Math.Max(z0, c[2]), Hi: Math.Min(z1, c[3]))).Where(g => g.Hi > g.Lo).OrderBy(g => g.Lo).ToList();
                double at = z0;
                foreach (var (lo, hi) in gaps.Append((z1, z1)))
                {
                    if (lo > at)
                    {
                        double a = (at - z0) / (z1 - z0), b = (lo - z0) / (z1 - z0);
                        P3 p00 = Mix(lb, lt, a), p10 = Mix(rb, rt, a), p11 = Mix(rb, rt, b), p01 = Mix(lb, lt, b);
                        tri.AddRange([p00, p10, p11, p00, p11, p01]);
                    }
                    at = Math.Max(at, hi);
                }
            }
        }
        return tri.ToArray();
    }

    static bool Vertical(P3[] outline)
    {
        double nx = 0, ny = 0, nz = 0;
        for (int i = 0; i < outline.Length; i++)
        {
            var a = outline[i]; var b = outline[(i + 1) % outline.Length];
            nx += (a.Y - b.Y) * (a.Z + b.Z); ny += (a.Z - b.Z) * (a.X + b.X); nz += (a.X - b.X) * (a.Y + b.Y);
        }
        return Math.Abs(nz) <= 1e-9 * Math.Sqrt(nx * nx + ny * ny + nz * nz);
    }

    // A vertical wall face with its openings, unrolled to (along, up) and cut into vertical bands at every
    // outline and opening vertex. Within a band every boundary is a straight line, so each band is exact:
    // a few quads between the bottom, the openings and the top.
    static P3[] Slabs(Face3 face)
    {
        var o = face.Outline;
        var origin = o.MinBy(p => (p.Z, 0.0));
        var far = o.MaxBy(p => (p.X - origin.X) * (p.X - origin.X) + (p.Y - origin.Y) * (p.Y - origin.Y));
        double dx = far.X - origin.X, dy = far.Y - origin.Y, len = Math.Sqrt(dx * dx + dy * dy); dx /= len; dy /= len;
        (double S, double Z) U(P3 p) => ((p.X - origin.X) * dx + (p.Y - origin.Y) * dy, p.Z);
        P3 Back(double s, double z) => new(origin.X + dx * s, origin.Y + dy * s, z);
        var outline = o.Select(U).ToArray();
        var holes = face.Holes.Select(h => h.Select(U).ToArray()).ToArray();
        var cuts = outline.Concat(holes.SelectMany(h => h)).Select(p => p.S).Distinct().Order().ToArray();
        var tri = new List<P3>();
        for (int k = 0; k + 1 < cuts.Length; k++)
        {
            double a = cuts[k], b = cuts[k + 1];
            if (b - a < 1e-12) continue;
            double ea = a + (b - a) * 1e-6, eb = b - (b - a) * 1e-6;
            (double Lo, double Hi)? Span((double S, double Z)[] poly, double x)
            {
                double lo = double.MaxValue, hi = double.MinValue;
                for (int i = 0; i < poly.Length; i++)
                {
                    var p = poly[i]; var q = poly[(i + 1) % poly.Length];
                    if ((p.S - x) * (q.S - x) > 0 || p.S == q.S) continue;
                    double z = p.Z + (q.Z - p.Z) * (x - p.S) / (q.S - p.S);
                    lo = Math.Min(lo, z); hi = Math.Max(hi, z);
                }
                return lo <= hi ? (lo, hi) : null;
            }
            // Boundaries are linear within the band: evaluate just inside each side and extend to the band edges.
            double Ext(double va, double vb, double at) => va + (vb - va) * (at - ea) / (eb - ea);
            var fa = Span(outline, ea); var fb = Span(outline, eb);
            if (fa == null || fb == null) continue;
            var inner = holes.Select(h => (A: Span(h, ea), B: Span(h, eb))).Where(h => h.A != null && h.B != null)
                .Select(h => (A: h.A!.Value, B: h.B!.Value)).OrderBy(h => h.A.Lo + h.B.Lo).ToList();
            (double Lo, double Hi) left = fa.Value, right = fb.Value;
            double la = left.Lo, lb = right.Lo;
            foreach (var h in inner.Append((A: (Lo: left.Hi, Hi: left.Hi), B: (Lo: right.Hi, Hi: right.Hi))))
            {
                double ta = h.A.Lo, tb = h.B.Lo;
                if (ta > la + 1e-12 || tb > lb + 1e-12)
                {
                    P3 p00 = Back(a, Ext(la, lb, a)), p10 = Back(b, Ext(la, lb, b)), p11 = Back(b, Ext(ta, tb, b)), p01 = Back(a, Ext(ta, tb, a));
                    tri.AddRange([p00, p10, p11, p00, p11, p01]);
                }
                la = Math.Max(la, h.A.Hi); lb = Math.Max(lb, h.B.Hi);
            }
        }
        return tri.ToArray();
    }

    // Projects onto the axis plane the face is most nearly parallel to, keeping orientation.
    static (double X, double Y)[] Flatten(List<P3> verts, P3[] outline)
    {
        double nx = 0, ny = 0, nz = 0;
        for (int i = 0; i < outline.Length; i++)
        {
            var a = outline[i]; var b = outline[(i + 1) % outline.Length];
            nx += (a.Y - b.Y) * (a.Z + b.Z); ny += (a.Z - b.Z) * (a.X + b.X); nz += (a.X - b.X) * (a.Y + b.Y);
        }
        double ax = Math.Abs(nx), ay = Math.Abs(ny), az = Math.Abs(nz);
        return verts.Select(v => az >= ax && az >= ay ? (v.X, v.Y) : ax >= ay ? (v.Y, v.Z) : (v.Z, v.X)).ToArray();
    }

    static double Signed((double X, double Y)[] p, IList<int> ring)
    {
        double a = 0;
        for (int i = 0; i < ring.Count; i++) { var u = p[ring[i]]; var v = p[ring[(i + 1) % ring.Count]]; a += u.X * v.Y - v.X * u.Y; }
        return a / 2;
    }

    static double Cross((double X, double Y) a, (double X, double Y) b, (double X, double Y) c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    static bool Inside((double X, double Y) p, (double X, double Y) a, (double X, double Y) b, (double X, double Y) c) =>
        Cross(a, b, p) >= -1e-12 && Cross(b, c, p) >= -1e-12 && Cross(c, a, p) >= -1e-12;

    // Ear clipping of a simple polygon (ceiling planes carry no openings).
    public static List<int> Clip((double X, double Y)[] p, List<int> outer)
    {
        if (Signed(p, outer) < 0) outer.Reverse();
        var result = new List<int>(); int guard = 0;
        while (outer.Count > 3 && guard++ < 100000)
        {
            int n = outer.Count, ear = -1;
            for (int i = 0; i < n && ear < 0; i++)
            {
                int ia = outer[(i - 1 + n) % n], ib = outer[i], ic = outer[(i + 1) % n];
                var a = p[ia]; var b = p[ib]; var c = p[ic];
                if (Cross(a, b, c) <= 1e-14) continue;
                bool empty = true;
                for (int j = 0; j < n && empty; j++)
                {
                    int k = outer[j];
                    if (k == ia || k == ib || k == ic) continue;
                    var q = p[k];
                    if (q == a || q == b || q == c) continue;
                    if (Inside(q, a, b, c)) empty = false;
                }
                if (empty) ear = i;
            }
            if (ear < 0)
            {
                // Only collinear or duplicate vertices remain at this step: drop the flattest one.
                ear = Enumerable.Range(0, n).MinBy(i => Math.Abs(Cross(p[outer[(i - 1 + n) % n]], p[outer[i]], p[outer[(i + 1) % n]])));
                outer.RemoveAt(ear); continue;
            }
            result.AddRange([outer[(ear - 1 + n) % n], outer[ear], outer[(ear + 1) % n]]);
            outer.RemoveAt(ear);
        }
        if (outer.Count == 3 && Cross(p[outer[0]], p[outer[1]], p[outer[2]]) > 1e-14) result.AddRange(outer);
        return result;
    }
}
