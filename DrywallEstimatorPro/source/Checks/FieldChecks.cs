using Drywall;
using System.Security.Cryptography;

static class FieldChecks
{
    public static async Task Run(string folder)
    {
        async Task<Blueprint> Open(string name, string digest)
        {
            return await Blueprint.Open(s =>
            {
                using var file = File.OpenRead(Path.Combine(folder, name));
                Rules.Require(Convert.ToHexString(SHA256.HashData(file)).Equals(digest, StringComparison.OrdinalIgnoreCase),
                    "Unexpected reference PDF revision: " + name);
                file.Position = 0;
                file.CopyTo(s);
            });
        }
        using var bc = await Open("bc.pdf", "b65ffb85a9751539909605e09337ca40c5cead75041e406d8ac3509ed97da29a");
        using var river = await Open("river.pdf", "c1cb4c752d7ac1f1fc94949f24921e38870c5da2f838963276d92b3756babef5");
        async Task Check(Blueprint plan, int page, string label, double width, decimal span, double reference,
            double expected, Pt seed, params Pt[] sketch)
        {
            Pt Normalize(Pt p) => new(p.X * 1000 / width, p.Y * 1000 / width);
            var calibration = new Calibration(new(0,0), Normalize(new(reference,0)), span);
            var raster = await plan.Render(page);
            var vertices = await plan.Vertices(page);
            try
            {
                var auto = RoomFinder.Find(raster, Normalize(seed));
                Console.WriteLine($"One-click area {Geometry.Measure(auto.Corners, true, calibration):F2}");
            }
            catch (ArgumentException ex) { Console.WriteLine("One-click declined: " + ex.Message); }
            var fit = GuidedRoom.Fit(raster, sketch.Select(Normalize).ToArray(), calibration, vertices);
            var area = Geometry.Measure(fit.Corners, true, calibration);
            double error = 100 * ((double)area / expected - 1);
            Console.WriteLine($"{label} | reference {expected:F3} | guided {area:F3} | error {error:F3}% | ink {fit.Support}%");
            Rules.Require(Math.Abs(error) < (plan == river ? 3 : 1), "Field tolerance exceeded for " + label);
            if (fit.Support < 60) Rules.Require(fit.Unconfirmed.Length > 0, "Weak edge was not flagged.");
            var reverse = GuidedRoom.Fit(raster, sketch.Reverse().Select(Normalize).ToArray(), calibration, vertices);
            Rules.Require(Math.Abs(Geometry.Measure(reverse.Corners, true, calibration) - area) < .1m, "Direction mismatch");
            if (plan == river)
            {
                var revised = GuidedRoom.Resize(fit.Corners, calibration, Feet.Parse("5' 2 1/2\""), Feet.Parse("8' 6\""), raster.Ratio);
                Rules.Require(Math.Abs((double)Geometry.Measure(revised, true, calibration) - expected) < .001, "Printed dimensions failed.");
                Console.WriteLine($"Printed override {Geometry.Measure(revised,true,calibration):F3}");
            }
        }
        double unit = Math.Pow(25 / 172.8, 2);
        await Check(bc,56,"ADU bedroom",612,25,172.8,(389.594-284.19)*(349.108-266.74)*unit,
            new(315,300),new(285,267),new(389,266),new(390,349),new(284,350));
        await Check(bc,56,"ADU living and kitchen",612,25,172.8,((389.594-228.026)*(455.956-352.852)-(241.85-228.026)*(398.356-352.852))*unit,
            new(280,390),new(242,353),new(389,352),new(390,456),new(228,455),new(229,399),new(242,398));
        await Check(river,9,"Riverside bath",2592,1,18,62.5*102/144,new(1540,371),
            new(1499,303),new(1592,304),new(1591,454),new(1498,455));
        double second = Math.Pow(35 / (490.93-248.58),2);
        await Check(bc,61,"Upper east bedroom",612,35,242.35,(485.32-419.65)*(582.92-505.17)*second,
            new(470,529),new(420,505),new(486,506),new(485,582),new(419,583));
        await Check(bc,61,"Upper west bedroom",612,35,242.35,
            ((348.80-254.20)*(582.92-505.17)+(277.67-254.20)*(505.17-468.01))*second,
            new(265,528),new(254,468),new(278,469),new(277,506),new(349,505),new(348,582),new(255,583));
    }
}
