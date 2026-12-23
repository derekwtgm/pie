using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// What dimension lines need beyond feet and inches or whole millimetres in one text: lengths with decimals, fractions
// lettered apart, and end names with words of their own (MarkerNames).
public static partial class Dimensions
{
    static readonly Regex Decimals = new(@"^(?:(\d{1,2}\.\d{1,3}) ?M|(\d{1,3}\.\d{1,2}) ?(?:'|FT))$", RegexOptions.NonBacktracking);

    // Decimal metres or feet with their unit. A number with decimals and no unit is not read: it can be metres or feet.
    static decimal? OtherLength(string s)
    {
        if (Decimals.Match(s) is not { Success: true } m) return null;
        bool metres = m.Groups[1].Success;
        var v = decimal.Parse(m.Groups[metres ? 1 : 2].Value, CultureInfo.InvariantCulture);
        return metres ? v is >= .3m and <= 30 ? decimal.Round(v / .3048m, 6) : null : v is >= 1 and <= 100 ? v : null;
    }

    // A fraction lettered as a text of its own beside the inches belongs to them (Vertical.JoinFractions), also where the
    // dimension is turned on its side: with the page turned a quarter to the right it reads from left to right too.
    static IReadOnlyList<PlacedText> WithFractions(IReadOnlyList<PlacedText> texts)
    {
        var flat = Joined(texts, t => !t.Turned, t => new(t.Text, t.At, t.Size));
        // The figures of a stacked fraction are too short to show which way they are turned.
        return Joined(flat, t => t.Turned || t.Text.Trim().Length <= 2, t => new(t.Text, new(-t.At.Y, t.At.X), t.Size));
    }
    static IReadOnlyList<PlacedText> Joined(IReadOnlyList<PlacedText> texts, Func<PlacedText, bool> some, Func<PlacedText, TextPiece> seen)
    {
        var from = Enumerable.Range(0, texts.Count).Where(i => texts[i].Text.Length <= 14 && some(texts[i])).ToList();
        var pieces = from.Select(i => seen(texts[i])).ToList();
        var whole = Vertical.JoinFractions(pieces);
        if (whole.Count == pieces.Count) return texts;
        // The result keeps the order of the pieces: what is missing went into another one.
        var joined = texts.ToArray(); var used = new HashSet<int>();
        for (int k = 0, r = 0; k < pieces.Count; k++)
            if (r < whole.Count && whole[r].At == pieces[k].At && whole[r].Text.TrimStart().StartsWith(pieces[k].Text.Trim(), StringComparison.Ordinal)) { if (!ReferenceEquals(whole[r], pieces[k])) joined[from[k]] = texts[from[k]] with { Text = whole[r].Text }; r++; }
            else used.Add(from[k]);
        return joined.Where((_, i) => !used.Contains(i)).ToList();
    }

    // Metres to two decimals lettered beside the same length in feet and inches or millimetres are its rounded copy: they
    // are used only where a line has nothing else.
    static bool Rounded(PlacedText t) => Decimals.IsMatch(Vertical.Normal(t.Text)) && Vertical.Normal(t.Text).EndsWith('M');

    // T/O, U/S or B/O of a part of the building at the end of a dimension. False when the text does not start like that.
    static bool LedEnd(string text, out string? kind)
    {
        kind = null;
        if (!MarkerNames.MayLead(text) || MarkerNames.Read(MarkerNames.Spelled(text)) is not { Led: true } name) return false;
        kind = name.Surface switch
        {
            "Ceiling datum" => "Ceiling",
            "Plate" => "Plate",
            "Level" => name.Plain.Contains("ROOF", StringComparison.Ordinal) ? null : "Floor",
            "Structure" when Datums.IsUnderside(name.Plain) => "Structure",
            _ => null
        };
        return true;
    }
    // The markers at the two ends, in whatever unit, are not as far apart as the dimension says (the value of a marker
    // beside a line, an overall height), or both ends carry one word that names no storey (FLOOR and FLOOR).
    static string? OtherEnds(VerticalDimension f, PlacedText top, PlacedText bottom, Func<PlacedText, HeightNote?> marker)
    {
        if (marker(top) is { } high && marker(bottom) is { } low)
        {
            decimal apart = high.Feet - low.Feet, allowed = Math.Max(.25m, .02m * f.Feet);
            // Metres and feet are told apart after the page is read: either may be meant.
            return Math.Abs(apart - f.Feet) <= allowed || high.Unit == Vertical.MetresOrFeet && Math.Abs(apart * .3048m - f.Feet) <= allowed ? null : $"the elevations at its ends are {apart:0.##} ft apart, not {f.Text}";
        }
        return Vertical.Normal(top.Text) == Vertical.Normal(bottom.Text) ? $"both ends are named \"{top.Text}\"" : null;
    }

    // "LEVEL 1 16.3m" read as one line is no marker, but the text taken for the dimension is the value of that level.
    static HeightNote? OwnValue(VerticalDimension f, PlacedText end, IReadOnlyList<HeightNote>? notes) => notes?.FirstOrDefault(n =>
        n.Surface == "Level" && n.HasValue && n.At is Pt at && at.Distance(end.At) < .5 && Vertical.Normal(n.Line).EndsWith(" " + Vertical.Normal(f.Text), StringComparison.Ordinal));

    // A dimension from a floor to an underside is the height of a room only when no other floor is named between its two
    // ends (an overall height of several storeys) and the elevations marked at the ends, where there are any, say the same.
    static string? NoRoomHeight(VerticalDimension f, PlacedText top, PlacedText bottom, IEnumerable<PlacedText> floors, Func<PlacedText, HeightNote?> marker)
    {
        double clear = 2 * f.UnitsPerFoot;
        if (floors.FirstOrDefault(t => Math.Abs(t.At.X - f.X) <= 160 && t.At.Y > f.Top + clear && t.At.Y < f.Bottom - clear) is { } between) return $"it runs past \"{between.Text}\"";
        decimal? Marked(PlacedText t) => marker(t)?.Feet ?? Elevation(": " + t.Text);
        if (Marked(top) is not decimal high) return null;
        decimal apart = high - (Marked(bottom) ?? 0);
        // Metres and feet are told apart after the page is read: either may be meant.
        return Agrees(apart, f.Feet) || marker(top)?.Unit == Vertical.MetresOrFeet && Agrees(apart * .3048m, f.Feet) ? null : $"the elevations at its ends are {apart:0.##} ft apart, not {f.Text}";
    }
}
