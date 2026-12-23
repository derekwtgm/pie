using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Drywall;

public record Entry(Guid Id, string Name, string Customer, DateTime Updated)
{
    public override string ToString() => $"{Name}    /    {Customer}    /    {Updated.ToLocalTime():yyyy-MM-dd HH:mm}";
}

// Connections are short-lived. PDF payloads use incremental blob I/O.
public sealed class Store
{
    // 1: 0.2.0 – 0.2.3.1. 2: 0.2.3.2 adds stored export acceptances and surface types to
    // the project record. 3: 0.2.3.3 adds the readings behind each conflict, the drawing checksum,
    // acceptance details and the acceptance history. Older versions would drop those silently,
    // so they must not open a newer database.
    public const int Version = 3;
    public const long MaxBytes = 512L * 1024 * 1024;
    public string FileName { get; }
    static SqliteConnection Open(string path, bool readOnly = false)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Pooling = false,
            Mode = readOnly ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate
        }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "PRAGMA trusted_schema=OFF; PRAGMA foreign_keys=ON; PRAGMA synchronous=FULL;";
        cmd.ExecuteNonQuery();
        return db;
    }
    internal static SqliteCommand Command(SqliteConnection db, string sql, params object[] values)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("$p" + i, values[i]);
        return cmd;
    }
    static void Check(SqliteConnection db)
    {
        Rules.Require(UserVersion(db) == Version, "Unsupported project database version.");
        using var check = Command(db, "PRAGMA quick_check");
        Rules.Require(check.ExecuteScalar()?.ToString() == "ok", "Database failed integrity check.");
        using var columns = Command(db, "SELECT p.id,p.name,p.customer,p.modified,p.data,d.sha,d.bytes FROM projects p LEFT JOIN drawing d ON d.project=p.id LIMIT 0");
        columns.ExecuteNonQuery();
    }
    public Store(string path)
    {
        FileName = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        bool create = !File.Exists(FileName);
        using var db = Open(FileName);
        if (create)
        {
            using var cmd = Command(db, """
                BEGIN;
                CREATE TABLE projects(id TEXT PRIMARY KEY,name TEXT NOT NULL,customer TEXT NOT NULL,modified TEXT NOT NULL,data TEXT NOT NULL);
                CREATE TABLE drawing(project TEXT UNIQUE NOT NULL REFERENCES projects(id),sha TEXT NOT NULL,bytes BLOB NOT NULL);
                PRAGMA user_version=3;
                COMMIT;
                """);
            cmd.ExecuteNonQuery();
        }
        else Upgrade(db, FileName);
        Check(db);
    }
    // Set when this open upgraded an older database: the version it had, and the untouched copy kept first.
    public int UpgradedFrom { get; private set; }
    public string? UpgradeCopy { get; private set; }
    // What the contractor has to know about a project file of the test builds of December 2026. Empty for every other file.
    public string[] UpgradeNotes { get; private set; } = [];
    static long UserVersion(SqliteConnection db)
    {
        using var version = Command(db, "PRAGMA user_version");
        return (long)version.ExecuteScalar()!;
    }
    // Versioned upgrade. A copy of the old file is kept before anything changes, the
    // step runs in one transaction, and every project must still load with the same
    // quantities before it commits. Databases from a newer version are refused untouched.
    void Upgrade(SqliteConnection db, string path)
    {
        long from = UserVersion(db);
        Rules.Require(from <= Version, "This project database was saved by a newer version of Drywall Estimator Pro. Install that version to open it.");
        Rules.Require(from >= 1, "Unsupported project database version.");
        bool test = TestBuilds.Wrote(db);
        if (from == Version && !test) return;
        using (var check = Command(db, "PRAGMA quick_check"))
            Rules.Require(check.ExecuteScalar()?.ToString() == "ok", "Database failed integrity check.");
        var copy = $"{path}.before-v{Version}-{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}.depbackup";
        using (var dest = Open(copy)) db.BackupDatabase(dest);
        using var tx = db.BeginTransaction();
        var notes = test ? TestBuilds.ToVersion1(db) : [];
        if (test || from == 1) ToVersion2(db, tx);
        if (test || from <= 2) ToVersion3(db, tx);
        using (var set = Command(db, $"PRAGMA user_version={Version}")) { set.Transaction = tx; set.ExecuteNonQuery(); }
        tx.Commit();
        UpgradedFrom = (int)from; UpgradeCopy = copy; UpgradeNotes = notes;
    }
    // Version 2 adds optional fields only; earlier records keep their meaning. The step
    // proves that by loading every project and comparing its totals with the JSON as stored.
    internal static void ToVersion2(SqliteConnection db, SqliteTransaction tx)
    {
        using var read = Command(db, "SELECT id,data FROM projects");
        read.Transaction = tx;
        using var rd = read.ExecuteReader();
        while (rd.Read())
        {
            var p = JsonSerializer.Deserialize<Project>(rd.GetString(1))!;
            Rules.Require(p.Id.ToString() == rd.GetString(0) && p.Accepted.Length == 0 && p.Corrections.Length == 0 && p.Traces.All(t => t.Surface == null),
                "A saved project could not be read for the upgrade.");
            p.Calculate();
        }
    }
    // Version 3 also adds optional fields only. Every project must load, calculate, and carry none
    // of the new fields yet: the upgrade itself writes nothing into the project records.
    internal static void ToVersion3(SqliteConnection db, SqliteTransaction tx)
    {
        using var read = Command(db, "SELECT id,data FROM projects");
        read.Transaction = tx;
        using var rd = read.ExecuteReader();
        while (rd.Read())
        {
            var p = JsonSerializer.Deserialize<Project>(rd.GetString(1))!;
            Rules.Require(p.Id.ToString() == rd.GetString(0) && p.DrawingSha == null && p.AcceptanceHistory.Length == 0
                && p.Accepted.All(a => a.Basis == null) && p.Traces.All(t => t.ConflictEvidence == null),
                "A saved project could not be read for the upgrade.");
            p.Calculate();
        }
    }
    public List<Entry> List()
    {
        using var db = Open(FileName, true);
        using var cmd = Command(db, "SELECT id,name,customer,modified FROM projects ORDER BY modified DESC");
        using var rd = cmd.ExecuteReader();
        List<Entry> rows = [];
        while (rd.Read()) rows.Add(new(Guid.Parse(rd.GetString(0)), rd.GetString(1), rd.GetString(2), DateTime.Parse(rd.GetString(3)).ToUniversalTime()));
        return rows;
    }
    public Project Load(Guid id)
    {
        using var db = Open(FileName, true);
        using var cmd = Command(db, "SELECT data,EXISTS(SELECT 1 FROM drawing WHERE project=$p0) FROM projects WHERE id=$p0", id.ToString());
        using var r = cmd.ExecuteReader();
        Rules.Require(r.Read(), "Project missing.");
        var p = JsonSerializer.Deserialize<Project>(r.GetString(0))!;
        Rules.Require(p.Id == id && r.GetBoolean(1) == (p.Pages > 0), "Project and drawing do not match.");
        p.Calculate();
        return p;
    }
    public void Save(Project p, Stream? pdf = null)
    {
        p.Calculate();
        using var db = Open(FileName);
        using var tx = db.BeginTransaction();
        string key = p.Id.ToString();
        using var cmd = Command(db, """
            INSERT INTO projects VALUES($p0,$p1,$p2,$p3,$p4)
            ON CONFLICT(id) DO UPDATE SET name=$p1,customer=$p2,modified=$p3,data=$p4
            """, key, p.Name, p.Customer, DateTime.UtcNow.ToString("O"), JsonSerializer.Serialize(p));
        cmd.Transaction = tx; cmd.ExecuteNonQuery();
        if (pdf != null)
        {
            Rules.Require(pdf.Length is > 4 and <= MaxBytes, "PDF must be 512 MiB or smaller.");
            pdf.Position = 0;
            var sha = Convert.ToHexString(SHA256.HashData(pdf));
            pdf.Position = 0;
            using var insert = Command(db, "INSERT INTO drawing VALUES($p0,$p1,zeroblob($p2)); SELECT last_insert_rowid();", key, sha, pdf.Length);
            insert.Transaction = tx;
            var row = (long)insert.ExecuteScalar()!;
            using var dest = new SqliteBlob(db, "drawing", "bytes", row, false);
            pdf.CopyTo(dest);
            Rules.Require(dest.Position == dest.Length, "PDF copy incomplete.");
        }
        using var link = Command(db, "SELECT count(*) FROM drawing WHERE project=$p0", key);
        link.Transaction = tx;
        Rules.Require((long)link.ExecuteScalar()! == (p.Pages > 0 ? 1 : 0), "Drawing missing or already linked.");
        tx.Commit();
    }
    public void Extract(Guid id, Stream output)
    {
        using var db = Open(FileName, true);
        using var cmd = Command(db, "SELECT rowid,sha FROM drawing WHERE project=$p0", id.ToString());
        using var rd = cmd.ExecuteReader();
        Rules.Require(rd.Read(), "Drawing missing.");
        using var blob = new SqliteBlob(db, "drawing", "bytes", rd.GetInt64(0), true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[81920];
        int n;
        while ((n = blob.Read(buffer)) > 0) { hash.AppendData(buffer, 0, n); output.Write(buffer, 0, n); }
        Rules.Require(Convert.ToHexString(hash.GetHashAndReset()) == rd.GetString(1), "Drawing checksum mismatch.");
    }
    public void Backup(string path)
    {
        Rules.Require(!File.Exists(path), "Choose a new backup name.");
        var temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using (var source = Open(FileName, true))
            using (var dest = Open(temp)) { source.BackupDatabase(dest); Check(dest); }
            File.Move(temp, path);
        }
        finally { File.Delete(temp); }
    }
    public static string Restore(string source, string target) => Restore(source, target, out _);
    // The notes are those of UpgradeNotes. The backup itself is never changed.
    public static string Restore(string source, string target, out string[] notes)
    {
        Rules.Require(File.Exists(source) && !Path.GetFullPath(source).Equals(Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase), "Select a separate backup.");
        var temp = target + "." + Guid.NewGuid() + ".new";
        string rollback = target + "." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + ".depbackup";
        try
        {
            using (var src = Open(source, true))
            using (var dst = Open(temp))
            {
                long v = UserVersion(src);
                Rules.Require(v <= Version, "This backup was made by a newer version of Drywall Estimator Pro.");
                Rules.Require(v >= 1, "Unsupported project database version.");
                using (var check = Command(src, "PRAGMA quick_check")) Rules.Require(check.ExecuteScalar()?.ToString() == "ok", "Database failed integrity check.");
                src.BackupDatabase(dst);
            }
            var candidate = new Store(temp);
            if (candidate.UpgradeCopy != null) File.Delete(candidate.UpgradeCopy);
            notes = candidate.UpgradeNotes;
            foreach (var row in candidate.List())
            {
                if (candidate.Load(row.Id).Pages > 0) candidate.Extract(row.Id, Stream.Null);
            }
            foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
                Rules.Require(!File.Exists(target + suffix), "Close all copies and recover the SQLite journal before replacing this database.");
            if (File.Exists(target)) File.Replace(temp, target, rollback);
            else File.Move(temp, target);
            return rollback;
        }
        finally { File.Delete(temp); }
    }
}
