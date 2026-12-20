namespace Drywall;

// 0.2.3.3 §13: review dashboard counts, filters and the effect of a correction before it is applied.
public static class ReviewChecks
{
    public static void Run(Action<string, bool> test)
    {
        var p = Documents.Sample(true);
        var wall = p.Traces.Single(t => !t.Ceiling); var lid = p.Traces.Single(t => t.Ceiling);
        var items = ReviewBoard.Items(p);
        test("Dashboard lists every measurement once", items.Length == 2 && items.Select(i => i.Trace).ToHashSet().SetEquals(p.Traces.Select(t => t.Id)));
        test("Dashboard item areas match the estimate (331 + 120)", items.Single(i => i.Trace == wall.Id).Area == 331 && items.Single(i => i.Trace == lid.Id).Area == 120);
        var counts = ReviewBoard.Counts(items);
        test("Dashboard counts cover every state and add up", counts.Length == ReviewBoard.States.Length && counts.Sum(c => c.Count) == 2 && counts.Sum(c => c.Area) == 451);
        test("Dashboard: the worked example's manual traces have no height source", counts.Single(c => c.State == ReviewBoard.NoSource).Count == 2);

        // Correction effect: the 44 ft wall from 8 ft to 9 ft adds 44 sq ft and $37.40 at $0.85.
        var taller = ReviewBoard.WithHeight(wall, 9);
        var effect = ReviewBoard.Preview(p, taller);
        test("Correction preview: wall to 9 ft adds 44 sq ft", effect.Area == 44);
        test("Correction preview: adds 2 sheets (16 to 18)", effect.Sheets == 2);
        test("Correction preview: subtotal +$37.40 at the $0.85 Level 4 rate", effect.Subtotal == 37.40m);
        test("Correction preview: schedule moves by 44 sq ft of crew time", effect.FastWeeks == 44m / 18000 && effect.SlowWeeks == 44m / 12000);
        test("Correction preview text names area, sheets and price", effect.ToString().Contains("+44.00 sq ft") && effect.ToString().Contains("+2 sheets") && effect.ToString().Contains("37.40"));
        test("Correction preview saves nothing: the worked example still 451 sq ft, 16 sheets, $383.35", p.Calculate() is { Area.Installed: 451, Sheets: 16, Subtotal: 383.35m });
        test("Correction preview of an unchanged trace reports no change", ReviewBoard.Preview(p, wall).None && ReviewBoard.Preview(p, wall).ToString().StartsWith("No change"));
        var shorter = ReviewBoard.Preview(p, ReviewBoard.WithHeight(wall, 7));
        test("Correction preview: wall to 7 ft removes 44 sq ft and $37.40", shorter.Area == -44 && shorter.Subtotal == -37.40m && shorter.ToString().Contains("−44.00"));
        test("A corrected height becomes manual and needs review again", taller is { HeightSource: "Manual", HeightStatus: null, Reviewed: false, Height: 9 });

        // The rate and crew stay editable; the dashboard effect follows them.
        test("Defaults: $0.85 Level 4 rate, 2-person crew at 12,000–18,000 sq ft/week", p.Profile is { FinishRate: 0.85m, Crew: 2, Low: 12000, High: 18000 });
        var rated = p with { Profile = p.Profile with { FinishRate = 1.00m } };
        test("Edited $1.00 rate prices the same correction at +$44.00", ReviewBoard.Preview(rated, taller).Subtotal == 44m && rated.Calculate().Subtotal == 451m);
        var crews = p with { Extras = p.Extras with { Crews = 2 } };
        test("Two crews halve the schedule effect of the same correction", ReviewBoard.Preview(crews, taller).FastWeeks == effect.FastWeeks / 2);

        // A sloped profile keeps its shape; a ceiling takes the level.
        var sloped = wall with { Points = [new(0, 0), new(100, 0), new(200, 0)], Height = 12, Tops = [8, 12, 8], Openings = [] };
        var scaled = ReviewBoard.WithHeight(sloped, 15);
        test("Height correction scales a sloped wall profile to its new peak", scaled.Tops!.SequenceEqual([10m, 15m, 10m]) && scaled.Height == 15);
        test("Height correction on a ceiling sets its level", ReviewBoard.WithHeight(lid, 9.5m) is { CeilingLevel: 9.5m, Height: 0 });
        var high = p with { Terms = new(Method: Pricing.Markup, LabourCost: 1), Extras = new JobCosts { HighMode = HighWork.Whole, HighRate = .5m, HighAbove = 10 } };
        var raised = ReviewBoard.Preview(high, ReviewBoard.WithHeight(lid, 11));
        test("Raising the ceiling above the high-work line shows its allowance cost (+$60.00)", raised.Area == 0 && raised.Subtotal == 60m);

        // Filters.
        var mixed = p with { Traces = [wall with { HeightStatus = HeightStatus.Conflict, HeightSource = "Note" }, lid with { Locked = true }] };
        var mi = ReviewBoard.Items(mixed);
        test("Filter by state finds the conflict only", ReviewBoard.Filter(mi, state: HeightStatus.Conflict).Single().Trace == wall.Id);
        test("Filter open items excludes the locked ceiling", ReviewBoard.Filter(mi, openOnly: true).Single().Trace == wall.Id);
        test("Filter by page 2 finds the ceiling", ReviewBoard.Filter(mi, page: 2).Single().Trace == lid.Id);
        test("Filter by surface finds flat ceilings", ReviewBoard.Filter(mi, surface: SurfaceKind.Flat).Single().Trace == lid.Id);
        test("Filter by text is case-insensitive", ReviewBoard.Filter(mi, text: "conflict").Single().Trace == wall.Id && ReviewBoard.Filter(mi, text: "nothing like this").Length == 0);
        test("Filters combine", ReviewBoard.Filter(mi, state: HeightStatus.Conflict, page: 2).Length == 0);
        test("Rejects an impossible corrected height", Throws(() => ReviewBoard.WithHeight(wall, 0)) && Throws(() => ReviewBoard.WithHeight(wall, 501)));
    }

    static bool Throws(Action a) { try { a(); return false; } catch (ArgumentException) { return true; } }
}
