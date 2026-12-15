using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.IO;

namespace Drywall;

public partial class Main
{
    void Revisions(object sender, RoutedEventArgs e) => Guard(() =>
    {
        Rules.Require(draft.Count == 0, "Finish or cancel the current trace first.");
        var d = new Dialog(this, "Project documents", "Save draft", 600);
        var history = current.Revisions;
        var prior = d.Choice("Prior document", history.Length, history.Select(x =>
            $"R{x.Number}   {x.Kind}   {x.Created.LocalDateTime:g}").Prepend("No reference").ToArray());
        var export = new Button { Content = "Export selected revision for printing" };
        export.Click += (_, _) => Guard(() =>
        {
            Rules.Require(prior.SelectedIndex > 0, "Select a revision to export.");
            var document = history[prior.SelectedIndex - 1];
            document.Verify();
            var save = new SaveFileDialog { Filter = "Printable web document|*.html", FileName = $"Drywall-R{document.Number}.html" };
            if (save.ShowDialog(d) != true) return;
            using var file = new FileStream(save.FileName, FileMode.CreateNew);
            using var writer = new StreamWriter(file);
            writer.Write(document.Html);
        });
        d.Add(export);
        var kind = d.Choice("New revision", 0, "Quotation", "Drywall agreement", "Change order");
        var client = d.Choice("Customer", 0, "Customer type unconfirmed", "Residential consumer", "Commercial contractor", "Public authority");
        var sale = d.Choice("Where was the work negotiated?", 0, "Location unconfirmed", "At business premises", "Away from business premises", "Remote");
        var deposit = d.Choice("Payment before completion", 0, "Payment timing unconfirmed", "Advance or progress payments", "On completion");
        d.Note("For Alberta review, confirm licensing, cancellation notices, holdbacks and payment requirements. Obtain legal review before use. Each revision stores a printable snapshot.");
        var scope = d.Field("Work or proposed changes and drawing references", "", 500);
        var schedule = d.Field("Start, completion and site access", "", 300);
        var payment = d.Field("Payment milestones, due dates and price validity", "", 400);
        var terms = d.Field("Exclusions, warranty and other terms", "", 600);
        d.Note("Change orders show the revised full job price. Enter the change amount in the description.");
        d.Run(() =>
        {
            var document = Revision.Create(current, kind.Text, scope.Text, schedule.Text, payment.Text, terms.Text,
                $"{client.Text} • {sale.Text} • {deposit.Text}", prior.SelectedIndex);
            Commit(current with { Revisions = [.. history, document] }, SelectedTrace?.Id);
            Status.Text = $"Saved R{document.Number}. Open Documents to print this revision.";
        });
    });
}
