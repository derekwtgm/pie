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
        var tags = new CheckBox { Content = "Index possible door and window tags (D1, W-02) instead" };
        d.Add(tags);

        var search = new Button { Content = "Search all pages" };
        d.Add(search);
        var note = d.Note("Searches embedded PDF text. Image-only pages need OCR.");
        var list = new ListBox { Height = 280 };
        d.Add(list);
        tags.Click += (_, _) => list.ItemsSource = null;
        using var cancel = new CancellationTokenSource();
        var source = drawing;
        search.Click += async (_, _) =>
        {
            tags.IsEnabled = query.IsEnabled = search.IsEnabled = false;
            list.ItemsSource = null;
            note.Text = "Searching…";
            try
            {
                var hits = tags.IsChecked == true ? await source.Tags(cancel.Token) : await source.Search(query.Text, cancel.Token);
                list.ItemsSource = hits;
                note.Text = tags.IsChecked == true ? $"{hits.Count} tag and page pairs. Check against schedules." : $"{hits.Count} matching pages. First match shown per page.";
                if (hits.Count > 0) list.SelectedIndex = 0;
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { note.Text = ex.Message; }
            finally { tags.IsEnabled = query.IsEnabled = search.IsEnabled = true; }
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
