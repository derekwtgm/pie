using Drywall;
using System.Security.Cryptography;

static class IrregularPlans
{
    public static async Task Check(string folder)
    {
        await MixedUse(folder);
        using var doc=await Blueprint.Open(output=>{
            using var file=File.OpenRead(Path.Combine(folder,"external-30.pdf"));
            Rules.Require(Convert.ToHexStringLower(SHA256.HashData(file))=="3d48c0bab960a02207591043823c04729c52638ed94cbd876f386d99bc004bd1","Unexpected Oakville drawing revision");
            file.Position=0;
            file.CopyTo(output);
        });
        // Page 5, 17400 mm dimension, page-width coordinates. The reference
        // follows the inside faces of the wall paths (excluding the WC cubicle).
        var scale=new Calibration(new(318.012,132.324),new(586.713,132.324),17.4m/.3048m);
        var raster=await doc.Render(5);
        var seed=new Pt(478,228);
        var standard=BuildingScan.Detect(raster,scale);
        var rooms=BuildingScan.Detect(raster,scale,fineLines:true);
        var target=rooms.Single(r=>r.Contains(seed));
        Console.WriteLine($"Oakville p5 • standard hits {standard.Count(r=>r.Contains(seed))}, fine line hits 1, total proposals {rooms.Count}, overlaps {Footprints.Conflicts(rooms,scale).Count}");
        Rules.Require(!target.Contains(new(504,210)) && !target.Contains(new(450,207)),"Toilet or closet included.");
        // Area from measured outer rectangle less two recesses. Perimeter
        // is unchanged by the two corner cutouts. No detector values used.
        decimal factor=17.4m/.3048m/268.701m;
        decimal reference=(71.607m*45.841m-20.297m*11.582m-20.688m*18.372m)*factor*factor;
        decimal length=2*(71.607m+45.841m)*factor;
        void Verify(string mode,Pt[] points)
        {
            var area=Geometry.Measure(points,true,scale);
            var perimeter=Geometry.Measure([..points,points[0]],false,scale);
            Console.WriteLine($"{mode} • {points.Length} corners • {area:F4} vs {reference:F4} sf • {perimeter:F4} vs {length:F4} ft");
            Rules.Require(points.Length==8 && Math.Abs(area/reference-1)<.01m && Math.Abs(perimeter/length-1)<.01m,
                "Oakville W/C regression");
        }
        Verify("Fine line scan",target.Corners);
        Pt[] sketch=[new(441,214),new(462,213),new(461,202),new(492,202),
            new(493,220),new(513,221),new(513,248),new(442,247)];
        Verify("Guided",GuidedRoom.Fit(raster,sketch,scale,await doc.Vertices(5)).Corners);
    }

    static async Task MixedUse(string folder)
    {
        using var doc=await Blueprint.Open(output=>{
            using var file=File.OpenRead(Path.Combine(folder,"external-14.pdf"));
            Rules.Require(Convert.ToHexStringLower(SHA256.HashData(file))=="fc84c709191cdd99dd281f0a7d4371c6ebd11efd943a040c7506085eba359cca","Unexpected Trafalgar revision");
            file.Position=0;
            file.CopyTo(output);
        });
        // Sheet A.303A at 1:200 on a 36-inch PDF. Compare the trapezoidal
        // 1B+D envelope below the balcony, ignoring the short column jog.
        var scale=new Calibration(new(0,0),new(1000,0),600);
        var raster=await doc.Render(12);
        Pt[] sketch=[new(278,220),new(305,220),new(306,266),new(271,266)];
        var fit=AngledRoom.Fit(raster,sketch,scale);
        decimal area=Geometry.Measure(fit.Corners,true,scale);
        decimal reference=((305.509m-278.333m)+(305.509m-271.296m))/2*(266.389m-220.116m)*.6m*.6m;
        Console.WriteLine($"Trafalgar p12 • guided {area:F4} vs {reference:F4} sf, weakest ink {fit.Support}%");
        Rules.Require(AngledRoom.NeedsAngles(sketch) && Math.Abs(area/reference-1)<.03m &&
            fit.Corners[0].X-fit.Corners[3].X>5,"Shallow angle flattened or inaccurate");
    }
}
