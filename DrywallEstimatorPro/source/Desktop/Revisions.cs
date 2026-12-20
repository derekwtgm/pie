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
        var evidence = new Button { Content = "Review history or record external decision" };
        evidence.Click += (_, _) => Guard(() =>
        {
            Rules.Require(prior.SelectedIndex > 0, "Select a revision first.");
            var revision = history[prior.SelectedIndex - 1];
            revision.Verify();
            var log = new Dialog(d, $"External decisions • R{revision.Number}", "Record");
            log.Note("Keep the original signed file separately. This stores its SHA-256 fingerprint and your record of the decision. Verify the signer and document yourself.");
            foreach (var item in current.Approvals.Where(x => x.RevisionHash == revision.Hash))
                log.Note($"{item.Recorded:u} • {item.Person} • {item.Decision}\n{item.EvidenceHash}");
            var name = log.Field("Full name of decision maker");
            var decision = log.Choice("Recorded decision", 0, "Changes requested", "Declined", "Approved externally");
            log.Run(() =>
            {
                Rules.Require(!string.IsNullOrWhiteSpace(name.Text), "Enter a name.");
                var pick = new OpenFileDialog { Filter = "External decision or signed PDF|*.pdf" };
                if (pick.ShowDialog(log) != true) throw new ArgumentException("Select the supporting document to record this decision.");
                using var input = File.OpenRead(pick.FileName);
                Rules.Require(input.Length > 0, "Empty evidence file.");
                string digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input));
                Rules.Require(!current.Approvals.Any(a => a.RevisionHash == revision.Hash && a.EvidenceHash == digest),
                    "This file is already recorded for this revision.");
                var entry = new Approval(revision.Number, revision.Hash, DateTimeOffset.UtcNow, name.Text.Trim(), decision.Text, digest);
                Commit(current with { Approvals = [.. current.Approvals, entry] }, SelectedTrace?.Id);
            });
        });
        d.Add(evidence);
        var kind = d.Choice("New revision", 0, "Quotation", "Drywall agreement", "Change order", "Residential agreement", "Commercial subcontract", "Labour-only agreement", "Supply-and-install agreement");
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
            Rules.Require(kind.Text!="Labour-only agreement" || (!current.Terms.Supply && current.Extras.Supplies.Length==0),"Exclude material supply for a labour-only agreement.");
            Rules.Require(kind.Text!="Supply-and-install agreement" || (current.Terms.Supply && current.Extras.HangingRate.HasValue),"Include supply and hanging before drafting this agreement.");
            Readiness.RequireCustomerReady(current);
            var document = Revision.Create(current, kind.Text, scope.Text, schedule.Text, payment.Text, terms.Text,
                $"{client.Text} • {sale.Text} • {deposit.Text}", prior.SelectedIndex);
            Commit(current with { Revisions = [.. history, document] }, SelectedTrace?.Id);
            Status.Text = $"Saved R{document.Number}. Open Documents to print this revision.";
        });
    });
}
