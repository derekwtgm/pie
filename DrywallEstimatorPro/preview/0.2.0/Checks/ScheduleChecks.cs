using Drywall;
using System.Security.Cryptography;

static class ScheduleChecks
{
    public static void Unit(Action<string,bool> test)
    {
        var pair = ScheduleSize.Parse(5,"|W2|2'-6\"|4'-0\"|SLIDER|12|SINGLEDOOR|3'-0\"|6'-8\"|").ToArray();
        test("Parallel window and door schedules",pair.Length==2);
        test("Window mark and inches",pair[0] with {Style=null}==new ScheduleSize(5,"Window","W2",30,48));
        test("Door mark and inches",pair[1] with {Style=null}==new ScheduleSize(5,"Door","12",36,80));
        test("Round trip schedule feet",Feet.Parse(ScheduleSize.FeetText(30))==2.5m);
        test("Mixed fraction in schedule",ScheduleSize.Parse(8,"|2|BI-FOLDDOOR|4'-43/4|6'-8|").Single().WidthInches==52.75m);
        test("Reject invalid inches",!ScheduleSize.Parse(1,"|A|2'-12|4'-0|").Any());
        test("Reject incomplete row",!ScheduleSize.Parse(1,"|1|SINGLEDOOR|3'-0|").Any());
        test("Reject ordinary dimension chain",!ScheduleSize.Parse(1,"|12|3'-0|6'-8|").Any());
    }

    public static async Task Run(string folder)
    {
        async Task Score(string name,int page,string hash,string reference)
        {
            using var doc = await Blueprint.Open(stream =>
            {
                using var input = File.OpenRead(Path.Combine(folder,name+".pdf"));
                Rules.Require(Convert.ToHexStringLower(SHA256.HashData(input))==hash,"Unexpected PDF revision");
                input.Position=0;
                input.CopyTo(stream);
            });
            var plan = doc.IndexPlans(default);
            var targets = reference.Split(' ');
            Console.WriteLine($"{name} {doc.Count} pages, {plan.Sizes.Length} entries, {targets.Length} reference checks");
            Rules.Require(plan.Sizes.Length==targets.Length && plan.Skipped.Length==0,"Unexpected schedule coverage");
            foreach (var target in targets)
            {
                var fields = target.Split(',');
                var kind = char.IsDigit(fields[0][0]) ? "Door" : "Window";
                var expected = new ScheduleSize(page,kind,fields[0],decimal.Parse(fields[1]),decimal.Parse(fields[2]));
                var actual=plan.Sizes.Single(x=>x.Kind==kind && x.Tag==expected.Tag);
                Rules.Require(actual.Page==expected.Page && actual.WidthInches==expected.WidthInches &&
                    actual.HeightInches==expected.HeightInches, $"Mismatch {expected}");
            }
        }
        await Score("add0",2,"fa6b84794d0d5e5242443f3e555eb363f03cf288c28958c1efa6c8b78943aa8b","A,24,48 1,60,80 B,36,36 2,36,80 C,24,24 3,28,80 D,48,36 4,36,80 E,36,18 5,60,80 F,72,48 7,36,80 8,28,80 9,30,80 6,44,80 10,28,80");
        await Score("add1",2,"bcc1de1af9dd7c976c90deb4651db678d57deabe75d404a2537bc451328d1e08","A,36,24 1,60,80 B,36,36 2,36,80 C,36,18 3,120,80 D,30,42 4,36,80 5,30,80 6,120,80 7,30,80");
        await Score("add2",8,"b0c6b802ae38a23f2c1271e03fc0d15fd085e173e142802538509de5bdda3cb0","A,36,54 1,36,80 B,36,36 2,60,80 C,30,48 3,60,80 D,24,30 4,36,80 E,36,24 5,36,80 F,30,36 6,36,80 G,30,24 8,72,80 9,48,80 7,72,80");
        await Score("add3",8,"33314e3fb6b7702821f17f2ea47eef1409f0cdc38bd9eccc2fe6afbe53556a92","2,52.75,80 A,30,42 1,36,80 B,24,30 C,36,18 3,36,80 D,30,27 4,96,80 5,36,80 6,72,80 7,36,80 8,96,80 9,36,80 10,36,80 13,28,80 11,66,80 12,28,80");
        await Score("add4",8,"c1d86269670e6608c7e7befe3302bf1ba5eddabddd3ca2a29e5eb9937bd417a9","A,30,24 1,36,80 B,36,54 2,36,80 C,30,18 3,30,80 D,72,48 4,84,80 E,30,36 5,36,80 F,30,24 6,24,80 G,24,18 7,42,80 8,30,80 10,72,80 9,30,80");
    }
}
