using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// Heights worked out from level markers rather than printed as notes. Each result has
// geometric or numeric evidence: a bare dimension counts only when it equals the exact
// difference between two compatible markers on the same sheet and sits between them;
// a bare spot elevation counts only near the drawing set's own project datum.
public static class Datums
{
    static readonly Regex MetricDim=new(@"^(?:\d{3,5}|\d{1,2} \d{3})$",RegexOptions.NonBacktracking);
    static readonly Regex ImperialDim=new(@"^\d{1,3}'\s*-?\s*\d{1,2}(?:\s+\d{1,2}/\d{1,2})?""?$",RegexOptions.NonBacktracking);
    static readonly Regex MetricSpot=new(@"^(?:\d{5,6}|\d{2,3} \d{3}|\d{2,3}\.\d{3})$",RegexOptions.NonBacktracking);
    static readonly Regex FootSpot=new(@"^\d{2,4}\.\d{1,2}'$",RegexOptions.NonBacktracking);

    // Marker value in whole units of its system: millimetres, or sixteenths of an inch.
    // Markers whose unit is unknown (two decimals, no unit) take part in nothing.
    public static (string System,long Units)? Measure(HeightNote n)
    {
        if(!n.HasValue || n.Rise!=null) return null;
        if(n.Unit is Vertical.MillimetresInferred or Vertical.MetricDrawing or "m assumed" or Vertical.MetresMetric)
            return ("metric",(long)Math.Round(n.Feet*304.8m));
        if(n.Unit==null && n.Line.Contains('\'')) return ("imperial",(long)Math.Round(n.Feet*192m));
        return null;
    }
    static bool IsFloor(HeightNote n)=>n.Surface is "Level" or "Floor";
    static string? Above(HeightNote hi)=>hi.Surface switch
    {
        "Structure" or "Structure AFF"=>"Structure AFF",
        "Top" or "Top AFF"=>"Top AFF",
        "Plate"=>"Plate",
        "Level" or "Floor"=>"Floor to floor",
        "Ceiling datum"=>"Ceiling",
        _=>null
    };

    // The height difference between two elevations, only when they are comparable:
    // same sheet, same unit system and not mixing a geodetic or relative-to-floor value.
    public static decimal? Difference(HeightNote low,HeightNote high)
    {
        if(low.Page!=high.Page || Vertical.IsElevation(low) || Vertical.IsElevation(high)) return null;
        if(Measure(low) is not var (a,x) || Measure(high) is not var (b,y) || a!=b) return null;
        return a=="metric" ? decimal.Round((y-x)/304.8m,6) : (y-x)/192m;
    }

    public static IEnumerable<HeightNote> Between(int page,IReadOnlyList<HeightNote> notes,IReadOnlyList<TextPiece> pieces,string sheet)
    {
        var markers=notes.Where(n=>n.At!=null && !n.General && Measure(n)!=null && Above(n)!=null).ToList();
        if(markers.Count<2) yield break;
        var printed=notes.Select(n=>Vertical.Normal(n.Line)).ToHashSet();
        foreach(var piece in pieces)
        {
            var t=Vertical.Normal(piece.Text);
            if(piece.Size<=0 || printed.Contains(t)) continue;
            (string System,long Units)? dim=null;
            if(MetricDim.IsMatch(t)) dim=("metric",long.Parse(t.Replace(" ",""),CultureInfo.InvariantCulture));
            else if(ImperialDim.IsMatch(t))
            {
                try{dim=("imperial",(long)Math.Round(Feet.Parse(t.EndsWith('"')||!Regex.IsMatch(t,@"'\s*-?\s*\d")?t:t+"\"")*192m));}
                catch(ArgumentException){}
            }
            if(dim is not var (system,units) || units<=0) continue;
            var found=new List<(HeightNote Lo,HeightNote Hi,double Gap)>();
            foreach(var lo in markers.Where(IsFloor))
            foreach(var hi in markers)
            {
                if(ReferenceEquals(lo,hi) || Measure(lo)!.Value.System!=system || Measure(hi)!.Value.System!=system) continue;
                if(Measure(hi)!.Value.Units-Measure(lo)!.Value.Units!=units) continue;
                // Higher elevations are drawn higher up the sheet; the dimension text lies between them.
                double top=hi.At!.Value.Y,bottom=lo.At!.Value.Y;
                if(top>=bottom || piece.At.Y<=top-piece.Size || piece.At.Y>=bottom+piece.Size) continue;
                double gap=Math.Min(Math.Abs(piece.At.X-lo.At.Value.X),Math.Abs(piece.At.X-hi.At.Value.X));
                if(gap>250) continue;
                found.Add((lo,hi,gap));
            }
            if(found.Count==0 || found.Select(f=>Above(f.Hi)).Distinct().Count()>1) continue;
            var best=found.OrderBy(f=>f.Gap).ThenBy(f=>f.Lo.Line,StringComparer.Ordinal).ThenBy(f=>f.Hi.Line,StringComparer.Ordinal).First();
            decimal feet=system=="metric"?units/304.8m:units/192m;
            yield return new HeightNote(page,Above(best.Hi)!,feet,$"{piece.Text.Trim()} ({best.Lo.Line.Trim()} to {best.Hi.Line.Trim()})",sheet)
                {At=piece.At,Level=best.Lo.Level,Unit=system=="metric"?Vertical.MillimetresInferred:null};
        }
    }

