using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Drywall;

// One reason a customer estimate is not ready. Blocking items (missing price, no
// area, missing names) can only be fixed. The others can be fixed or accepted by
// the contractor with a written note. An acceptance lapses when the fingerprint
// changes, which happens when the measurement, its page scale or the drawing changes.
public record ReadinessIssue(string Key, string Kind, string Message, Guid? Trace, int? Page, string Fingerprint, bool CanAccept)
{
    public override string ToString() => (Page is int p ? $"p{p} • " : "") + $"{Kind} • {Message}";
}

public enum ExportPurpose { Customer, Internal }

public static class Readiness
{
    public const string HeightConflict = "Height conflict", Ambiguous = "Ambiguous room", MissingHeight = "Missing height",
        Unverified = "Unverified height", Duplicate = "Possible duplicate", Assembly = "Missing assembly",
        Openings = "Unplaced openings", Scales = "Different page scales", Pricing = "Missing pricing",
        Unmeasured = "Pages not measured", HighWork = "High work not checked", Details = "Missing details", Area = "No area",
        OldGable = "Gable base unchecked";

    static string Hash(params object?[] parts)
    {
        var text = string.Join("\n", parts.Select(x => x as string ?? JsonSerializer.Serialize(x)));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32];
    }
    // The review tick does not change what was measured, so it is left out.
    // The imported file's checksum is part of it once recorded (version 3); earlier projects keep their prints.
    // The readings behind a conflict belong only to the conflict's own print (Disputed), so recording
    // or changing them never disturbs an unrelated item such as a possible duplicate.
    static string Print(Project p, Trace t, params object?[] more) =>
        Hash([p.Drawing, .. p.DrawingSha is string sha ? new object?[] { sha } : [], p.Pages.ToString(), p.Scales.GetValueOrDefault(t.Page), t with { Reviewed = false, ConflictEvidence = null }, .. more]);

    // Correction rules that bear on an open conflict or ambiguity: the rules matching one of its
    // recorded readings. Without recorded readings (flagged by an earlier version) every rule may
    // bear on it. Adding, removing or editing such a rule makes an acceptance of the item lapse;
    // for an item flagged by an earlier version, any rule recorded after the acceptance does (Holds).
    public static Correction[] RulesFor(Project p, Trace t) => t.ConflictEvidence is { } e
        ? p.Corrections.Where(c => e.Items.Any(x => Bears(c, x))).ToArray()
        : p.Corrections;
    static bool Bears(Correction c, SourceRef x) => c.Kind == Drywall.Corrections.Tag
        ? Vertical.Normal(x.Line).Split(' ').Contains(Vertical.Normal(c.Line))
        : Vertical.Normal(x.Line) == Vertical.Normal(c.Line) && (c.Page == null || c.Page == x.Page)
            && (c.At is not Pt at || x.At is Pt q && q.Distance(at) <= 3);
    static string Disputed(Project p, Trace t) => t.ConflictEvidence is { } e ? Print(p, t, e, RulesFor(p, t)) : Print(p, t);
    // A conflict or ambiguity flagged before readings were recorded with it (before 0.2.3.3).
    static bool Legacy(Project p, ReadinessIssue i) => (i.Kind is HeightConflict or Ambiguous) && i.Trace is Guid id
        && p.Traces.FirstOrDefault(t => t.Id == id) is { ConflictEvidence: null };
    // An acceptance holds while its item's fingerprint is unchanged and, for an item flagged by an
    // earlier version, no correction rule has been recorded since it was accepted.
    static bool Holds(Project p, Acceptance a, ReadinessIssue i) => a.Key == i.Key && a.Fingerprint == i.Fingerprint
        && !(Legacy(p, i) && p.Corrections.Any(c => c.Recorded > a.Recorded));

    public static bool LegacyGable(Trace t) => !t.Ceiling && !t.Locked && t.HeightSource is string s
        && s.StartsWith("Manual gable above eave • rise ", StringComparison.Ordinal);

    static bool Automatic(Trace t)
    {
        if (t.Locked || t.HeightStatus == HeightStatus.Confirmed || t.HeightSource == null) return false;
        if (t.HeightSource.StartsWith("Manual", StringComparison.Ordinal)) return false;
        return true;
    }

    public static ReadinessIssue[] Issues(Project p)
    {
        var e = p.Calculate();
        List<ReadinessIssue> list = [];
        if (e.Area.Installed <= 0) list.Add(new("area", Area, "Measure a wall or ceiling first.", null, null, "", false));
        if (e.Total == null) list.Add(new("pricing", Pricing, "Enter the tax rate and every cost the pricing method needs under Board & pricing.", null, null, "", false));
        if (p.Company.Trim() == "" || p.Customer.Trim() == "")
            list.Add(new("details", Details, "Enter your business and customer names in Project details.", null, null, "", false));

        var audit = p.Traces.Length > 0 ? GeometryAudit.Inspect(p) : [];
        var numbers = p.Traces.GroupBy(t => t.Page).SelectMany(g => g.Select((t, i) => (t.Id, N: i + 1))).ToDictionary(x => x.Id, x => x.N);
        foreach (var t in p.Traces)
        {
            string name = $"#{numbers[t.Id]} {(t.Ceiling ? "ceiling" : "wall")}";
            if (t.HeightStatus == HeightStatus.Conflict && !t.Locked)
                list.Add(new($"conflict:{t.Id}", HeightConflict, $"{name}: the drawings disagree ({t.HeightSource ?? "see height review"}). Confirm the value in Height review.", t.Id, t.Page, Disputed(p, t), true));
            else if (t.HeightStatus == HeightStatus.Ambiguous && !t.Locked)
                list.Add(new($"ambiguous:{t.Id}", Ambiguous, $"{name}: a note names a room that appears more than once. Confirm which room it belongs to.", t.Id, t.Page, Disputed(p, t), true));
            else if (t.HeightStatus == HeightStatus.Missing && !t.Locked)
                list.Add(new($"missing:{t.Id}", MissingHeight, $"{name}: no height was found on the drawings. The value used was not read from them.", t.Id, t.Page, Print(p, t), true));
            else if (Automatic(t))
                list.Add(new($"unverified:{t.Id}", Unverified, $"{name}: height read automatically ({t.HeightStatus ?? "no status"}) and not confirmed.", t.Id, t.Page, Print(p, t), true));
            // Gable faces made before 0.2.3.3 stored the ceiling's saved height as their base, not
            // the eave, so the high work charge on them may be wrong (defect 5.1). Saved data is left
            // as it was: the contractor redraws the vault or confirms the face.
            if (LegacyGable(t))
                list.Add(new($"gable:{t.Id}", OldGable, $"{name}: gable face made by an earlier version. Its base height ({(t.CeilingLevel is decimal b ? b.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " ft" : "blank")}) may not be the eave, so its high work charge may be wrong. Redraw it with Vault / soffit, or accept it if the base is right.", t.Id, t.Page, Print(p, t), true));
            if (audit.TryGetValue(t.Id, out var reasons))
                list.Add(new($"duplicate:{t.Id}", Duplicate, $"{name}: {string.Join("; ", reasons)}.", t.Id, t.Page,
                    // Other flagged measurements on the page, in a fixed order: the "#n" labels follow list order.
                    Print(p, t, p.Traces.Where(x => x.Page == t.Page && x.Id != t.Id && audit.ContainsKey(x.Id)).Select(x => Print(p, x)).Order(StringComparer.Ordinal).ToArray()), true));
        }

        // Assembly references are optional. Once a job uses them, a surface without one is flagged.
        var bare = p.Traces.Where(t => string.IsNullOrWhiteSpace(t.AssemblyReference)).ToArray();
        if (bare.Length > 0 && bare.Length < p.Traces.Length)
            list.Add(new("assemblies", Assembly, $"{bare.Length} of {p.Traces.Length} measurements have no assembly reference while others do.", null, null,
                Hash(bare.Select(t => Print(p, t)).Order().ToArray()), true));

        // Scanned openings with no deduction placed from them.
        var placed = p.Traces.SelectMany(t => t.Openings).Select(o => o.Source).OfType<OpeningSource>().ToArray();
        var loose = p.Findings.Where(f => !placed.Any(s => s.Page == f.Page && s.Center.Distance(f.Center) < 1))
            .Select(f => f.ToString()).Order(StringComparer.Ordinal).ToArray();
        if (loose.Length > 0)
            list.Add(new("openings", Openings, $"{loose.Length} scanned opening{(loose.Length == 1 ? "" : "s")} not placed as deductions (see Opening inventory).", null, null,
                Hash(loose, p.Traces.Select(t => Print(p, t)).Order(StringComparer.Ordinal).ToArray()), true));

        var measured = p.Traces.Select(t => t.Page).Distinct().Order().ToArray();
        var factors = measured.Select(pg => (Page: pg, F: p.Scales[pg].Factor)).ToArray();
        if (factors.Length > 1 && factors.Max(x => x.F) > factors.Min(x => x.F) * 1.01m)
            list.Add(new("scales", Scales, "Measured pages use different scales: " + string.Join(", ", factors.Select(x => $"p{x.Page} {1 / x.F:0.##} units/ft")) + ". Check each against the printed scale.",
                null, null, Hash(factors.Select(x => $"{x.Page}:{x.F}").ToArray(), p.Drawing), true));

        var empty = Enumerable.Range(1, p.Pages).Except(measured).ToArray();
        if (p.Pages > 1 && empty.Length > 0 && measured.Length > 0)
            list.Add(new("unmeasured", Unmeasured, $"No measurements on page{(empty.Length == 1 ? "" : "s")} {Span(empty)}. Confirm those pages hold no drywall scope.",
                null, null, Hash(empty, p.Drawing, p.Pages.ToString()), true));

        if (e.HighUnchecked > 0)
            list.Add(new("high", HighWork, $"{e.HighUnchecked} ceiling{(e.HighUnchecked == 1 ? "" : "s")} could not be judged for the high work allowance (no level, or a slope starting below the height).",
                null, null, Hash(p.Extras, p.Traces.Where(t => t.Ceiling).Select(t => Print(p, t)).ToArray()), true));
        return list.ToArray();
    }

    static string Span(int[] pages)
    {
        List<string> parts = [];
        for (int i = 0; i < pages.Length;)
        {
            int j = i;
            while (j + 1 < pages.Length && pages[j + 1] == pages[j] + 1) j++;
            parts.Add(i == j ? $"{pages[i]}" : $"{pages[i]}–{pages[j]}");
            i = j + 1;
        }
        return string.Join(", ", parts);
    }

    public static bool IsAccepted(Project p, ReadinessIssue i) =>
        i.CanAccept && p.Accepted.Any(a => Holds(p, a, i));

    // Items still standing between this project and a customer estimate.
    public static ReadinessIssue[] Open(Project p) => Issues(p).Where(i => !IsAccepted(p, i)).ToArray();

    // Acceptances that no longer match anything: the item was fixed, or what it covered changed.
    public static Acceptance[] Lapsed(Project p)
    {
        var now = Issues(p);
        return p.Accepted.Where(a => !now.Any(i => Holds(p, a, i))).ToArray();
    }

    public static Project Accept(Project p, ReadinessIssue issue, string note, DateTimeOffset when)
    {
        Rules.Require(issue.CanAccept, "This item must be fixed. It cannot be accepted.");
        Rules.Require(!string.IsNullOrWhiteSpace(note) && note.Trim().Length <= 500, "Write why this is acceptable (up to 500 characters).");
        var current = Issues(p).SingleOrDefault(i => i.Key == issue.Key);
        Rules.Require(current != null && current.Fingerprint == issue.Fingerprint, "This item changed. Review it again.");
        var basis = Basis(p, current!);
        var events = p.Accepted.Where(a => a.Key == issue.Key)
            .Select(a => new AcceptanceEvent(a.Key, AcceptanceEvent.Replaced, a.Note, when, "Replaced by a newer acceptance of the same item.", a.Basis ?? []))
            .Append(new AcceptanceEvent(issue.Key, AcceptanceEvent.Accepted, note.Trim(), when, "", basis));
        return p with
        {
            Accepted = [.. p.Accepted.Where(a => a.Key != issue.Key), new(issue.Key, issue.Fingerprint, note.Trim(), when) { Basis = basis }],
            AcceptanceHistory = [.. p.AcceptanceHistory, .. events]
        };
    }

    // The facts an acceptance rests on, in words: what the contractor saw when accepting.
    public static string[] Basis(Project p, ReadinessIssue issue)
    {
        static string F(decimal v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string P(Pt? at) => at is Pt a ? $" at ({a.X.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}, {a.Y.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)})" : "";
        List<string> lines = [$"Item: {issue.Kind} • {issue.Message}", $"Drawing: {p.Drawing ?? "none"}" + (p.DrawingSha is string s ? $" • SHA-256 {s[..16]}…" : "") + $" • {p.Pages} pages"];
        if (issue.Trace is Guid id && p.Traces.FirstOrDefault(x => x.Id == id) is Trace t)
        {
            lines.Add(p.Scales.TryGetValue(t.Page, out var sc) ? $"Scale p{t.Page}: {F(sc.Feet)} ft over the line{P(sc.A)} to{P(sc.B)}" : $"Scale p{t.Page}: not set");
            lines.Add($"Geometry: p{t.Page} {(t.Ceiling ? "ceiling" : "wall")} • {t.Points.Length} points • fingerprint {Hash(t.Points)[..12]}");
            lines.Add($"Height in use: {(t.Ceiling ? t.CeilingLevel is decimal cl ? F(cl) + " ft" : "blank" : F(t.Height) + " ft")} • status {t.HeightStatus ?? "none"} • {t.HeightSource ?? "no source"}");
            if (t.ScannedRoom != null) lines.Add($"Room: {t.ScannedRoom}");
            foreach (var x in t.ConflictEvidence?.Items ?? [])
                lines.Add($"Reading: p{x.Page}{P(x.At)} \"{x.Line}\" = {F(x.Value)} ft ({x.Surface}) • read by {x.Reading}" + (x.Corrected is string k ? $" • {k}" : ""));
            if (t.ConflictEvidence is { } e) lines.Add($"Interpretation: {e.For}");
            foreach (var c in RulesFor(p, t))
                lines.Add($"Correction rule: {c.Kind} • \"{c.Line}\"" + (c.Page is int pg ? $" on p{pg}{P(c.At)}" : " anywhere") + (c.Feet is decimal f ? $" → {F(f)} ft" : "") + (c.Meaning is string m ? $" → {m}" : "") + $" • {c.Note}");
        }
        return lines.ToArray();
    }

    // Moves acceptances that no longer match their item into the history, each with what changed.
    // Acceptances that still match are untouched: only the affected ones expire.
    public static Project Expire(Project p, DateTimeOffset when)
    {
        var lapsed = Lapsed(p);
        if (lapsed.Length == 0) return p;
        var now = Issues(p);
        var events = lapsed.Select(a =>
        {
            var item = now.FirstOrDefault(i => i.Key == a.Key);
            string reason;
            if (item == null) reason = "The item no longer appears: it was resolved, or the measurement was removed.";
            else if (a.Basis == null) reason = "What it covered changed. It was accepted by an earlier version, which did not record the details.";
            else
            {
                var current = Basis(p, item);
                var gone = a.Basis.Except(current).ToArray(); var added = current.Except(a.Basis).ToArray();
                reason = gone.Length + added.Length == 0 ? "What it covered changed (a detail not shown in words, such as a geometry or scale value)."
                    : string.Join(" | ", gone.Select(x => "was: " + x).Concat(added.Select(x => "now: " + x)));
            }
            return new AcceptanceEvent(a.Key, AcceptanceEvent.Expired, a.Note, when, reason, a.Basis ?? []);
        });
        return p with { Accepted = p.Accepted.Except(lapsed).ToArray(), AcceptanceHistory = [.. p.AcceptanceHistory, .. events] };
    }

    public static void RequireCustomerReady(Project p)
    {
        var open = Open(p);
        if (open.Length == 0) return;
        var first = open.FirstOrDefault(i => !i.CanAccept) ?? open[0];
        Rules.Require(false, open.All(i => i.CanAccept)
            ? $"Customer estimate blocked: {open.Length} item{(open.Length == 1 ? "" : "s")} to fix or accept with a note. First: {first}"
            : $"Customer estimate blocked: {first.Message}");
    }
}
