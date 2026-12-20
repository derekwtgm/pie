namespace Drywall;

// The project as a tree (0.2.3.3 §10): Project › Building › Floor › Suite › Room › Wall › Face › Layer / Opening,
// and Room › Ceiling › Plane, with bulkhead sides and soffits under the ceiling of their room.
// Every Id is built only from saved values (the project and trace GUIDs and indices within a trace),
// so a node keeps its Id across saves; nothing new is stored in the database.
// What the saved project cannot say is shown as such: one building per project, a floor per drawing
// page, a suite only when the room name carries one (Suite, Unit, Apt, TH ...).
public record Node(string Id, string Kind, string Name, decimal Area, Node[] Children, Guid? Trace = null)
{
    public IEnumerable<Node> All() => Children.SelectMany(c => c.All()).Prepend(this);
    public override string ToString() => $"{Kind}: {Name}" + (Area > 0 ? $" • {Area:N2} sq ft" : "");
}

public static class Hierarchy
{
    public const string ProjectKind = "Project", Building = "Building", Floor = "Floor", Suite = "Suite", Room = "Room",
        Wall = "Wall", Face = "Face", Layer = "Layer", Opening = "Opening", Ceiling = "Ceiling", Plane = "Plane",
        Bulkhead = "Bulkhead", Soffit = "Soffit";

    public static Node Build(Project p)
    {
        var names = p.Catalogue.Select(b => b.Name).Prepend("Project default board").ToArray();
        string pid = $"{p.Id:N}";
        string bid = pid + "/building-1";
        var floors = p.Traces.Where(t => p.Scales.ContainsKey(t.Page)).GroupBy(t => t.Page).OrderBy(g => g.Key).Select(fg =>
        {
            string fid = $"{bid}/page-{fg.Key}";
            var suites = fg.GroupBy(t => SuiteOf(t.ScannedRoom)).OrderBy(g => g.Key, StringComparer.Ordinal).Select(sg =>
            {
                string sid = $"{fid}/suite-{Slug(sg.Key)}";
                var rooms = sg.GroupBy(t => t.ScannedRoom ?? "Unassigned").OrderBy(g => g.Key, StringComparer.Ordinal).Select(rg =>
                {
                    string rid = $"{sid}/room-{Slug(rg.Key)}";
                    var scale = p.Scales[fg.Key];
                    var kids = new List<Node>();
                    var lids = rg.Where(t => t.Ceiling).ToArray();
                    var hung = rg.Where(t => !t.Ceiling && SurfaceKind.Of(t) is SurfaceKind.BulkheadSide).ToArray();
                    foreach (var t in rg.Where(t => !t.Ceiling && SurfaceKind.Of(t) is not SurfaceKind.BulkheadSide))
                        kids.Add(WallNode(rid, t, scale, names));
                    if (lids.Length > 0 || hung.Length > 0)
                    {
                        string cid = $"{rid}/ceiling";
                        var planes = lids.Select(t =>
                        {
                            string kind = SurfaceKind.Of(t) switch { SurfaceKind.Bulkhead => Bulkhead, SurfaceKind.Soffit => Soffit, _ => Plane };
                            string id = $"{cid}/{t.Id:N}";
                            return new Node(id, kind, $"{SurfaceKind.Of(t)}" + (t.CeilingLevel is decimal lv ? $" at {lv:0.##} ft" : " (no level)") + (t.RisePer12 > 0 ? $", {t.RisePer12:0.##}/12" : ""),
                                t.Quantify(scale).Ceiling, Layers(id, "A", t.FaceA, names), t.Id);
                        }).Concat(hung.Select(t => WallNode(cid, t, scale, names) with { Kind = Bulkhead })).ToArray();
                        kids.Add(new(cid, Ceiling, "Ceiling", planes.Sum(x => x.Area), planes));
                    }
                    return new Node(rid, Room, rg.Key, kids.Sum(k => k.Area), kids.ToArray());
                }).ToArray();
                return new Node(sid, Suite, sg.Key, rooms.Sum(r => r.Area), rooms);
            }).ToArray();
            return new Node(fid, Floor, $"Page {fg.Key}", suites.Sum(s => s.Area), suites);
        }).ToArray();
        var building = new Node(bid, Building, "Building 1 (one building per project)", floors.Sum(f => f.Area), floors);
        return new Node(pid, ProjectKind, p.Name, building.Area, [building]);
    }

    static Node WallNode(string parent, Trace t, Calibration scale, string[] names)
    {
        string id = $"{parent}/{t.Id:N}";
        var m = t.Quantify(scale);
        int segments = t.ArcThrough != null ? 1 : t.Points.Length - 1;
        var faces = new List<Node>();
        // Net area per side, split between the boarded faces of the run.
        foreach (var side in t.Sides == 2 ? new[] { "A", "B" } : ["A"])
        {
            string fid = $"{id}/face-{side}";
            var kids = Layers(fid, side, side == "A" ? t.FaceA : t.FaceB, names).ToList();
            kids.AddRange(t.Openings.Select((o, i) => new Node($"{fid}/opening-{i + 1}", Opening,
                $"{o.Count} × {o.Width:0.##} × {o.Height:0.##} ft" + (o.Segment is int s ? $" on segment {s + 1} at {o.Offset:0.##} ft" : " (no position)"), 0, [])));
            faces.Add(new(fid, Face, $"Face {side} ({segments} segment{(segments == 1 ? "" : "s")})", m.Net / t.Sides, kids.ToArray(), t.Id));
        }
        return new(id, Wall, $"{SurfaceKind.Of(t)} {m.Length:N2} ft × {t.Height:0.##} ft", m.Net, faces.ToArray(), t.Id);
    }

    static Node[] Layers(string parent, string side, int[] layers, string[] names) =>
        layers.Select((b, i) => new Node($"{parent}/layer-{i + 1}", Layer, b >= 0 && b < names.Length ? names[b] : $"board {b}", 0, [])).ToArray();

    // The suite in a room name (HeightResolver's rule: Suite, Unit, Apt, Townhouse, TH, Dwelling, Building), or "No suite".
    public static string SuiteOf(string? room) =>
        room == null ? "No suite" : HeightResolver.Identity(room).Units is { Length: > 0 } u ? string.Join(" / ", u) : "No suite";

    // Readable and unique: two names that read alike ("Bed 1", "BED-1") still get different Ids.
    static string Slug(string s)
    {
        string text = new string(s.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(s)))[..6].ToLowerInvariant();
        return (text.Length > 0 ? text : "none") + "-" + hash;
    }
}
