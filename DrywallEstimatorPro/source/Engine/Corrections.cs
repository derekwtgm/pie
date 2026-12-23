using System.Globalization;
namespace Drywall;

// A contractor's correction to an automatic reading, kept with the one project it was made in.
// Nothing is learned across projects: a rule reaches another job only if the contractor copies
// it there and reviews it. Each rule names the reading, what to do, and why.
public record Correction(string Kind, string Line, int? Page, Pt? At, decimal? Feet, string? Meaning, string Note, DateTimeOffset Recorded);

public static class Corrections
{
    public const string Ignore = "Ignore this reading", Value = "Use a corrected value", Tag = "Finish tag meaning";
    public static readonly string[] Kinds = [Ignore, Value, Tag];

    // A tag meaning supplies only the material: the digits are still the reader's own.
    const string MeaningGiven = "contractor: ";
    public static bool GivesValue(HeightNote n) => n.Corrected != null && n.Legend?.StartsWith(MeaningGiven, StringComparison.Ordinal) != true;

    // A rule with a page and position matches that one reading (within 3 page units); without
    // them it matches the same text anywhere in this project. Tag rules match the tag code.
    public static bool Matches(Correction c, HeightNote n) => c.Kind == Tag
        ? n.Tag != null && Vertical.Normal(n.Tag) == Vertical.Normal(c.Line)
        : Vertical.Normal(n.Line) == Vertical.Normal(c.Line) && (c.Page == null || c.Page == n.Page)
            && (c.At is not Pt at || n.At is Pt p && p.Distance(at) <= 3);

    public static void Validate(Correction c)
    {
        Rules.Require(Kinds.Contains(c.Kind), "Choose what the correction does.");
        Rules.Require(!string.IsNullOrWhiteSpace(c.Line) && c.Line.Length <= 400, "Name the reading being corrected.");
        Rules.Require(!string.IsNullOrWhiteSpace(c.Note) && c.Note.Length <= 500, "Say why (up to 500 characters).");
        Rules.Require(c.Kind != Value || c.Feet is > 0 and <= 500, "Enter the corrected height in feet.");
        Rules.Require(c.Kind != Tag || c.Meaning is "Gypsum" or "Acoustic" or "Other", "Choose gypsum board, acoustic tile or other finish.");
        Rules.Require(c.Kind == Tag || c.Meaning == null, "Only a finish tag correction sets a meaning.");
        Rules.Require(c.Page is null or >= 1, "Check the page.");
    }

    // Applies a project's rules to freshly read notes. Returns the notes to use and one line per
    // rule saying how many readings it changed, so the contractor can see every rule at work.
    public static (List<HeightNote> Notes, List<string> Log) Apply(IEnumerable<HeightNote> notes, IReadOnlyList<Correction> rules)
    {
        foreach (var r in rules) Validate(r);
        var used = new int[rules.Count];
        var result = new List<HeightNote>();
        foreach (var n in notes)
        {
            int i = -1;
            for (int k = 0; k < rules.Count && i < 0; k++) if (Matches(rules[k], n)) i = k;
            if (i < 0)
            {
                // A height worked out from two elevations goes when one of them was ignored or corrected.
                if (n.From is not var (upper, floor) || !rules.Any(r => Matches(r, upper) || Matches(r, floor))) result.Add(n);
                continue;
            }
            used[i]++;
            var r = rules[i];
            if (r.Kind == Ignore) continue;
            string why = $"corrected by contractor ({r.Recorded:yyyy-MM-dd}): {r.Note}";
            result.Add(r.Kind == Value
                // The height entered is in feet above the floor: the printed unit, elevation and suggestion marks no longer apply.
                // A tag without a legend stays unused: its value says nothing about the material.
                ? n with
                {
                    Feet = r.Feet!.Value, Corrected = why, Datum = false, From = null, Unit = n.Unit?.Contains(Vertical.NoLegend) == true ? Vertical.NoLegend : null,
                    Method = n.Method == OcrText.Suggested ? OcrText.Method : n.Method
                }
                : n with
                {
                    Surface = r.Meaning switch { "Gypsum" => "Ceiling", "Acoustic" => "Acoustic", _ => "Other finish" },
                    Legend = MeaningGiven + r.Note, Unit = n.Unit?.Replace(Vertical.NoLegend, "") is { Length: > 0 } u ? u : null, Corrected = why
                });
        }
        var log = rules.Select((r, k) => $"{r.Kind} • \"{r.Line}\"" + (r.Page is int p ? $" on p{p}" : " anywhere in this project") +
            (r.Feet is decimal f ? $" → {f.ToString("0.###", CultureInfo.InvariantCulture)} ft" : "") + (r.Meaning is string m ? $" → {m}" : "") +
            $" • {used[k]} reading{(used[k] == 1 ? "" : "s")} • {r.Note}").ToList();
        return (result, log);
    }
}
