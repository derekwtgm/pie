namespace Drywall;

public record RoomSelection(int Page, string Name, Space Room, decimal Height,
    int WallBoard, int CeilingBoard, Opening[] Openings)
{
    // The wall height was entered for this room in the scan review, not left at the typical height.
    public bool HeightTyped { get; init; }
}

public record Partition(int First, int Second, int EdgeA, int EdgeB, decimal Length);

public static class BuildingTakeoff
{
    // Opposing parallel room faces may describe the same partition. Both faces
    // need board. Pair the overlap only, leaving the unmatched ends separate.
    public static List<Partition> Shared(IReadOnlyList<Space> rooms, Calibration scale)
    {
        var result = new List<Partition>();
        for (int i = 0; i < rooms.Count; i++)
        for (int j = i + 1; j < rooms.Count; j++)
        {
            var first = rooms[i].Corners;
            var second = rooms[j].Corners;
            for (int u = 0; u < first.Length; u++)
            for (int v = 0; v < second.Length; v++)
            {
                Pt a = first[u], b = first[(u + 1) % first.Length];
                Pt c = second[v], d = second[(v + 1) % second.Length];
                double run=a.Distance(b), opposite=c.Distance(d);
                if(run<=0 || opposite<=0) continue;
                double x=(b.X-a.X)/run, y=(b.Y-a.Y)/run;
                double Along(Pt p)=>(p.X-a.X)*x+(p.Y-a.Y)*y;
                double Normal(Pt p)=>(p.X-a.X)*y-(p.Y-a.Y)*x;
                // Scanner outlines wind clockwise in screen coordinates.
                if(Math.Abs(Normal(c)-Normal(d))>1e-6*opposite || Along(c)<=Along(d)) continue;
                if(Normal(c)<-1e-6 || Normal(c)*(double)scale.Factor>1.25) continue;
                double start=Math.Max(0,Along(d)), end=Math.Min(run,Along(c));
                decimal length=decimal.Round((decimal)(end-start)*scale.Factor,8);
                if (length >= 1) result.Add(new(i, j, u, v, length));
            }
        }
        return result;
    }

    // Only mirror confirmed openings that fit completely on the opposite
    // segment. A different overlapping entry must be reconciled in review.
    public static RoomSelection[] Mirror(RoomSelection[] selected, Calibration scale)
    {
        var result = selected.ToArray();
        foreach (var pair in Shared(selected.Select(s => s.Room).ToArray(), scale))
        {
            void Copy(int from, int to, int first, int second)
            {
                var source = selected[from];
                var target = result[to];
                if (source.Page != target.Page || source.WallBoard < 0 || target.WallBoard < 0) return;
                var a = source.Room.Corners[first];
                var b = target.Room.Corners[second];
                var c = target.Room.Corners[(second + 1) % target.Room.Corners.Length];
                decimal distance = (decimal)(((a.X-b.X)*(c.X-b.X)+(a.Y-b.Y)*(c.Y-b.Y))/b.Distance(c))*scale.Factor;
                decimal length = (decimal)b.Distance(c)*scale.Factor;
                foreach (var gap in source.Openings.Where(o => o.Segment == first))
                {
                    decimal offset = decimal.Round(distance - gap.Offset - gap.Width, 6);
                    if (offset < 0 || offset + gap.Width > length) continue;
                    var mate = gap with { Segment = second, Offset = offset, ReturnDepth = 0 };
                    var prior = target.Openings.FirstOrDefault(o => o.Segment == second && Math.Abs(o.Offset-offset) < .25m);
                    if (prior != null)
                    {
                        Rules.Require(Math.Abs(prior.Width - mate.Width) < .25m && prior.Height == mate.Height && prior.Sill == mate.Sill && prior.Shape==mate.Shape &&
                            prior.DeductMinimum == mate.DeductMinimum && !(prior.ReturnDepth>0 && gap.ReturnDepth>0),
                            "Conflicting shared openings. Confirm one face only or turn off mirroring.");
                        continue;
                    }
                    target = target with { Openings = [..target.Openings, mate] };
                }
                result[to] = target;
            }
            Copy(pair.First,pair.Second,pair.EdgeA,pair.EdgeB);
            Copy(pair.Second,pair.First,pair.EdgeB,pair.EdgeA);
        }
        return result;
    }

    public static Project Apply(Project project, IReadOnlyList<RoomSelection> selected)
    {
        Rules.Require(selected.Count > 0, "Select at least one room.");
        Footprints.Validate(project, selected);
        var pages = selected.Select(s => s.Page).ToHashSet();
        Rules.Require(!project.Traces.Any(t => pages.Contains(t.Page) && t.ScannedRoom == null),
            "These pages contain manual measurements. Use a separate project to avoid double counting.");
        Rules.Require(!project.Traces.Any(t => pages.Contains(t.Page) && t.Locked),
            "These pages contain locked heights. Saving the scan would replace them: unlock them first or use a separate project.");
        var traces = project.Traces.Where(t => !pages.Contains(t.Page)).ToList();
        foreach (var item in selected)
        {
            Rules.Require(item.WallBoard >= 0 || item.CeilingBoard >= 0, "Choose walls, ceilings or both.");
            var points = item.Room.Corners;
            if (item.WallBoard >= 0)
                traces.Add(new Trace(Guid.NewGuid(), item.Page, false, [.. points, points[0]], item.Height, 1, item.Openings)
                    { FaceA = [item.WallBoard], ScannedRoom = item.Name, HeightSource = item.HeightTyped ? "Manual" : null });
            if (item.CeilingBoard >= 0)
                traces.Add(new Trace(Guid.NewGuid(), item.Page, true, points.ToArray(), 0, 1, [])
                    { FaceA = [item.CeilingBoard], ScannedRoom = item.Name });
        }
        var result = project with { Traces = traces.ToArray() };
        result.Calculate();
        return result;
    }
}
