using System.Windows;
using System.Windows.Controls;
namespace Drywall;

// P9: the contractor's reading corrections for this project. Each rule is listed with how many
// readings it changed and can be removed. Rules are stored in this project only.
public partial class Main
{
    void AddCorrection(IReadOnlyList<HeightNote> notes)
    {
        Rules.Require(notes.Count>0,"No readings to correct. Run Automatic heights first.");
        var d=new Dialog(this,"Correct a reading","Save correction",720);
        d.Note("The correction is kept in this project only. It is applied every time the drawings are read, listed with how many readings it changed, and can be removed under Review corrections.");
        var pick=new ComboBox{ItemsSource=notes.Select(n=>n.ToString()).ToArray(),SelectedIndex=0};
        d.Note("Reading");d.Add(pick);
        var kind=d.Choice("What to do",0,Corrections.Kinds);
        var scope=d.Choice("Where",0,"This reading only (same page and position)","Every reading with this exact text in this project");
        // A finish tag means the same on every tag of the set, so there is no place to choose.
        kind.SelectionChanged+=(_,_)=>scope.IsEnabled=kind.SelectedIndex!=Array.IndexOf(Corrections.Kinds,Corrections.Tag);
        var feet=d.Field("Corrected height, feet (for a corrected value)");
        var meaning=d.Choice("Finish tag meaning (for a tag)",0,"Gypsum","Acoustic","Other");
        var note=d.Field("Why (required, kept with the rule)",null,500);
        d.Run(()=>
        {
            var n=notes[Math.Max(0,pick.SelectedIndex)];
            string k=Corrections.Kinds[Math.Max(0,kind.SelectedIndex)];
            Rules.Require(k!=Corrections.Tag || n.Tag!=null,"This reading has no finish tag code.");
            bool one=scope.SelectedIndex==0 && k!=Corrections.Tag;
            var rule=new Correction(k,k==Corrections.Tag?n.Tag!:n.Line,one?n.Page:null,one?n.At:null,
                k==Corrections.Value?Vertical.Dimension(feet.Text):null,k==Corrections.Tag?(string)meaning.SelectedItem:null,note.Text.Trim(),DateTimeOffset.Now);
            Corrections.Validate(rule);
            Commit(current with {Corrections=Corrections.With(current.Corrections,rule)},SelectedTrace?.Id);
            Status.Text="Correction saved. It applies the next time automatic heights are listed.";
        });
    }

    void ReviewCorrections(IReadOnlyList<HeightNote>? notes)
    {
        var d=new Dialog(this,"Reading corrections • this project","Remove selected",720);
        if(current.Corrections.Length==0){d.Note("No corrections in this project.");d.Run(()=>{});return;}
        var log=notes==null?current.Corrections.Select(c=>$"{c.Kind} • \"{c.Line}\" • {c.Note}").ToList():Corrections.Apply(notes,current.Corrections).Log;
        var list=new ListBox{Height=300,SelectionMode=SelectionMode.Multiple,ItemsSource=log};
        d.Add(list);
        d.Note("Readings changed are counted against the drawings as last read.");
        d.Run(()=>
        {
            var drop=list.SelectedItems.Cast<string>().Select(x=>log.IndexOf(x)).ToHashSet();
            Rules.Require(drop.Count>0,"Select the corrections to remove.");
            Commit(current with {Corrections=current.Corrections.Where((_,i)=>!drop.Contains(i)).ToArray()},SelectedTrace?.Id);
        });
    }
}
