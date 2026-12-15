using System.Windows;
using System.Windows.Controls;

namespace Drywall;

public partial class Main
{
    async void SearchPlans(object sender, RoutedEventArgs e)
    {
        if (drawing == null || !Discard()) return;
        var d = new Dialog(this, "Search drawing text", "Go to page", 650);
        var query = d.Field("Door tag, dimension or sheet reference");
        var search = new Button { Content = "Search all pages" };
        d.Add(search);
        var note = d.Note("Searches embedded PDF text. Image-only pages need OCR.");
        var list = new ListBox { Height = 280 };
        d.Add(list);
        using var cancel = new CancellationTokenSource();
        var source = drawing;
        search.Click += async (_, _) =>
        {
            query.IsEnabled = search.IsEnabled = false;
            list.ItemsSource = null;
            note.Text = "Searching…";
            try
            {
                var hits = await source.Search(query.Text, cancel.Token);
                list.ItemsSource = hits;
                note.Text = $"{hits.Count} matching pages. First match shown per page.";
                if (hits.Count > 0) list.SelectedIndex = 0;
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { note.Text = ex.Message; }
            finally { query.IsEnabled = search.IsEnabled = true; }
        };
        query.TextChanged += (_, _) => list.ItemsSource = null;
        int target = page;
        bool go = d.Run(() =>
        {
            var hit = list.SelectedItem as SearchHit ?? throw new ArgumentException("Select a matching page.");
            target = hit.Page;
        });
        cancel.Cancel();
        if (go) await Navigate(target);
    }
}
