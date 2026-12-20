using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Drywall;
public partial class Main
{
    async void Inventory(object sender,RoutedEventArgs e)
    {
        if(!Discard()) return;
        var d=new Dialog(this,"Opening inventory","Locate",720);
        d.Note("Page-wide suggestions from the last accepted scan, including unselected rooms. Shared tags count once on paired faces. Verify every tag. Inventory is separate from saved deductions.");
        var list=new ListBox{Height=260,ItemsSource=current.Findings.OrderByDescending(f=>f.NeedsWall)
            .ThenBy(f=>f.Strong).ThenBy(f=>f.Page).ToArray()};
        d.Add(list);
        var detail=d.Note("");
        list.SelectionChanged+=(_,_)=>{
            if(list.SelectedItem is OpeningFinding f)
                detail.Text=f.Evidence+"\n"+(f.NeedsWall?"Verify the wall span or trace a missing partition before adding a deduction.":"Use + Opening on the correct wall to review placement.");
        };
        if(list.Items.Count>0) list.SelectedIndex=0;
        else detail.Text="Accept a building scan with recognized schedule marks first.";
        if(!d.Run(()=>Rules.Require(list.SelectedItem!=null,"Select a finding."))) return;
        var item=(OpeningFinding)list.SelectedItem;
        if(page!=item.Page) await Navigate(item.Page);
        if(page!=item.Page) return;
        OpeningsVisible.IsChecked=true;
        SetWidth(Math.Min(6000,140000/ratio));
        Viewport.UpdateLayout();
        Viewport.ScrollToHorizontalOffset(item.Center.X*zoom-Viewport.ViewportWidth/2);
        Viewport.ScrollToVerticalOffset(item.Center.Y*zoom-Viewport.ViewportHeight/2);
        var marker=new Ellipse{Width=34,Height=34,Stroke=Brushes.DarkMagenta,StrokeThickness=3};
        Canvas.SetLeft(marker,item.Center.X*zoom-17);
        Canvas.SetTop(marker,item.Center.Y*zoom-17);
        Overlay.Children.Add(marker);
        Status.Text=item.Evidence;
    }
}
