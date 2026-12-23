using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace Drywall;

// The test builds 0.2.1, 0.3.0 and 0.4.0 of 11 December 2026 came from another line of this program. They use the same
// project file on the computer and the same version numbers 2 and 3, but keep jobs in another layout. This turns such a file
// into the layout of version 1, inside the transaction of the upgrade and after its untouched copy was made. The normal
// upgrade steps follow. Any other file is left alone.
internal static class TestBuilds
{
    internal sealed record Part(JsonObject Job, string? Drawing);
    // Only the test builds have a format number in every project row.
    internal static bool Wrote(SqliteConnection db) => Count(db, "SELECT count(*) FROM pragma_table_info('projects') WHERE name='format'") > 0;
    static long Count(SqliteConnection db, string sql)
    {
        using var cmd = Store.Command(db, sql);
        return (long)cmd.ExecuteScalar()!;
    }
    // Returns what the contractor has to know: how many jobs were taken over, which were divided and which were not taken over.
    internal static string[] ToVersion1(SqliteConnection db)
    {
        void Run(string sql, params object[] values)
        {
            using var cmd = Store.Command(db, sql, values);
            cmd.ExecuteNonQuery();
        }
        // 0.2.1 keeps one PDF per job, as this version does. 0.3.0 and 0.4.0 keep several.
        bool several = Count(db, "SELECT count(*) FROM sqlite_master WHERE type='table' AND name='drawings'") > 0;
        if (several) Run("CREATE TABLE drawing(project TEXT UNIQUE NOT NULL REFERENCES projects(id),sha TEXT NOT NULL,bytes BLOB NOT NULL)");
        var rows = new List<(string Id, string Name, string Customer, string Modified, string Data)>();
        using (var read = Store.Command(db, "SELECT id,name,customer,modified,data FROM projects ORDER BY modified"))
        using (var rd = read.ExecuteReader())
            while (rd.Read()) rows.Add((rd.GetString(0), rd.GetString(1), rd.GetString(2), rd.GetString(3), rd.GetString(4)));
        List<string> divided = [], left = [];
        bool blank = false, replaced = false;
        foreach (var row in rows)
        {
            var job = JsonNode.Parse(row.Data)!.AsObject();
            bool noRates = job["Profile"]?["LowPerPerson"] == null, old = job["Drawings"] is JsonArray all && all.Any(d => d!["Superseded"]!.GetValue<bool>());
            List<Part> parts;
            try
            {
                parts = Convert(job);
                foreach (var part in parts) part.Job.Deserialize<Project>()!.Calculate();
            }
            catch (ArgumentException e)
            {
                left.Add($"\"{row.Name}\" was not taken over: {e.Message}");
                Run($"DELETE FROM {(several ? "drawings" : "drawing")} WHERE project=$p0", row.Id);
                Run("DELETE FROM projects WHERE id=$p0", row.Id);
                continue;
            }
            blank |= noRates; replaced |= old;
            if (parts.Count > 1) divided.Add($"\"{row.Name}\" had {parts.Count} PDFs and is now {parts.Count} jobs, because this version keeps one PDF per job. Sheets are rounded up in each.");
            foreach (var part in parts)
            {
                string id = part.Job["Id"]!.GetValue<string>(), name = part.Job["Name"]!.GetValue<string>(), data = part.Job.ToJsonString();
                if (id == row.Id) Run("UPDATE projects SET name=$p1,data=$p2 WHERE id=$p0", id, name, data);
                else Run("INSERT INTO projects(id,name,customer,modified,data,format) VALUES($p0,$p1,$p2,$p3,$p4,1)", id, name, row.Customer, row.Modified, data);
                if (part.Drawing != null) Run("INSERT INTO drawing(project,sha,bytes) SELECT $p0,sha,bytes FROM drawings WHERE id=$p1", id, part.Drawing);
            }
        }
        if (several) Run("DROP TABLE drawings");
        Run("ALTER TABLE projects DROP COLUMN format");
        List<string> notes = [$"This project file comes from a test build of December 2026 (0.2.1, 0.3.0 or 0.4.0), which kept jobs in another way. {rows.Count - left.Count} of {rows.Count} jobs were taken over with their measurements and prices.", .. divided, .. left];
        if (replaced) notes.Add("PDFs that a revision had replaced are only in the untouched copy.");
        if (blank) notes.Add("Jobs without production figures now show this version's standard range of weeks. It does not affect prices.");
        return [.. notes];
    }
    // One job per PDF that is in use. Throws ArgumentException for a job that this version cannot hold.
    internal static List<Part> Convert(JsonObject job)
    {
        if (job["Profile"] is JsonObject profile)
        {
            // Production per person became production of the crew. A blank becomes the standard figure of a new job.
            int crew = profile["Crew"]?.GetValue<int>() ?? 2;
            foreach (var (person, team) in new[] { ("LowPerPerson", "Low"), ("HighPerPerson", "High") })
            {
                if (profile[person] is JsonNode each) profile[team] = Math.Max(1, (int)decimal.Round(each.GetValue<decimal>() * crew, MidpointRounding.AwayFromZero));
                profile.Remove(person);
            }
        }
        if (job["Drawings"] is not JsonArray drawings) return [new(job, null)];
        var scales = job["Scales"]!.AsArray(); var traces = job["Traces"]!.AsArray(); var name = job["Name"]!.GetValue<string>();
        static string Text(JsonNode? node, string key) => node![key]!.GetValue<string>();
        // A revision took over every measurement and every scale of the PDF it replaced.
        var live = drawings.Where(d => !d!["Superseded"]!.GetValue<bool>()).ToArray();
        foreach (var gone in new[] { "Units", "Drawings", "Scales", "Traces" }) job.Remove(gone);
        if (live.Length == 0)
        {
            Rules.Require(scales.Count + traces.Count == 0, "it has measurements but no PDF.");
            job["Drawing"] = null; job["Pages"] = 0; job["Scales"] = new JsonObject(); job["Traces"] = new JsonArray();
            return [new(job, null)];
        }
        List<Part> parts = [];
        foreach (var d in live)
        {
            string id = Text(d, "Id"), file = Text(d, "Name");
            var kept = new JsonObject();
            foreach (var page in scales.Where(s => Text(s, "Drawing") == id).GroupBy(s => s!["Page"]!.GetValue<int>()).OrderBy(g => g.Key))
            {
                Rules.Require(page.All(s => s!["From"] == null), $"page {page.Key} of {file} has a separate scale for a part of the page, and this version keeps one scale per page.");
                var scale = page.Single()!["Calibration"]!.DeepClone().AsObject(); scale.Remove("Ratio");
                kept[page.Key.ToString()] = scale;
            }
            var own = new JsonArray();
            foreach (var t in traces.Where(t => Text(t, "Drawing") == id))
            {
                var trace = t!.DeepClone().AsObject(); trace.Remove("Drawing"); trace.Remove("Review");
                own.Add((JsonNode)trace);
            }
            var part = job.DeepClone().AsObject();
            part["Drawing"] = file; part["Pages"] = d!["Pages"]!.GetValue<int>(); part["Scales"] = kept; part["Traces"] = own;
            if (live.Length > 1) part["Name"] = $"{name} • {file}";
            if (parts.Count > 0) part["Id"] = Guid.NewGuid().ToString();
            parts.Add(new(part, id));
        }
        return parts;
    }
}
