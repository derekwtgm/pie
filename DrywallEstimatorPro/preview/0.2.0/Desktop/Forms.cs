using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Drywall.Dialog;
namespace Drywall;

public partial class Main
{
    void Create(object sender, RoutedEventArgs e) => ProjectForm(new(), true);
    void Details(object sender, RoutedEventArgs e) => ProjectForm(current, false);
    void ProjectForm(Project p, bool fresh)
    {
        if (!Discard()) return;
        var dlg = new Dialog(this, fresh ? "New project" : "Project details");
        var name = dlg.Field("Project name  •  required", p.Name);
        var site = dlg.Field("Site address", p.Address, 105);
        var company = dlg.Field("Your business name", p.Company, 65);
        var customer = dlg.Field("Customer name", p.Customer);
        var contact = dlg.Field("Customer email or phone", p.Contact);
        dlg.Note("Enter your business and customer names before PDF export. Each project stores its own customer details.");
        dlg.Run(() =>
        {
            var changed = p with { Name = name.Text.Trim(), Address = site.Text.Trim(), Customer = customer.Text.Trim(), Contact = contact.Text.Trim(), Company = company.Text.Trim() };
            edits.Save(current,changed,x=>store.Save(x));
            if (fresh) Reset();
            current = changed; Refresh();
        });
    }
    void PricingDialog(object sender, RoutedEventArgs e)
    {
        var t = current.Terms; var p = current.Profile;
        var d = new Dialog(this, "Board & pricing", "Apply", 555);
        var method = d.Choice("Selling method", (int)t.Method, "Level 4 selling rate  •  labour only", "Target margin on selling price", "Markup on cost");
        var scope = d.Choice("Board supply (additional costs set separately)", t.Supply ? 1 : 0, "Exclude board supply", "Include board supply");
        var rate = d.Field("Level 4 selling rate  /  installed sq ft, CAD", p.FinishRate);
        var profit = d.Field("Target margin or markup, %", t.Profit);
        var tax = d.Field("Tax, %  •  required to export, enter 0 if appropriate", t.Tax);
        var labour = d.Field("Internal finishing labour cost  /  installed sq ft, CAD", t.LabourCost);
        var cost = d.Field("Board cost  /  sheet, CAD", t.SheetCost);
        var overhead = d.Field("Overhead on included direct costs, %", t.Overhead);
        d.Note("Sheet count is preliminary. Verify cuts and layout before ordering.");
        var standard = d.Choice("Board size, ft", 0, "Custom or current", "4 × 8", "4 × 9", "4 × 10", "4 × 12", "4 × 14", "4 × 16", "4.5 × 12");
        var width = d.Field("Board width, ft", t.Width);
        var length = d.Field("Board length, ft", t.Length);
        var waste = d.Field("Waste allowance, %", t.Waste);
        var crew = d.Field("Finishing crew size", p.Crew);
        var low = d.Field("Low production, sq ft per crew week", p.Low);
        var high = d.Field("High production, sq ft per crew week", p.High);
        var preview = d.Note("");
        preview.Foreground = (Brush)FindResource("Teal");
        Project Read() => current with
        {
            Profile = new(Integer(crew), Integer(low), Integer(high), Number(rate)),
            Terms = new(Number(width), Number(length), Number(waste), Optional(cost), Optional(labour), Number(overhead),
                Number(profit), Optional(tax), (Pricing)method.SelectedIndex, scope.SelectedIndex == 1)
        };
        void Preview()
        {
            try
            {
                var q = Read().Calculate();
                preview.Text = $"{q.Sheets:N0} sheets   /   Subtotal {Cash(q.Subtotal)}   /   Total {Cash(q.Total)}";
            }
            catch (Exception ex) { preview.Text = ex.Message; }
        }
        void Mode()
        {
            bool fixedRate = method.SelectedIndex == 0;
            if (fixedRate) scope.SelectedIndex = 0;
            scope.IsEnabled = profit.IsEnabled = !fixedRate; rate.IsEnabled = fixedRate;
            Preview();
        }
        standard.SelectionChanged += (_, _) =>
        {
            int i = standard.SelectedIndex;
            if (i <= 0) return;
            width.Text = i == 7 ? "4.5" : "4"; length.Text = new[] { "", "8", "9", "10", "12", "14", "16", "12" }[i];
        };
        foreach (var box in new[] { rate, profit, tax, labour, cost, overhead, width, length, waste, crew, low, high })
            box.TextChanged += (_, _) => Preview();
        scope.SelectionChanged += (_, _) => Preview();
        method.SelectionChanged += (_, _) => Mode();
        Mode(); d.Run(() => Commit(Read()));
    }
    void WallForm(Trace t, bool add)
    {
        var d = new Dialog(this, add ? "Wall run" : "Edit wall run");
        var height = d.Field("Wall height • decimal feet or feet and inches", add ? null : t.Height);
        height.IsEnabled=t.Tops==null;
        if(t.Tops!=null) d.Note("Maximum shown. Edit the profile in Heights.");
        var sides = d.Choice("Boarded faces", t.Sides - 1, "One side", "Both sides");
        if (t.Arc() is WallArc arc)
        {
            sides.IsEnabled=false;
            d.Note($"Curved face • {arc.Feet(current.Scales[page]):N2} ft run, {(decimal)arc.Radius*current.Scales[page].Factor:N2} ft radius. Trace the other face separately. Verify material bend limits.");
        }
        var openings = t.Openings.ToList();
        d.Note("Openings are deducted from every boarded face. Add an opening after saving the run.");
        if (openings.Count > 0)
        {
            var list = new ListBox { Height = 135 };
            void Update() => list.ItemsSource = openings.Select(o =>
                o.Segment is int i ? $"S{i + 1} +{o.Offset:G29} ft   {o.Width:G29} × {o.Height:G29} ft   sill {o.Sill:G29} ft"
                    : $"{o.Count} × unplaced    {o.Width:G29} by {o.Height:G29} ft").ToArray();
            Update(); d.Add(list);
            var remove = new Button { Content = "Remove selected opening" };
            remove.Click += (_, _) => { if (list.SelectedIndex >= 0) { openings.RemoveAt(list.SelectedIndex); Update(); } };
            d.Add(remove);
        }
        d.Run(() =>
        {
            var changed = t with { Height = Vertical.Dimension(height.Text), Sides = sides.SelectedIndex + 1, Openings = openings.ToArray() };
            if(changed.Height!=t.Height) changed=changed with {HeightSource=PickedNotes.ByHand(t),HeightStatus=t.Locked?HeightStatus.Confirmed:null};
            if (add) Commit(current.Add(changed), changed.Id, true);
            else Replace(changed);
        });
    }
    Trace GetWall()
    {
        var t = SelectedTrace;
        Rules.Require(t != null && !t.Ceiling, "Select a wall in the list for this page.");
        return t!;
    }
    void Replace(Trace t, bool clear = false) => Commit(current with { Traces = current.Traces.Select(x => x.Id == t.Id ? t with {Reviewed=false} : x).ToArray() }, t.Id, clear);
    void Edit(object sender, RoutedEventArgs e) => Guard(() => WallForm(GetWall(), false));
    void AddOpening(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var t = GetWall();
        var d = new Dialog(this, "Deduct openings", "Add");
        if (t.ArcThrough!=null) d.Note("Use the developed width and offset along this curve. S1 begins at your first point.");
        var w = d.Field("Opening width, ft");
        var h = d.Field("Opening height, ft");
        var n = d.Field("Number of identical openings", 1);
        var segments = Enumerable.Range(0, t.Points.Length - 1)
            .Select(i => $"S{i + 1}   •   {t.SegmentFeet(i, current.Scales[page]):N2} ft")
            .Prepend("Unplaced deduction only").ToArray();
        var segment = d.Choice("Wall segment", 0, segments);
        var offset = d.Field("Distance from segment start to opening edge, ft", 0);
        var sill = d.Field("Sill above floor, ft (0 for doors)", 0);
        offset.IsEnabled = sill.IsEnabled = false;
        segment.SelectionChanged += (_, _) =>
        {
            bool placed = segment.SelectedIndex > 0;
            offset.IsEnabled = sill.IsEnabled = placed;
            n.IsEnabled = !placed;
            if (placed) n.Text = "1";
        };
        // Geometry-filtered inventory choices
        OpeningFinding? linked=null;
        var options=current.Findings.Where(x=>x.Page==t.Page)
            .Select(x=>(item:x,location:x.Locate(t,current.Scales[t.Page])))
            .Where(x=>x.location.HasValue).ToArray();
        if(options.Length>0)
        {
            var pick=d.Choice("Nearby scan suggestions • verify segment and sill",0,options.Select(x=>
                $"{x.item} • S{x.location!.Value.Segment+1} +{x.location.Value.Offset:0.##} ft").Prepend("Manual").ToArray());
            pick.SelectionChanged+=(_,_)=>{
                linked=null;
                if(pick.SelectedIndex<=0) { segment.SelectedIndex=0; w.Text=h.Text=""; offset.Text=sill.Text="0"; return; }
                var option=options[pick.SelectedIndex-1];
                linked=option.item;
                segment.SelectedIndex=option.location!.Value.Segment+1;
                offset.Text=option.location.Value.Offset.ToString(System.Globalization.CultureInfo.InvariantCulture);
                w.Text=linked.Width.ToString(System.Globalization.CultureInfo.InvariantCulture);
                h.Text=linked.Height.ToString(System.Globalization.CultureInfo.InvariantCulture);
                sill.Text=linked.Sill?.ToString(System.Globalization.CultureInfo.InvariantCulture)??"";
            };
        }
        var shape=d.Choice("Opening profile • height to crown",0,"Rectangular","Semicircular arch","Full height without head");
        shape.SelectionChanged+=(_,_)=>{
            if(shape.SelectedIndex==2) {h.Text=t.Height.ToString(System.Globalization.CultureInfo.InvariantCulture); sill.Text="0";}
        };
        var min=d.Field("Minimum deductible area per opening, sq ft",0);
        var depth=d.Field("Return depth, ft • enter on one face only",0);
        var bottom=d.Choice("Return edges",0,"Head and jambs","Head, jambs and sill");
        d.Note($"Deducted on {t.Sides} face(s). S labels mark segment starts in trace order. Only placed openings are checked for overlap.");
        d.Run(() =>
        {
            var opening = new Opening(Feet.Parse(w.Text), Feet.Parse(h.Text), Integer(n))
            {Shape=(OpeningShape)shape.SelectedIndex,DeductMinimum=Number(min),ReturnDepth=Feet.Parse(depth.Text),BottomReturn=bottom.SelectedIndex==1,
             Source=linked==null?null:new(page,linked.Center,linked.Strong?"Strong":"Review",linked.Evidence,linked.Width,linked.ToString())};
            Rules.Require(linked==null || segment.SelectedIndex>0,"Place the selected opening on a segment.");
            if (segment.SelectedIndex > 0)
                opening = opening with { Segment = segment.SelectedIndex - 1, Offset = Feet.Parse(offset.Text), Sill = Feet.Parse(sill.Text) };
            Replace(t with { Openings = [.. t.Openings, opening] });
        });
    });
    void Remove(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var t = SelectedTrace ?? throw new ArgumentException("Select a trace on this page first.");
        if (Ask("Remove this measurement and its opening deductions?"))
            Commit(current with { Traces = current.Traces.Where(a => a.Id != t.Id).ToArray() });
    });
    void Reference()
    {
        var d = new Dialog(this, "Calibrate page " + page, "Set scale");
        var length = d.Field("Actual distance • decimal feet or feet and inches");
        d.Note("Use a known dimension in the same view as your takeoff. Only one scale is supported on each page.");
        var a = draft[0]; var b = draft[1];
        if (!d.Run(() =>
        {
            Calibration c = new(a, b, Feet.Parse(length.Text));
            var f = c.Factor;
            if (current.Scales.TryGetValue(page, out var old))
            {
                var delta = 100 * (f / old.Factor - 1);
                Rules.Require(Ask($"Linear scale change {delta:+0.00;-0.00;0.00}%. Recalculate all traces on page {page}?"), "Scale unchanged.");
            }
            Commit(current.Calibrate(page, c), null, true);
        })) ClearDraft();
    }
}
