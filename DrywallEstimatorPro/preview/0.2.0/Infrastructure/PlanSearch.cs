using System.Runtime.InteropServices;

namespace Drywall;

public record SearchHit(int Page, string Context)
{
    public override string ToString() => $"Page {Page}   •   {Context}";
}

public sealed partial class Blueprint
{
    [DllImport(Lib)] static extern nint FPDFText_LoadPage(nint page);
    [DllImport(Lib)] static extern int FPDFText_CountChars(nint text);
    [DllImport(Lib)] static extern int FPDFText_GetText(nint text, int start, int count, [Out] ushort[] buffer);
    [DllImport(Lib)] static extern void FPDFText_ClosePage(nint text);

    string ReadText(int number)
    {
        lock (Gate)
        {
            Rules.Require(doc != 0 && number >= 1 && number <= Count, "Page outside drawing.");
            var page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, $"Unable to open page {number}.");
            try
            {
                var text = FPDFText_LoadPage(page);
                Rules.Require(text != 0, $"Unable to read page {number}.");
                try
                {
                    int count = FPDFText_CountChars(text);
                    Rules.Require(count is >= 0 and <= 2000000, $"Unsupported character count on page {number}.");
                    if (count == 0) return "";
                    var data = new ushort[2 * count + 1];
                    int length = FPDFText_GetText(text, 0, count, data);
                    return new string(MemoryMarshal.Cast<ushort, char>(data.AsSpan(0, Math.Max(0, length - 1))));
                }
                finally { FPDFText_ClosePage(text); }
            }
            finally { FPDF_ClosePage(page); }
        }
    }

    public Task<List<SearchHit>> Tags(CancellationToken token) => Task.Run(() =>
    {
        var pattern = new System.Text.RegularExpressions.Regex(@"\b[DW][- ]?\d{1,4}[A-Z]?\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));
        var pages = new SortedDictionary<string, SortedSet<int>>();
        for (int page = 1; page <= Count; page++)
        {
            token.ThrowIfCancellationRequested();
            foreach (System.Text.RegularExpressions.Match match in pattern.Matches(ReadText(page)))
            {
                string tag = match.Value.ToUpperInvariant();
                if (!pages.TryGetValue(tag, out var found)) pages[tag] = found = [];
                found.Add(page);
            }
        }
        var hits = new List<SearchHit>();
        foreach (var (tag, found) in pages)
        {
            var refs = string.Join(", ", found.Take(20)) + (found.Count > 20 ? "…" : "");
            foreach (int page in found)
                hits.Add(new(page, $"{tag}    •    Pages {refs}"));
        }
        return hits;
    }, token);

    public Task<List<SearchHit>> Search(string query, CancellationToken token) => Task.Run(() =>
    {
        query = query.Trim();
        Rules.Require(query.Length > 0, "Enter a drawing reference, dimension or tag.");
        var hits = new List<SearchHit>();
        for (int page = 1; page <= Count; page++)
        {
            token.ThrowIfCancellationRequested();
            var text = ReadText(page).Replace('\r', ' ').Replace('\n', ' ');
            int index = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (index < 0) continue;
            int start = Math.Max(0, index - 30);
            hits.Add(new(page, text.Substring(start, Math.Min(query.Length + 64, text.Length - start))));
        }
        return hits;
    }, token);
}