    // Bare spot elevations. Metric: five-digit millimetres or three-decimal metres within
    // 2 m below to 10 m above the set's own floor levels, and only where those levels are
    // at least 50 m (a project datum, which ordinary plan dimensions do not reach).
    // Decimal feet with a foot mark: within 10 ft below to 40 ft above decimal-foot floor levels.
    public static IEnumerable<HeightNote> Spots(IReadOnlyList<HeightNote> notes,IReadOnlyDictionary<int,(List<TextPiece> Pieces,string Sheet)> pages)
    {
        var floors=notes.Where(n=>IsFloor(n) && !n.General).ToList();
        var metric=floors.Select(Measure).Where(m=>m?.System=="metric").Select(m=>m!.Value.Units).Where(u=>u>=50000).ToList();
        var feet=floors.Where(n=>n.Unit==null && Regex.IsMatch(n.Line,@"\d\.\d{1,2}'")).Select(n=>n.Feet).ToList();
        if(metric.Count==0 && feet.Count==0) yield break;
        var printed=notes.Select(n=>(n.Page,Vertical.Normal(n.Line))).ToHashSet();
        // Elevations and sections print level markers; bare numbers there repeat those markers.
        var marked=notes.Where(n=>n.Surface is "Level" or "Floor" or "Structure" or "Structure AFF" or "Top" or "Plate" && !Vertical.IsElevation(n) && !n.General)
            .Select(n=>n.Page).ToHashSet();
        foreach(var (page,(pieces,sheet)) in pages.Where(x=>!marked.Contains(x.Key)).OrderBy(x=>x.Key))
        foreach(var piece in pieces)
        {
            var t=Vertical.Normal(piece.Text);
            if(printed.Contains((page,t))) continue;
            if(metric.Count>0 && MetricSpot.IsMatch(t))
            {
                bool metres=t.Contains('.');
                long mm=metres?(long)Math.Round(decimal.Parse(t,CultureInfo.InvariantCulture)*1000):long.Parse(t.Replace(" ",""),CultureInfo.InvariantCulture);
                if(mm<metric.Min()-2000 || mm>metric.Max()+10000) continue;
                yield return new HeightNote(page,"Floor",mm/304.8m,"SPOT EL "+piece.Text.Trim(),sheet)
                    {At=piece.At,Unit=metres?"m assumed":Vertical.MillimetresInferred};
            }
            else if(feet.Count>0 && FootSpot.IsMatch(t))
            {
                var v=decimal.Parse(t[..^1],CultureInfo.InvariantCulture);
                if(v<feet.Min()-10 || v>feet.Max()+40) continue;
                yield return new HeightNote(page,"Floor",v,"SPOT EL "+piece.Text.Trim(),sheet){At=piece.At};
            }
        }
    }
}
