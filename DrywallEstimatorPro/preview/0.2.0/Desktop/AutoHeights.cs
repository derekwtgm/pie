using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace Drywall;

public partial class Main
{
    List<HeightNote>? heightNotes;
    Dictionary<int,string> heightLevels=[];

    static Brush HeightInk(Trace t)=>t.Locked?Brushes.ForestGreen:t.HeightStatus switch
    {
        HeightStatus.Conflict=>Brushes.Magenta,
        HeightStatus.Missing=>Brushes.Crimson,
        HeightStatus.Low=>Brushes.DarkGoldenrod,
        HeightStatus.High or HeightStatus.Medium=>Brushes.Teal,
        HeightStatus.Confirmed=>Brushes.ForestGreen,
        _=>t.HeightSource==null?Brushes.DarkOrange:Brushes.SteelBlue
    };
    static string HeightLabel(Trace t)=>t.Locked?"locked":t.HeightStatus switch
    {
        null=>t.HeightSource==null?"no source":"manual",
        var s=>s.Replace(" confidence","").ToLowerInvariant()
    };

    // Reads every page in the background, proposes heights for all traces and
    // applies only the rows the contractor keeps ticked. Locked traces never change.
    async void AutoHeights(object sender,RoutedEventArgs args)
    {
        if(drawing is not {} pdf || !Discard()) return;
        if(current.Traces.Length==0){Status.Text="Trace walls and ceilings first.";return;}
        using var cancel=new CancellationTokenSource();
        var progress=new Window{Owner=this,Title="Reading heights",Width=380,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
        var panel=new StackPanel{Margin=new(18)};
        var line=new TextBlock{Text="Starting…",Margin=new(0,0,0,10)};
        var stop=new Button{Content="Cancel",HorizontalAlignment=HorizontalAlignment.Right};
        stop.Click+=(_,_)=>cancel.Cancel();
        panel.Children.Add(line);panel.Children.Add(stop);progress.Content=panel;
        if(heightNotes==null)
        {
            if(busy) return;
            busy=true;progress.Show();IsEnabled=false;
            try
            {
                var problems=new List<string>();
                var result=await pdf.Heights(new Progress<int>(i=>line.Text=$"Page {i} of {pdf.Count}"),cancel.Token,HeightOcr(pdf,x=>line.Text=x,problems));
                heightNotes=result.Notes;heightLevels=result.Levels;
                Status.Text=$"{result.Notes.Count} height notes on {pdf.Count-result.Skipped.Count} readable pages"+
                    (result.Ocr.Count>0?$" ({result.Ocr.Count} scanned pages read by OCR: check those digits)":"")+
                    $" • {result.Skipped.Count} pages without usable text"+
                    (pdf.Quality.Values.Count(q=>q.Kind==PageQuality.Corrupted) is int bad and >0?$" ({bad} with a corrupted text layer, also sent to OCR)":"")+
                    (problems.Count>0?" • OCR unavailable: "+problems[0]:"");
            }
            catch(OperationCanceledException){Status.Text="Height reading cancelled. Nothing changed.";return;}
            catch(Exception ex){Error(ex);return;}
            finally{busy=false;IsEnabled=true;progress.Close();}
        }
        // The project's own correction rules are applied to every reading first.
        var (notes,corrected)=Corrections.Apply(heightNotes,current.Corrections);
        var proposals=HeightResolver.ProposeAll(current,notes,p=>heightLevels.GetValueOrDefault(p));
        var numbers=current.Traces.GroupBy(t=>t.Page).SelectMany(g=>g.Select((t,i)=>(t.Id,N:i+1))).ToDictionary(x=>x.Id,x=>x.N);
        var d=new Dialog(this,"Automatic heights","Apply ticked",900);
        d.Note("Each row is one measurement. Ticked rows are applied. High and medium confidence rows start ticked; low confidence rows and heights entered earlier by hand start unticked. Conflicts and missing heights never change anything. Locked measurements are never changed.");
        int kept=current.Traces.Count(t=>!t.Locked && HeightResolver.Protected(t)!=null);
        if(kept>0) d.Note($"{kept} bulkhead sides, profiled faces and vault planes are not listed: edit them by hand.");
        var counts=proposals.GroupBy(p=>p.Status).ToDictionary(g=>g.Key,g=>g.Count());
        d.Note(string.Join("   •   ",HeightStatus.All.Select(s=>$"{s} {counts.GetValueOrDefault(s)}")));
        foreach(var (from,to,feet,pageNo) in Vertical.Intervals(notes).Take(6))
            d.Note($"p{pageNo} • {from} to {to}: {feet:0.###} ft floor to floor. Context only: never applied as a board height.");
        foreach(var rule in corrected) d.Note("Correction: "+rule);
        var fixes=new StackPanel{Orientation=Orientation.Horizontal};
        var correct=new Button{Content="Correct a reading…",Margin=new(0,0,8,0)};
        var review=new Button{Content="Review corrections…"};
        var raw=heightNotes;
        correct.Click+=(_,_)=>Guard(()=>{AddCorrection(raw);d.Close();});
        review.Click+=(_,_)=>Guard(()=>{ReviewCorrections(raw);d.Close();});
        fixes.Children.Add(correct);fixes.Children.Add(review);d.Add(fixes);
        var list=new StackPanel();
        var boxes=new List<(CheckBox Box,HeightProposal Proposal)>();
        foreach(var p in proposals.OrderBy(p=>Array.IndexOf(HeightStatus.All,p.Status)).ThenBy(p=>current.Traces.First(t=>t.Id==p.Trace).Page))
        {
            var t=current.Traces.First(x=>x.Id==p.Trace);
            string now=t.Ceiling?$"ceiling level {t.CeilingLevel?.ToString("0.###")??"?"} ft":t.Tops==null?$"{t.Height:0.###} ft":"variable profile";
            string proposed=p.Feet is decimal f?$"{f:0.###} ft":"no value";
            // A height entered by hand (including 0.2.3 confirmations, which carry no status) is never pre-ticked.
            bool byHand=t.HeightSource!=null && t.HeightStatus==null;
            bool usable=p.Applicable && !t.Locked && HeightResolver.Protected(t)==null;
            var box=new CheckBox{IsEnabled=usable,IsChecked=usable && !byHand && p.Status is HeightStatus.High or HeightStatus.Medium,Margin=new(0,3,0,3),
                Content=new TextBlock{TextWrapping=TextWrapping.Wrap,Width=800,Foreground=p.Status switch{HeightStatus.Conflict=>Brushes.Magenta,HeightStatus.Missing=>Brushes.Crimson,HeightStatus.Low=>Brushes.DarkGoldenrod,_=>Brushes.Teal},
                Text=$"p{t.Page} #{numbers[t.Id]} {(t.Ceiling?"Ceiling":"Wall")} {t.ScannedRoom}  •  {p.Status}{(byHand?" • current height entered by hand":"")}  •  now {now} → {proposed}{(p.Rise is decimal r && t.Ceiling?$" at {r:0.##}/12":"")}\n{p.Explanation}"+
                    (p.Sources.Length==0?"":"\nSources: "+string.Join(" | ",p.Sources.Select(s=>s.ToString())))}};
            boxes.Add((box,p));list.Children.Add(box);
        }
        d.Add(new ScrollViewer{Content=list,Height=380,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var compare=d.Note("");
        void Compare()
        {
            try
            {
                var chosen=boxes.Where(b=>b.Box.IsChecked==true).Select(b=>b.Proposal).ToList();
                var skipped=new List<string>();
                var after=HeightResolver.Apply(current,chosen,skipped).Calculate();
                var before=current.Calculate();
                compare.Text=$"Before {before.Area.Installed:N1} sf, {before.Sheets:N0} sheets   →   after {after.Area.Installed:N1} sf, {after.Sheets:N0} sheets ({chosen.Count-skipped.Count} changes{(skipped.Count>0?$", {skipped.Count} cannot be applied: "+string.Join(" ",skipped):"")}).";
            }
            catch(Exception ex){compare.Text=ex.Message;}
        }
        foreach(var b in boxes){b.Box.Checked+=(_,_)=>Compare();b.Box.Unchecked+=(_,_)=>Compare();}
        var rescan=new Button{Content="Read the drawings again next time"};
        rescan.Click+=(_,_)=>{heightNotes=null;rescan.IsEnabled=false;};
        d.Add(rescan);
        Compare();
        d.Run(()=>
        {
            var skipped=new List<string>();
            var job=HeightResolver.Mark(HeightResolver.Apply(current,boxes.Where(b=>b.Box.IsChecked==true).Select(b=>b.Proposal),skipped),proposals);
            Commit(job);
            Status.Text=skipped.Count==0?"Heights applied. Undo reverses the whole change.":"Applied with exceptions: "+string.Join(" ",skipped);
        });
    }

    // Simple isometric view of the current page: walls rise from the floor using
    // their profiles, ceilings sit at their recorded level. For spotting wrong geometry only.
    void RoomPreview(object sender,RoutedEventArgs args)=>Guard(()=>
    {
        if(!current.Scales.TryGetValue(page,out var scale)) throw new ArgumentException("Calibrate this page first.");
        var traces=current.Traces.Where(t=>t.Page==page && t.ArcThrough==null).ToList();
        Rules.Require(traces.Count>0,"Trace walls or ceilings on this page first.");
        var window=new Window{Owner=this,Title="3D preview • page "+page,Width=900,Height=700,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var dock=new DockPanel();
        var angle=new Slider{Minimum=0,Maximum=360,Value=35,Margin=new(10)};
        DockPanel.SetDock(angle,Dock.Bottom);dock.Children.Add(angle);
        var legend=new TextBlock{Margin=new(10,4,10,0),TextWrapping=TextWrapping.Wrap,Text="Walls use their recorded heights and profiles. Ceilings are drawn flat at their recorded level (slopes are not drawn). Orange: no height source. Magenta: conflict. Green: locked."};
        DockPanel.SetDock(legend,Dock.Top);dock.Children.Add(legend);
        var canvas=new Canvas{Background=Brushes.White,ClipToBounds=true};
        dock.Children.Add(canvas);window.Content=dock;
        void Render()=>DrawPreview(canvas,traces,scale,angle.Value,Math.Max(canvas.ActualWidth,400),Math.Max(canvas.ActualHeight,300));
        angle.ValueChanged+=(_,_)=>Render();
        canvas.SizeChanged+=(_,_)=>Render();
        window.Show();
    });

    internal static int DrawPreview(Canvas canvas,IReadOnlyList<Trace> traces,Calibration scale,double degrees,double width,double height)
    {
        canvas.Children.Clear();
        double f=(double)scale.Factor,a=degrees*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
        var faces=new List<(Point[] Poly,Brush Ink,double Depth)>();
        (double X,double Y,double D) Project(double x,double y,double z)
        {
            double rx=x*c-y*s,ry=x*s+y*c;
            return (rx-ry,(rx+ry)*.5-z,rx+ry);
        }
        foreach(var t in traces)
        {
            var ink=HeightInk(t);
            if(t.Ceiling)
            {
                double z=(double)(t.CeilingLevel??0);
                var pts=t.Points.Select(p=>Project(p.X*f,p.Y*f,z)).ToArray();
                faces.Add((pts.Select(p=>new Point(p.X,p.Y)).ToArray(),ink,pts.Average(p=>p.D)));
                continue;
            }
            for(int i=0;i+1<t.Points.Length;i++)
            {
                var p=t.Points[i];var q=t.Points[i+1];
                // Gable faces stand on the eave recorded in CeilingLevel.
                double z=(double)(t.CeilingLevel??0);
                var corners=new[]{Project(p.X*f,p.Y*f,z),Project(q.X*f,q.Y*f,z),Project(q.X*f,q.Y*f,z+(double)t.At(i+1)),Project(p.X*f,p.Y*f,z+(double)t.At(i))};
                faces.Add((corners.Select(k=>new Point(k.X,k.Y)).ToArray(),ink,corners.Average(k=>k.D)));
            }
        }
        if(faces.Count==0) return 0;
        double minX=faces.Min(x=>x.Poly.Min(p=>p.X)),maxX=faces.Max(x=>x.Poly.Max(p=>p.X));
        double minY=faces.Min(x=>x.Poly.Min(p=>p.Y)),maxY=faces.Max(x=>x.Poly.Max(p=>p.Y));
        double k=.9*Math.Min(width/Math.Max(maxX-minX,1),height/Math.Max(maxY-minY,1));
        foreach(var (poly,ink,_) in faces.OrderBy(x=>x.Depth))
        {
            var shape=new Polygon{Stroke=ink,StrokeThickness=1.5,Fill=new SolidColorBrush(Color.FromArgb(60,((SolidColorBrush)ink).Color.R,((SolidColorBrush)ink).Color.G,((SolidColorBrush)ink).Color.B))};
            foreach(var p in poly) shape.Points.Add(new((p.X-minX)*k+width*.05,(p.Y-minY)*k+height*.05));
            canvas.Children.Add(shape);
        }
        return faces.Count;
    }
}
