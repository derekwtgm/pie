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
        Dictionary<Guid,List<string>>? audit=null;
        await Run("Comparing room outlines…",async()=>audit=await Task.Run(()=>GeometryAudit.Inspect(current)));
        if (audit==null) return;
        Status.Text="Geometry review complete.";
        var d=new Dialog(this,"Review measurements","Locate",720);
        d.Note("Red • missing assembly reference or geometry warning   /   Magenta • height conflict   /   Yellow • manual or uncertain   /   Blue • scanned   /   Green • checked measurement   /   Purple • openings");
        if (audit.Count>0)
            d.Note($"{audit.Count} measurements need geometry review. Check repeated runs and intentional overlaps. Numbers refer to traces on the same page.");
        var list=new ListBox{Height=380};
        var numbers=current.Traces.GroupBy(t=>t.Page).SelectMany(g=>g.Select((t,i)=>(t.Id,N:i+1))).ToDictionary(x=>x.Id,x=>x.N);
        foreach(var t in current.Traces.OrderBy(t=>audit.ContainsKey(t.Id)||t.HeightStatus is HeightStatus.Conflict or HeightStatus.Missing?-1:Priority(t)).ThenBy(t=>t.Page))
        {
            var qty=t.Quantify(current.Scales[t.Page]);
            var takeoff=new Takeoff();
            takeoff.Add(t,t.Ceiling?qty.Ceiling:qty.Net/t.Sides,current.Terms,current.Catalogue);
            var products=string.Join(", ",takeoff.Lines(0).Select(x=>$"{x.Product.Name} {x.Area:N1} sf"));
            bool flagged=audit.TryGetValue(t.Id,out var reasons);
            string warning=flagged ? Environment.NewLine+string.Join(Environment.NewLine,reasons!) : "";
            list.Items.Add(new ListBoxItem{Tag=t,Foreground=flagged?Brushes.Crimson:t.HeightStatus is HeightStatus.Conflict?Brushes.Magenta:TraceInk(t),Content=
                $"p{t.Page} #{numbers[t.Id]} • {t.ScannedRoom??"Manual"} • {(t.Ceiling?"Ceiling":t.ArcThrough!=null?"Arc":"Wall")} {qty.Installed:N1} sf • {products} • Height {HeightLabel(t)} • {t.HeightSource??"Height source unrecorded"}{warning}"});
        }
        d.Add(list);
        var toSource=new CheckBox{Content="Go to the drawing note the height came from (marked with a magenta ring)",Margin=new(0,6,0,0)};
        d.Add(toSource);
        var evidence=d.Note("");
        list.SelectionChanged+=(_,_)=>evidence.Text=list.SelectedItem is ListBoxItem {Tag:Trace s}?SourceText(s):"";
        if(list.Items.Count>0) list.SelectedIndex=0;
        if(!d.Run(()=>Rules.Require(list.SelectedItem!=null,"Choose a measurement."))) return;
        var tr=(Trace)((ListBoxItem)list.SelectedItem).Tag;
        if(toSource.IsChecked==true)
        {
            var at=tr.Evidence().FirstOrDefault(x=>x.At!=null);
            if(at==null){Status.Text="No recorded position for this height. Its source: "+(tr.HeightSource??"unrecorded");return;}
            await ShowSource(at);
            return;
        }
        if(page!=tr.Page) await Navigate(tr.Page);
        if(page!=tr.Page) return;
        WallsVisible.IsChecked=CeilingsVisible.IsChecked=OpeningsVisible.IsChecked=true;
        Refresh(tr.Id);
        var bounds=tr.Arc()?.Display() ?? tr.Points;
        double x=bounds.Min(p=>p.X),y=bounds.Min(p=>p.Y);
        double w=bounds.Max(p=>p.X)-x,h=bounds.Max(p=>p.Y)-y;
        SetWidth(Math.Clamp(800*Math.Min(Viewport.ViewportWidth/Math.Max(w,1),Viewport.ViewportHeight/Math.Max(h,1)),150,12000));
        Viewport.UpdateLayout();
        Viewport.ScrollToHorizontalOffset((x+w/2)*zoom-Viewport.ViewportWidth/2);
        Viewport.ScrollToVerticalOffset((y+h/2)*zoom-Viewport.ViewportHeight/2);
    }

    // Evidence lines for one measurement: file, page, position, how it was read, confidence.
    static string SourceText(Trace t)
    {
        var items=t.Evidence();
        if(items.Length==0) return "Height evidence: "+(t.HeightSource??"unrecorded")+" (no recorded drawing position).";
        return "Height evidence:\n"+string.Join("\n",items.Select(x=>$"{x.File??"drawing"} • page {x.Page}"+
            (x.At is Pt a?$" • at {a.X:0},{a.Y:0}":" • no position")+$" • {x.Reading} • {x.Status} • {x.Surface} {x.Value:0.###} ft • \"{x.Line}\""));
    }

    // Opens the page of a recorded note, zooms to it and rings it.
    (int Page,Pt At)? sourceMark;
    async Task ShowSource(SourceRef source)
    {
        if(page!=source.Page) await Navigate(source.Page);
        if(page!=source.Page || source.At is not Pt at) return;
        sourceMark=(source.Page,at);
        SetWidth(Math.Clamp(2*Viewport.ViewportWidth,150,12000));
        Viewport.UpdateLayout();
        Viewport.ScrollToHorizontalOffset(at.X*zoom-Viewport.ViewportWidth/2);
        Viewport.ScrollToVerticalOffset(at.Y*zoom-Viewport.ViewportHeight/2);
        Draw();
        Status.Text=$"Height source on page {source.Page}: {source.Line} ({source.Reading}, {source.Status}).";
    }
}
