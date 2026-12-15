using System.Text.RegularExpressions;

namespace Drywall;

public record PlanEvidence(int Page,string Room,string Description,decimal? Height,bool Acoustic,string Text)
{
    static readonly Regex Rooms=new(@"\b(?:BEDROOM|BATHROOM|BATH|KITCHEN|LIVING|DINING|GARAGE|LAUNDRY|OFFICE|CORRIDOR|HALL|CLOSET|MECHANICAL)(?: +(?:ROOM|[0-9]{1,4}[A-Z]?))?\b");
    static readonly Regex HeightText=new("""\b(?:CLG|CEILING|WALL)\.? *(?:HEIGHT|HT)?\.? *[:=\-]? *(?<h>\d{1,2} *'(?: *-? *\d{1,2}(?:\.\d+)? *")?|\d{3,5} *MM)""");
    static readonly Regex Features=new(@"\b(?:VAULTED|CATHEDRAL|SLOPE[D]?|DROPPED|BULKHEAD|SOFFIT|TO (?:STRUCTURAL )?DECK|FLOOR TO FLOOR|STAIRWELL|REFLECTED CEILING PLAN)\b");
    static readonly Regex Suspended=new(@"\b(?:ACT|ACOUSTI(?:C|CAL) (?:CEILING|TILE))\b");
    public static IEnumerable<PlanEvidence> Read(int page,string text)
    {
        foreach(string raw in text.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries))
        {
            if(raw.Length>500) continue;
            string line=Regex.Replace(raw.Trim().ToUpperInvariant().Replace('′',(char)39).Replace('″','"'),@"\s+"," ");
            var features=Features.Matches(line);
            bool acoustic=Suspended.IsMatch(line);
            var heights=HeightText.Matches(line);
            if(!acoustic && features.Count==0 && heights.Count==0) continue;
            var names=Rooms.Matches(line);
            string room=names.Count==1?names[0].Value:"";
            string description=string.Join(", ",features.Select(m=>m.Value));
            if(heights.Count==0) yield return new(page,room,description,null,acoustic,raw.Trim());
            foreach(Match m in heights)
            {
                var h=m.Groups["h"].Value;
                decimal? feet=null;
                try { feet=h.EndsWith("MM")?decimal.Round(decimal.Parse(h[..^2])/304.8m,5):Feet.Parse(h); }
                catch(ArgumentException) { }
                yield return new(page,room,description,feet is >=3 and <=100?feet:null,acoustic,raw.Trim());
            }
        }
    }
    public static string[] Advice(IEnumerable<PlanEvidence> all,string label)
    {
        if(string.IsNullOrWhiteSpace(label)) return [];
        var hits=all.Where(e=>e.Room==label.Trim().ToUpperInvariant()).ToArray();
        if(hits.Length==0) return [];
        var heights=hits.Where(e=>e.Height.HasValue).Select(e=>e.Height).Distinct().ToArray();
        var result=new List<string>();
        if(heights.Length>1) result.Add("Conflicting heights. Confirm the room and level manually.");
        if(hits.Any(e=>e.Acoustic)) result.Add("Possible acoustic ceiling. Check whether to exclude board.");
        result.AddRange(hits.Select(e=>$"p{e.Page} • {e.Text}").Distinct().Take(10));
        return result.ToArray();
    }
}
