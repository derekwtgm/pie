using System.Windows.Controls;
using static Drywall.Dialog;

namespace Drywall;
public partial class Main
{
    FinishProfile FinishReview(Dialog owner,FinishProfile previous)
    {
        var d=new Dialog(owner,"Finishing scenarios","Keep settings",610);
        d.Note("Compare whole-project levels. These scenarios do not change the Level 4 quotation. Save the labour and supplies dialog to retain settings.");
        d.Note("Gross wall seams assume the fewer-sheet direction. Includes closed wall angles and identical ceiling outlines. Check ceiling seams, butt cuts at openings and open runs separately.");
        var fast=d.Field("Fasteners per board sq ft",previous.FastenersPerFoot);
        var bead=d.Field("Additional bead including bulkheads, ft",previous.ExtraBead);
        var bands=new List<Func<FinishBand>>();
        for(int i=0;i<=5;i++)
        {
            int level=i;
            var prior=previous.Bands.SingleOrDefault(b=>b.Level==level);
            var labour=d.Field($"Level {level} • labour CAD per exposed sq ft",prior==null && level==4?current.Profile.FinishRate:prior?.LabourRate);
            var material=d.Field("Material CAD per exposed sq ft",prior?.MaterialsRate);
            var compound=d.Field("Exposed sq ft per compound package",prior?.CompoundCoverage);
            bands.Add(()=>new(level,Optional(labour),Optional(material),Optional(compound)));
        }
        var operations=new List<Func<Operation?>>();
        foreach(var (name,start) in new[]{("Boarding",0),("Taping",1),("First coat",2),("Second coat",3),
            ("Final coat",4),("Sanding",4),("Touch-ups",4),("Skim coating",5)})
        {
            var op=previous.Operations.SingleOrDefault(o=>o.Name==name);
            var from=d.Choice(name+" • start at level",op?.FromLevel??start,"0","1","2","3","4","5");
            var rate=d.Field("Sq ft per crew hour • blank skips operation",op?.PerCrewHour);
            operations.Add(()=>Optional(rate) is decimal value?new(name,from.SelectedIndex,value):null);
        }
        var run=new Button {Content="Calculate scenarios"};
        d.Add(run);
        var results=d.Note("");
        FinishProfile Calculate()
        {
            results.Text="";
            var settings=new FinishProfile{Bands=bands.Select(f=>f()).ToArray(),
                Operations=operations.Select(f=>f()).OfType<Operation>().ToArray(),
                FastenersPerFoot=Optional(fast),ExtraBead=Number(bead)};
            var takeoff=FinishTakeoff.Measure(current,settings);
            var lines=new List<string>{
                $"Flat joints {takeoff.Factory+takeoff.Butt:N1} ft • factory {takeoff.Factory:N1} • butt {takeoff.Butt:N1}",
                $"Inside {takeoff.Inside:N1} ft • outside {takeoff.Outside:N1} ft • ceiling angles {takeoff.CeilingAngles:N1} ft",
                $"Returns {takeoff.Returns:N1} ft • bead {takeoff.Bead:N1} ft • fasteners {takeoff.Fasteners?.ToString()??"unset"}"};
            foreach(var band in settings.Bands)
            {
                var q=takeoff.For(band,settings.Operations);
                lines.Add($"Level {band.Level} • labour {Cash(q.Labour)} • materials {Cash(q.Material)} • compound packages {q.CompoundPackages?.ToString()??"unset"} • skim {q.Skim:N1} sq ft");
                lines.Add(string.Join("   ",q.Hours.Select(p=>$"{p.Key} {p.Value:N2} h")));
            }
            results.Text=string.Join(Environment.NewLine,lines);
            return settings;
        }
        run.Click+=(_,_)=>Guard(()=>Calculate());
        var result=previous;
        d.Run(()=>result=Calculate());
        return result;
    }
}
