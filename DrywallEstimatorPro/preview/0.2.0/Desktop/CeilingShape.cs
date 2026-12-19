using System.Windows;
using System.Windows.Controls;
namespace Drywall;

public partial class Main
{
    void CeilingShape(object sender,RoutedEventArgs args)=>Guard(()=>
    {
        if(!Discard()) return;
        var lid=SelectedTrace??throw new ArgumentException("Select a ceiling first.");
        Rules.Require(lid.Ceiling,"Select a ceiling or trace a bulkhead underside as a ceiling.");
        var scale=current.Scales[page];
        var d=new Dialog(this,"Vault or bulkhead","Apply",600);
        var kind=d.Choice("Operation",0,"Add vertical sides to flat underside","Split rectangular ceiling at ridge");
        d.Note("Select exposed edges for sides. For a vault choose one edge crossing the ridge, starting at the first eave. Use the same eave level on both sides. Gable faces are added above the eave; walls traced to the eave keep their own area.");
        var edges=new ListBox{Height=120,SelectionMode=SelectionMode.Multiple};
        for(int i=0;i<lid.Points.Length;i++)
        {
            var a=lid.Points[i];var b=lid.Points[(i+1)%lid.Points.Length];
            edges.Items.Add(new ListBoxItem{Tag=i,Content=$"Edge {i+1} • {(decimal)a.Distance(b)*scale.Factor:N3} ft • ({a.X:N0},{a.Y:N0}) → ({b.X:N0},{b.Y:N0})"});
        }
        d.Add(edges);
        var height=d.Field("Drop or vertical rise to ridge");
        var run=d.Field("Vault only • horizontal run to ridge from edge start");
        var eave=d.Field("Vault only • eave height",lid.CeilingLevel);
        var gable=new CheckBox{Content="Vault only • also add the two triangular gable faces above the eave on the end walls",IsChecked=true,Margin=new(0,6,0,0)};
        d.Add(gable);
        d.Note("New surfaces inherit underside layers. Edit each independently. Exclude overlapping ceiling area. Undo reverses the whole operation.");
        d.Run(()=>
        {
            var ids=edges.SelectedItems.Cast<ListBoxItem>().Select(x=>(int)x.Tag).ToArray();
            var h=Vertical.Dimension(height.Text);
            bool vault=kind.SelectedIndex==1;
            Rules.Require(vault?ids.Length==1:ids.Length>0,"Check selected edges.");
            var additions=vault?CeilingTools.Vault(lid,scale,ids[0],Vertical.Dimension(run.Text),h,Vertical.Dimension(eave.Text)):
                ids.Select(i=>CeilingTools.Drop(lid,i,h)).ToArray();
            if(vault && gable.IsChecked==true) additions=[..additions,..CeilingTools.Gables(lid,scale,ids[0],Vertical.Dimension(run.Text),h)];
            var job=current with {Traces=[..current.Traces.Where(x=>!vault || x.Id!=lid.Id),..additions]};
            job.Calculate();
            Commit(job,additions[0].Id);
        });
    });
}
