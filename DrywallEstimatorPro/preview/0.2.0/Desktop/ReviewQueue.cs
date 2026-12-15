using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Drywall;
public partial class Main
{
    void Redraw(object sender,RoutedEventArgs e)=>Draw();
    void UndoEdit(object sender,RoutedEventArgs e)=>MoveHistory(false);
    void RedoEdit(object sender,RoutedEventArgs e)=>MoveHistory(true);
    void MoveHistory(bool forward)=>Guard(()=>
    {
        if(busy || !Discard()) return;
        current=edits.Move(current,forward,p=>store.Save(p));
        ResetSnap();
        ClearDraft();
        Refresh();
    });
    static int Priority(Trace t)=>t.Reviewed?3:
        string.IsNullOrWhiteSpace(t.AssemblyReference)?0:
        t.ScannedRoom==null || t.Openings.Any(o=>o.Source?.Confidence=="Review")?1:2;
    static Brush TraceInk(Trace t)=>Priority(t) switch
        {0=>Brushes.Crimson,1=>Brushes.Goldenrod,2=>Brushes.RoyalBlue,_=>Brushes.ForestGreen};
    void ReviewTrace(object sender,RoutedEventArgs e)=>Guard(()=>
    {
        var trace=SelectedTrace??throw new ArgumentException("Select a trace first.");
        var d=new Dialog(this,"Review measurement","Apply",570);
        d.Note($"Page {page} • {trace.ScannedRoom??"Manual"} • {trace.AssemblyReference}");
        foreach(var o in trace.Openings)
            d.Note($"{o.Width:N2} × {o.Height:N2} ft • sill {o.Sill:N2} • {o.Source?.Evidence??"Manual"} • {o.Source?.ScheduleRow}");
        d.Note("Verify dimensions and deductions against the original. This status covers this measurement only. Missing rooms, assembly compliance and project scope require separate review.");
        var confirm=new CheckBox{Content="I checked this measurement",IsChecked=trace.Reviewed};
        d.Add(confirm);
        d.Run(()=>Commit(current with {Traces=current.Traces.Select(t=>t.Id==trace.Id?
            t with {Reviewed=confirm.IsChecked==true}:t).ToArray()},trace.Id));
    });
    async void ReviewQueue(object sender,RoutedEventArgs e)
    {
        if(!Discard()) return;
        var d=new Dialog(this,"Review measurements","Locate",720);
        d.Note("Red • missing assembly reference   /   Yellow • manual or uncertain   /   Blue • scanned   /   Green • checked measurement   /   Purple • openings");
        var list=new ListBox{Height=380};
        foreach(var t in current.Traces.OrderBy(Priority).ThenBy(t=>t.Page))
        {
            var qty=t.Quantify(current.Scales[t.Page]);
            var takeoff=new Takeoff();
            takeoff.Add(t,t.Ceiling?qty.Ceiling:qty.Net/t.Sides,current.Terms,current.Catalogue);
            var products=string.Join(", ",takeoff.Lines(0).Select(x=>$"{x.Product.Name} {x.Area:N1} sf"));
            list.Items.Add(new ListBoxItem{Tag=t,Foreground=TraceInk(t),Content=
                $"p{t.Page} • {t.ScannedRoom??"Manual"} • {(t.Ceiling?"Ceiling":"Wall")} {qty.Installed:N1} sf • {products}"});
        }
        d.Add(list);
        if(list.Items.Count>0) list.SelectedIndex=0;
        if(!d.Run(()=>Rules.Require(list.SelectedItem!=null,"Choose a measurement."))) return;
        var tr=(Trace)((ListBoxItem)list.SelectedItem).Tag;
        if(page!=tr.Page) await Navigate(tr.Page);
        if(page!=tr.Page) return;
        WallsVisible.IsChecked=CeilingsVisible.IsChecked=OpeningsVisible.IsChecked=true;
        Refresh(tr.Id);
        double x=tr.Points.Min(p=>p.X),y=tr.Points.Min(p=>p.Y);
        double w=tr.Points.Max(p=>p.X)-x,h=tr.Points.Max(p=>p.Y)-y;
        SetWidth(Math.Clamp(800*Math.Min(Viewport.ViewportWidth/Math.Max(w,1),Viewport.ViewportHeight/Math.Max(h,1)),150,12000));
        Viewport.UpdateLayout();
        Viewport.ScrollToHorizontalOffset((x+w/2)*zoom-Viewport.ViewportWidth/2);
        Viewport.ScrollToVerticalOffset((y+h/2)*zoom-Viewport.ViewportHeight/2);
    }
}
