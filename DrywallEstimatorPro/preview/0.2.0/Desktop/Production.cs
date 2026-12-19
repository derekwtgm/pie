using System.Windows;
using System.Windows.Controls;
using static Drywall.Dialog;

namespace Drywall;

public partial class Main
{
    void Production(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var d = new Dialog(this, "Labour, supplies and schedule", "Apply", 540);
        var job = current.Extras;
        var finishing=current.Finishing;
        var compare=new Button{Content="Compare finishing Levels 0–5"};
        d.Add(compare);
        compare.Click+=(_,_)=>Guard(()=>finishing=FinishReview(d,finishing));
        d.Note("Use markup or margin pricing for added costs. Blank hanging rate excludes installation. Supply coverage is per exposed sq ft and should include your waste allowance.");
        var hanging = d.Field("Hanging cost per board sq ft across all layers", job.HangingRate);
        var highRate = d.Field("Optional high work allowance per sq ft of finished surface (not per board layer), CAD (blank adds nothing)", job.HighRate);
        var highAbove = d.Field("…applies to the whole face of walls whose top, and ceilings whose level, is above this height in feet", job.HighAbove);
        var other = d.Field("Other direct job costs, CAD", job.Other);
        var expenses=new[]{"Material delivery","Insulation","Steel framing","Scaffolding and equipment","Waste removal","Travel and accommodation","Project management"}
            .Concat(job.Expenses.Select(x=>x.Name)).Distinct().Select(name=>(name,box:d.Field(name+" • CAD",job.Expenses.FirstOrDefault(x=>x.Name==name)?.Amount))).ToArray();
        d.Note("Use either generic or detailed materials to avoid duplication. Linear products use an area allowance here. Verify lengths separately.");
        var inputs = new List<(string Name, TextBox Coverage, TextBox Price)>();
        foreach (var name in new[] { "Compound", "Tape", "Primer", "Fasteners", "Drywall screws", "Drywall adhesive",
            "Paper tape", "Fibreglass mesh tape", "All-purpose compound", "Taping compound", "Finishing compound",
            "Setting compound", "Corner bead", "Bullnose bead", "L-bead", "J-bead", "Tear-away bead",
            "Control joints", "Acoustic sealant", "Fire-rated sealant", "Backing", "Resilient channel", "Drywall suspension" }
            .Concat(job.Supplies.Select(x=>x.Name)).Distinct())
        {
            var prior = job.Supplies.FirstOrDefault(s => s.Name == name);
            inputs.Add((name, d.Field($"{name} • sq ft per package (blank excludes)", prior?.Coverage),
                d.Field("Price per package, CAD", prior?.UnitCost)));
        }
        var crews = d.Field("Concurrent finishing crews at profile production", job.Crews);
        var weekly = d.Field("Combined hanging production, board sq ft/week", job.HangingWeekly);
        var wait = d.Field("Additional calendar days between stages", job.WaitDays);
        d.Run(() =>
        {
            var supplies = new List<Supply>();
            foreach (var input in inputs)
            {
                var coverage = Optional(input.Coverage);
                var price = Optional(input.Price);
                Rules.Require(coverage.HasValue || !price.HasValue, $"Enter coverage for {input.Name}.");
                if (coverage.HasValue) supplies.Add(new(input.Name, coverage.Value, price));
            }
            var next = new JobCosts(Optional(hanging), Number(other), Integer(crews), Optional(weekly), Integer(wait))
                { Supplies = supplies.ToArray(), HighRate = Optional(highRate), HighAbove = string.IsNullOrWhiteSpace(highAbove.Text) ? null : Vertical.Dimension(highAbove.Text), Expenses=expenses.Where(x=>!string.IsNullOrWhiteSpace(x.box.Text)).Select(x=>new Expense(x.name,Number(x.box))).ToArray() };
            Commit(current with { Extras = next, Finishing=finishing }, SelectedTrace?.Id);
        });
    });
}
