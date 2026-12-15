using System.Windows;

namespace Drywall;

public partial class Main
{
    void ReviewLayout(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var trace = GetWall();
        var d = new Dialog(this, "Wall layout comparison", "Close", 570);
        d.Note("Gross sheets per segment before waste. Compares full courses and reuse of equal end cuts within each layer. Verify stud centres, joints, openings and rated assembly requirements. The board order uses net area plus waste.");
        var t = current.Terms;
        var standard = new Board("Project default", t.Width, t.Length, t.SheetCost);
        decimal total = 0;
        void ShowFace(int[] ids, string face)
        {
            foreach (var group in ids.GroupBy(x => x))
            {
                var board = group.Key == 0 ? standard : current.Catalogue[group.Key - 1];
                d.Note($"{face} • {group.Count()} layer(s) • {board.Name} • {board.Width:G29} × {board.Length:G29} ft");
                var rows = new List<string>();
                for (int i = 0; i < trace.Points.Length - 1; i++)
                {
                    var length = trace.SegmentFeet(i, current.Scales[page]);
                    var plan = Layout.Compare(length, trace.Height, board);
                    total += plan.Fewest * group.Count();
                    rows.Add($"S{i + 1}  {length:N2} ft • per layer   horizontal {plan.Horizontal:N0}   vertical {plan.Vertical:N0}");
                }
                d.Note(string.Join(Environment.NewLine, rows));
            }
        }
        ShowFace(trace.FaceA, "Face A");
        if (trace.Sides == 2) ShowFace(trace.FaceB, "Face B");
        d.Note($"Fewest sheets across these options for this wall run   {total:N0}");
        d.Run(() => { });
    });

    void WallCuts(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var lines = WallOrder.Plan(current);
        Rules.Require(lines.Length > 0, "Measure walls first.");
        var d = new Dialog(this, "Whole-project wall cuts", "Close", 560);
        d.Note("Gross walls only. Compares separate segments with pooled full-width end cuts of matching products across all pages. Excludes ceilings, opening credits, waste and saw allowance. Confirm compatible framing, orientation and rated details.");
        foreach (var line in lines)
            d.Note($"{line.Product.Name} • {line.Product.Width:G29} × {line.Product.Length:G29} ft\nSeparate {line.Separate:N0} sheets   /   With reuse {line.Pooled:N0} sheets");
        d.Run(() => { });
    });
    void Sensitivity(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var d = new Dialog(this, "Price sensitivity", "Close", 550);
        d.Note("Each scenario starts from the current project. Figures show internal costs, selling subtotal and profit before tax.");
        void Show(string name, Project scenario)
        {
            var q = scenario.Calculate();
            d.Note($"{name}\nCost {Cash(q.Cost)}   /   Sale {Cash(q.Subtotal)}   /   Profit {Cash(q.Profit)}");
        }
        Show("Current", current);
        var t = current.Terms;
        if (t.LabourCost is decimal labour && labour <= 900000)
            Show("Finishing cost +10%", current with { Terms = t with { LabourCost = labour * 1.1m } });
        if (t.Supply && t.Waste <= 95)
            Show("Board waste +5 percentage points", current with { Terms = t with { Waste = t.Waste + 5 } });
        if (t.Supply && !(t.SheetCost > 900000) && current.Catalogue.All(b => !(b.Price > 900000)))
            Show("Board prices +10%", current with {
                Terms = t with { SheetCost = t.SheetCost * 1.1m },
                Catalogue = current.Catalogue.Select(b => b with { Price = b.Price * 1.1m }).ToArray()
            });
        if (t.Method == Pricing.FinishRate)
            Show("Selling rate −5%", current with { Profile = current.Profile with { FinishRate = current.Profile.FinishRate * .95m } });
        d.Run(() => { });
    });
}
