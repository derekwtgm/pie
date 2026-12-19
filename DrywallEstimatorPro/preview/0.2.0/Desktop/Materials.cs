using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using static Drywall.Dialog;

namespace Drywall;

public partial class Main
{
    void Catalogue(object sender, RoutedEventArgs e)
    {
        var d = new Dialog(this, "Project board catalogue", "Save board", 540);
        var entries = current.Catalogue;
        var select = d.Choice("Edit a product or add one", 0, entries.Select(x => x.Name).Prepend("Add new product").ToArray());
        var name = d.Field("Product name, thickness and grade", "", 48);
        var width = d.Field("Width in feet", 4);
        var length = d.Field("Length in feet", 12);
        var price = d.Field("Supplier price per sheet, CAD");
        d.Note("Changes apply to every layer using this product. Set the default sheet in Board & pricing.");
        select.SelectionChanged += (_, _) =>
        {
            var product = select.SelectedIndex > 0 ? entries[select.SelectedIndex - 1] : new Board("", 4, 12, null);
            name.Text = product.Name;
            width.Text = product.Width.ToString("G29", System.Globalization.CultureInfo.InvariantCulture);
            length.Text = product.Length.ToString("G29", System.Globalization.CultureInfo.InvariantCulture);
            price.Text = product.Price?.ToString("G29", System.Globalization.CultureInfo.InvariantCulture) ?? "";
        };
        d.Run(() =>
        {
            var product = new Board(name.Text.Trim(), Number(width), Number(length), Optional(price));
            var list = entries.ToList();
            if (select.SelectedIndex == 0) list.Add(product);
            else list[select.SelectedIndex - 1] = product;
            Commit(current with { Catalogue = list.ToArray() }, SelectedTrace?.Id);
        });
    }

    void AssemblyDialog(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var trace = SelectedTrace ?? throw new ArgumentException("Select a wall or ceiling first.");
        var d = new Dialog(this, "Board layers", "Apply", 560);
        d.Note("Choose layers from framing outward. Only the outer face receives Level 4 finishing. Add products under Catalogue.");
        var choices = current.Catalogue.Select(b => $"{b.Name}   {b.Width:G29} × {b.Length:G29} ft")
            .Prepend("Project default").Prepend("No layer").ToArray();
        ComboBox[] Face(string title, int[] ids) => Enumerable.Range(0, 6)
            .Select(i => d.Choice($"{title}   /   Layer {i + 1}", i < ids.Length ? ids[i] + 1 : 0, choices)).ToArray();
        var reference=d.Field("Assembly and drawing reference • verify listed requirements separately",trace.AssemblyReference,160);
        var rise=trace.Ceiling?d.Field("Ceiling rise per 12 horizontal units (0 flat, trace differing pitches separately)",trace.RisePer12):null;
        var kinds = (trace.Ceiling ? SurfaceKind.CeilingKinds : SurfaceKind.WallKinds).Prepend("Automatic").ToArray();
        var surface = d.Choice($"Surface type on the estimate • automatic now: {SurfaceKind.Of(trace with { Surface = null })}",
            trace.Surface == null ? 0 : Array.IndexOf(kinds, trace.Surface), kinds);
        var a = Face(trace.Ceiling ? "Ceiling" : "Face A", trace.FaceA);
        var b = trace.Sides == 2 && !trace.Ceiling ? Face("Face B", trace.FaceB) : null;
        static int[] ReadFace(ComboBox[] boxes)
        {
            var ids = boxes.Select(x => x.SelectedIndex - 1).ToArray();
            var layers = ids.TakeWhile(x => x >= 0).ToArray();
            Rules.Require(layers.Length > 0 && ids.Skip(layers.Length).All(x => x < 0), "Start at layer 1 and leave no gaps.");
            return layers;
        }
        d.Run(() => Replace(trace with { Surface = surface.SelectedIndex <= 0 ? null : kinds[surface.SelectedIndex], AssemblyReference=reference.Text.Trim(), RisePer12=rise==null?0:Number(rise), FaceA = ReadFace(a), FaceB = b == null ? trace.FaceB : ReadFace(b) }));
    });

    void Order(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var q = current.Calculate();
        var d = new Dialog(this, "Preliminary board order", "Export CSV", 600);
        d.Note($"Includes {current.Terms.Waste:G29}% waste. Review cuts and sheet layout before ordering. Internal supplier prices included.");
        foreach (var line in q.Materials)
            d.Note($"{line.Product.Name}   •   {line.Product.Width:G29} × {line.Product.Length:G29} ft\n{line.Area:N2} sq ft   /   {line.Sheets:N0} sheets   /   {Cash(line.Cost)}");
        foreach(var supply in current.Extras.Supplies)
            d.Note($"{supply.Name} • {q.Area.Installed/supply.Coverage:N3} theoretical • order {supply.Quantity(q.Area.Installed):N0} packages");
        d.Run(() =>
        {
            var save = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "Material-order.csv" };
            if (save.ShowDialog(d) != true) return;
            using var stream = new System.IO.FileStream(save.FileName, System.IO.FileMode.CreateNew);
            using var writer = new System.IO.StreamWriter(stream, new System.Text.UTF8Encoding(true));
            writer.WriteLine("Product,Width ft,Length ft,Board sq ft,Waste percent,Sheets,Unit CAD,Total CAD");
            foreach (var line in q.Materials)
            {
                string name = line.Product.Name.Replace("\"", "\"\"");
                if ("=+-@".Contains(name.TrimStart()[0])) name = "'" + name;
                writer.WriteLine(FormattableString.Invariant($"\"{name}\",{line.Product.Width},{line.Product.Length},{line.Area},{current.Terms.Waste},{line.Sheets},{line.Product.Price},{line.Cost}"));
            }
            if(current.Extras.Supplies.Length>0)
            {
                writer.WriteLine();
                writer.WriteLine("Supply,Exposed sq ft,Sq ft per package,Theoretical packages,Order packages,Unit CAD,Total CAD");
                foreach(var supply in current.Extras.Supplies)
                {
                    var name=supply.Name.Replace("\"","\"\"");
                    if(name.TrimStart().Length>0 && "=+-@".Contains(name.TrimStart()[0])) name="'"+name;
                    var count=supply.Quantity(q.Area.Installed);
                    writer.WriteLine(FormattableString.Invariant($"\"{name}\",{q.Area.Installed},{supply.Coverage},{q.Area.Installed/supply.Coverage},{count},{supply.UnitCost},{count*supply.UnitCost}"));
                }
            }
        });
    });
}
