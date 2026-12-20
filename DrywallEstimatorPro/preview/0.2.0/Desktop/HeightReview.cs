using System.Windows;
using System.Windows.Controls;
namespace Drywall;

public partial class Main
{
    async void HeightReview(object sender,RoutedEventArgs args)
    {
        if(drawing is not {} pdf || !Discard()) return;
        if(SelectedTrace is not {} t){Status.Text="Select a wall or ceiling first.";return;}
        var d=new Dialog(this,"Height review • "+(t.ScannedRoom??"manual trace"),"Confirm height",760);
        var scale=current.Scales[t.Page];
        d.Note($"Page {page} • {t.Quantify(scale).Installed:N2} sf • {t.HeightSource??"Height source missing"}");
        d.Note("Verify building, floor, room, revision and coverage. Ctrl-select only applicable notes. Ceiling levels never set wall heights.");
        var scan=new Button{Content="Scan embedded text across sheets"};
        d.Add(scan);
        var status=d.Note("Image-only pages require manual entry.");
        var list=new ListBox{Height=150,SelectionMode=SelectionMode.Extended};
        d.Add(list);
        var state=d.Note(t.HeightStatus??"");
        var visit=new Button{Content="Go to selected page without saving"};
        d.Add(visit);
        int target=0;
        visit.Click+=(_,_)=>{if(list.SelectedItem is HeightNote n){target=n.Page;d.Close();}};
        using var cancel=new CancellationTokenSource();
        scan.Click+=async (_,_)=>{
            scan.IsEnabled=false;
            try
            {
                var problems=new List<string>();
                var result=await pdf.Heights(new Progress<int>(i=>status.Text=$"Page {i}/{pdf.Count}"),cancel.Token,HeightOcr(pdf,x=>status.Text=x,problems));
                list.ItemsSource=Corrections.Apply(result.Notes,current.Corrections).Notes;
                status.Text=$"{result.Notes.Count} candidates • {result.Ocr.Count} scanned pages read by OCR • {result.Skipped.Count} unreadable or empty pages"+
                    (problems.Count>0?" • OCR unavailable: "+problems[0]:"");
            }
            catch(Exception ex){status.Text=ex.Message;}
            finally{scan.IsEnabled=true;}
        };
        var box=d.Field(t.Ceiling?"Finished ceiling level above floor":"One height or "+t.Points.Length+" comma-separated vertex heights in trace order",
            t.Ceiling?t.CeilingLevel?.ToString():t.Tops==null?t.Height.ToString():string.Join(", ",t.Tops),4096);
        var rise=t.Ceiling?d.Field("Rise per 12 horizontal units",t.RisePer12):null;
        var others=new ListBox{Height=85,SelectionMode=SelectionMode.Multiple};
        if(!t.Ceiling)
        {
            foreach(var pair in current.Traces.Where(x=>x.Page==page).Select((x,i)=>(x,i)))
                if(pair.x.Id!=t.Id && !pair.x.Ceiling && !pair.x.Reviewed && !pair.x.Locked && pair.x.HeightSource==null && pair.x.Tops==null)
                    others.Items.Add(new ListBoxItem{Tag=pair.x.Id,Content=$"#{pair.i+1} {pair.x.ScannedRoom??"Manual"} • {pair.x.Height} ft • {pair.x.Quantify(scale).Length:N2} ft long"});
            if(others.Items.Count>0)
            {
                d.Note("Optional • also apply one uniform height to selected unconfirmed runs on this page");
                d.Add(others);
            }
        }
        var lockBox=new CheckBox{Content="Lock this height (contractor confirmed). Automatic heights never change a locked measurement.",IsChecked=t.Locked,Margin=new(0,6,0,0)};
        d.Add(lockBox);
        var preview=d.Note("");
        string? source=t.HeightSource;
        bool picked=false;
        HeightNote[] chosen=[];
        Trace Read()
        {
            var a=box.Text.Split(',').Select(Vertical.Dimension).ToArray();
            Rules.Require(a.Max() is >0 and <=500 && (!t.Ceiling || a.Length==1),"Check the height.");
            bool locked=lockBox.IsChecked==true;
            // Locked is confirmed; a typed height has no evidence status; otherwise keep the status of the chosen notes, or the trace's own.
            string? status=locked?HeightStatus.Confirmed:source==null?null:picked?(HeightStatus.All.Contains(state.Text) && state.Text!=HeightStatus.Missing?state.Text:HeightStatus.Low):t.HeightStatus==HeightStatus.Confirmed?null:t.HeightStatus;
            var evidence=picked && source!=null?HeightResolver.Evidence(current.Drawing,source,status??"Picked",chosen):t.HeightEvidence;
            return t.Ceiling?t with {CeilingLevel=a[0],RisePer12=Dialog.Number(rise!),HeightSource=source??"Manual",Locked=locked,HeightStatus=status,HeightEvidence=evidence}:
                t with {Height=a.Max(),Tops=a.Length==1?null:a,HeightSource=source??"Manual",Locked=locked,HeightStatus=status,HeightEvidence=evidence};
        }
        void Update()
        {
            try
            {
                var changed=Read();
                preview.Text=$"New surface {changed.Quantify(scale).Installed:N2} sf • "+(changed.Height>10 || changed.CeilingLevel>10 || changed.RisePer12>0?"Check access and labour allowance.":"No surcharge added.")+
                    "\nEffect of this measurement on the estimate: "+ReviewBoard.Preview(current,changed);
            }
            catch(Exception ex){preview.Text=ex.Message;}
        }
        box.TextChanged+=(_,_)=>{source=null;Update();};
        if(rise!=null) rise.TextChanged+=(_,_)=>Update();
        list.SelectionChanged+=(_,_)=>{
            var notes=list.SelectedItems.Cast<HeightNote>().ToArray();
            state.Text=Vertical.Status(notes);
            picked=notes.Length>0;
            chosen=notes;
            box.Clear();
            if(notes.Length==0) return;
            decimal h;
            string method;
            if(notes.All(x=>x.Surface==(t.Ceiling?"Ceiling":"Wall")) && state.Text!="Conflict")
            {h=notes[0].Feet;method="Direct";}
            else if(!t.Ceiling && notes.Length==2 && notes.Any(x=>x.Surface=="Top") && notes.Any(x=>x.Surface=="Floor"))
            {
                h=notes.Single(x=>x.Surface=="Top").Feet-notes.Single(x=>x.Surface=="Floor").Feet;
                method="Top minus floor • verify common datum and full coverage";
                state.Text=method;
            }
            else {state.Text+=" • resolve manually or narrow selection";return;}
            box.Text=h.ToString("G29");
            source=method+" • "+string.Join(" / ",notes.Select(x=>x.ToString()));
        };
        Update();
        d.Run(()=>
        {
            var updated=Read();
            var ids=others.SelectedItems.Cast<ListBoxItem>().Select(x=>(Guid)x.Tag).ToHashSet();
            Rules.Require(ids.Count==0 || updated.Tops==null,"Batch edits need one uniform height.");
            var job=current with {Traces=current.Traces.Select(x=>x.Id==t.Id?updated with {Reviewed=false}:
                ids.Contains(x.Id)?x with {Height=updated.Height,HeightSource=updated.HeightSource,HeightEvidence=updated.HeightEvidence}:x).ToArray()};
            job.Calculate();
            Commit(job,t.Id);
        });
        cancel.Cancel();
        if(target>0) await Navigate(target);
    }
}
