using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Drywall;

public record Revision(int Number, DateTimeOffset Created, string Kind, string Html, string Hash)
{
    public static string Digest(string html) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(html)));
    public void Verify() => Rules.Require(Digest(Html) == Hash, "Document checksum mismatch.");
    public static Revision Create(Project project, string kind, string scope, string schedule, string payment,
        string terms, string context, int prior)
    {
        var q = project.Calculate();
        Rules.Require(q.Total.HasValue && q.Area.Installed > 0 && !string.IsNullOrWhiteSpace(project.Company)
            && !string.IsNullOrWhiteSpace(project.Customer) && !string.IsNullOrWhiteSpace(project.Address),
            "Enter company, customer, site, quantities, costs and tax first.");
        Rules.Require(new[] {scope, schedule, payment, terms}.All(x => !string.IsNullOrWhiteSpace(x)), "Complete all document fields.");
        Rules.Require(prior >= 0 && prior <= project.Revisions.Length && (prior > 0 || kind != "Change order"), "Choose a prior revision for a change order.");
        var created = DateTimeOffset.UtcNow;
        var number = project.Revisions.Length + 1;
        string Encode(string text) => WebUtility.HtmlEncode(text);
        string Cash(decimal? value) => value!.Value.ToString("C2", CultureInfo.GetCultureInfo("en-CA"));
        var html = new StringBuilder("""
            <!doctype html><html lang="en"><meta charset="utf-8"><title>Drywall project document</title>
            <style>body{font:16px/1.45 Arial;color:#142c3f;max-width:760px;margin:36px auto;padding:0 24px}
            h1{border-top:6px solid #006f63;padding-top:18px}h2{font-size:17px;color:#006f63;margin-bottom:4px}
            p{white-space:pre-wrap;overflow-wrap:anywhere;margin-top:0}section{break-inside:avoid}</style><body>
            """);
        void Section(string title, string value) => html.Append($"<section><h2>{Encode(title)}</h2><p>{Encode(value)}</p></section>");
        html.Append($"<h1>{Encode(project.Company)}</h1>");
        Section($"{kind} • Draft for review", $"Revision {number} • {created:u} • {project.Id:N}");
        Section("Project", $"{project.Name}\n{project.Address}\n{project.Customer} • {project.Contact}");
        if (prior > 0) Section("Related revision", $"R{prior} • {project.Revisions[prior - 1].Hash}");
        Section(kind == "Change order" ? "Proposed changes" : "Work and drawing references", scope);
        Section("Level 4 finishing", string.Join("\n", q.Surfaces.Select(x => $"{SurfaceKind.Label(x.Kind)}: {x.Area:N2} sq ft")) + $"\nTotal finish area: {q.Area.Installed:N2} sq ft");
        Section("Board and installation", (project.Terms.Supply ? string.Join("\n", q.Materials.Select(x =>
            $"{x.Product.Name} • {x.Product.Width:G29} × {x.Product.Length:G29} ft • {x.Sheets:N0} sheets")) : "Board supply excluded")
            + (project.Extras.HangingRate.HasValue ? "\nHanging included" : "\nHanging excluded"));
        // The same items as on the customer PDF, by name only: anything with a cost is in the price, so nothing is
        // called excluded beside them.
        var extra = project.Extras.Expenses.Where(e => e.Amount > 0).Select(e => e.Name).Concat(project.Extras.Other > 0 ? ["Other job items"] : []).ToArray();
        if (extra.Length > 0) Section("Additional scope included", string.Join(", ", extra));
        if (project.Extras.Supplies.Length > 0 || extra.Length == 0) Section("Additional supplies", project.Extras.Supplies.Length == 0 ? "Excluded" : string.Join(", ", project.Extras.Supplies.Select(x => x.Name)));
        Section("Schedule", schedule);
        Section(kind == "Change order" ? "Revised full project price • CAD" : "Project price • CAD",
            $"Subtotal {Cash(q.Subtotal)} • Tax ({project.Terms.Tax:G29}%) {Cash(q.Tax)} • Total {Cash(q.Total)}");
        Section("Payment and validity", payment);
        Section("Exclusions, warranty and other terms", terms);
        Section("Review required", context + "\nConfirm the applicable contract terms, notices, licensing, payment rules and any required holdbacks before signing. This draft does not authorize work.");
        html.Append("</body></html>");
        string body = html.ToString();
        return new(number, created, kind, body, Digest(body));
    }
}
