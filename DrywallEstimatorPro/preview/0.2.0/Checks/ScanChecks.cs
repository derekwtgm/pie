using Drywall;
using System.Security.Cryptography;

static class ScanChecks
{
    // Independent spot locations in 1,000 units per sheet width. These
    // annotations are used for scoring only and never enter detection.
    record Target(string Name, double X, double Y, decimal? Reference = null);

    static bool Contains(Space room, Target target)
    {
        bool inside = false;
        var points = room.Corners;
        for (int i = 0; i < points.Length; i++)
        {
            var a = points[i];
            var b = points[(i+1)%points.Length];
            if ((a.Y > target.Y) != (b.Y > target.Y) && a.X + (target.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y) > target.X) inside = !inside;
        }
        return inside;
    }

    public static async Task Run(string folder)
    {
        async Task Score(string file, string hash, int page, int width, double perFoot, params Target[] targets)
        {
            using var doc = await Blueprint.Open(stream =>
            {
                using var input = File.OpenRead(Path.Combine(folder,file+".pdf"));
                Rules.Require(Convert.ToHexString(SHA256.HashData(input)).Equals(hash,StringComparison.OrdinalIgnoreCase),
                    $"Check revision of {file}.pdf");
                input.Position = 0;
                input.CopyTo(stream);
            });
            var raster = await doc.Render(page);
            var scale = new Calibration(new(0,0),new(1000*perFoot/width,0),1);
            var rooms = BuildingScan.Detect(raster,scale);
            var labels = doc.RoomLabels(page,rooms,raster.Ratio);
            var matched = targets.Select(t=>rooms.Where(r=>Contains(r,t)).ToArray()).ToArray();
            var unused = rooms.Count(r=>!targets.Any(t=>Contains(r,t)));
            int merged = rooms.Count(r=>targets.Count(t=>Contains(r,t))>1);
            Console.WriteLine($"{file} p{page} | {rooms.Count} candidates | {targets.Length} anchors | {matched.Count(x=>x.Length==0)} missed | {unused} extra | {merged} merged");
            foreach (var (target, matches) in targets.Zip(matched))
            {
                var room = matches.FirstOrDefault();
                if (room == null) { Console.WriteLine($"  MISS {target.Name}"); continue; }
                var index = rooms.IndexOf(room);
                if(target.Reference is decimal truth) Console.Error.WriteLine(FormattableString.Invariant($"{file},{page},{target.Name},{truth:F6},{room.Area:F6},{Math.Abs(room.Area-truth):F6},{Math.Abs(room.Area/truth-1)*100:F6}"));
                Console.WriteLine($"  {target.Name} -> #{index+1} {labels[index]} {room.Area:F2} sf {room.Gaps.Length} gaps");
                if (target.Reference is decimal value)
                {
                    decimal delta = (room.Area/value - 1)*100;
                    Console.WriteLine($"  reference {value:F2} sf | difference {delta:F2}%");
                    Rules.Require(Math.Abs(delta)<(target.Name=="West bed" ? 1 : target.Name is "Middle bed" or "East bed" ? 2 : 6), "Reference area regression.");
                }
            }
            if (file=="bc" && page==61)
            {
                var east=rooms.Single(r=>r.Contains(new(745,910)));
                // Keep the original rectangular core check separately.
                // The full east bedroom includes the east entry beside the closet.
                var corner=east.Corners.Where(p=>p.Y>800).Min(p=>p.Y);
                var core=Footprints.Intersection(east.Corners,
                    [new(680,corner),new(800,corner),new(800,960),new(680,960)],scale);
                Console.WriteLine($"  East bed rectangular core {core:F3} sf vs 106.492 sf");
                Rules.Require(Math.Abs(core/106.492m-1)<.02m,"Original bedroom core regression");
                foreach (double x in new[]{430d,589d,782d})
                    Rules.Require(rooms.Single(r=>r.Contains(new(x,790))) is { RepairedEntry:true } room &&
                        room.Contains(new(x,895)),"Missing or misassigned bedroom entry.");
                Rules.Require(!rooms.Single(r=>r.Contains(new(505,731))).RepairedEntry,"Study claimed west entry.");
            }
            Rules.Require(matched.All(x=>x.Length==1) && merged==0, "Room coverage regression.");
            Rules.Require(unused <= (page==61 ? 5 : file=="set0" ? 1 : 0), "Unexpected extra candidates.");
            Rules.Require(rooms.All(r=>r.Corners.Min(p=>p.X)>450) || file=="bc", "Unexpected roof-side candidate.");
            var selected = rooms.Select((r,i)=>new RoomSelection(page,$"Room {i+1}",r,8,0,0,[])).ToArray();
            var project = new Project {Name="Scan check",Drawing="test.pdf",Pages=doc.Count}.Calibrate(page,scale);
            var batch = BuildingTakeoff.Apply(project,selected);
            Rules.Require(batch.Calculate().Area.Ceiling==rooms.Sum(r=>r.Area),"Area mismatch after conversion.");
        }
        await Score("set0","1fc707f556eae5f33d3b528c32d156195609dcc019bdc686e0f7b5679093f09e",9,2592,18,
            new("Bed 1",640,115),new("Bed 2",640,340),new("Living/kitchen",650,260),
            new("West bath",640,170, (5m+2m/12)*(8m+2.5m/12)),new("East bath",680,170,5*(8m+2.5m/12)));
        await Score("set1","fbefb5fc7a81006f0e83fad9e95b5eb953a4f663166c18c6549c5891ce35f57a",10,2592,18,
            new("Bed 3",535,110),new("Bed 2",640,110),new("Bed 1",760,110),new("Living/kitchen",730,340),
            new("West bath",742,207,(5+2m/12)*8.25m),new("East bath",778,207,(5+2m/12)*8.25m),new("Hall",651,155));
        await Score("set2","74a11788e57c8ac22da5d53f85a07f910d59f68fd5301a7c0dc87fb2631b81bb",2,2592,18,
            new("Bed 1",630,438),new("Bed 2",610,295),new("Living/kitchen",788,330,439),
            new("Bath 1",604,368),new("Bath 2",683,265),new("Hall",698,340));
        await Score("river","c1cb4c752d7ac1f1fc94949f24921e38870c5da2f838963276d92b3756babef5",9,2592,18,
            new("Bedroom",660,165),new("Bath",595,151,62.5m*102/144),new("Living/kitchen",665,331));
        const string bc="b65ffb85a9751539909605e09337ca40c5cead75041e406d8ac3509ed97da29a";
        await Score("bc",bc,56,612,6.912,new("Bedroom",520,510,181.722m),new("Bath",420,513),new("Living/kitchen",450,673,335.51m));
        await Score("bc",bc,61,612,242.35/35,new("Living/kitchen",470,455),new("Garage",685,498),new("Ground bath",548,332),
            new("West bed",458,890,171.596m),new("Middle bed",625,900,121.233m),new("East bed",745,910,124.682m),
            new("West bath",525,800),new("East bath",685,800),new("Study",505,731));
    }
}
