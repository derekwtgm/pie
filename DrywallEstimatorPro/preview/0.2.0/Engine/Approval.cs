namespace Drywall;

public record Approval(int RevisionNumber, string RevisionHash, DateTimeOffset Recorded,
    string Person, string Decision, string EvidenceHash);

// A contractor's documented decision to export a customer estimate with an open
// readiness item. It applies only while the item's fingerprint is unchanged: any
// change to the measurement, its page scale or the drawing makes it lapse.
public record Acceptance(string Key, string Fingerprint, string Note, DateTimeOffset Recorded)
{
    // What the contractor saw when accepting, one readable line per fact (database version 3):
    // drawing, scale, geometry, readings with their positions and corrections, rules, status.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Basis { get; init; }
    public virtual bool Equals(Acceptance? other) => other is not null && Key == other.Key && Fingerprint == other.Fingerprint && Note == other.Note
        && Recorded == other.Recorded && (Basis ?? []).SequenceEqual(other.Basis ?? []) && (Basis == null) == (other.Basis == null);
    public override int GetHashCode() => HashCode.Combine(Key, Fingerprint, Recorded);
}

// One entry in a project's acceptance history: accepted, replaced by a newer acceptance,
// or expired because what it covered changed (Reason says what changed).
public record AcceptanceEvent(string Key, string Event, string Note, DateTimeOffset Recorded, string Reason, string[] Basis)
{
    public const string Accepted = "Accepted", Replaced = "Replaced", Expired = "Expired";
    public virtual bool Equals(AcceptanceEvent? other) => other is not null && Key == other.Key && Event == other.Event && Note == other.Note
        && Recorded == other.Recorded && Reason == other.Reason && Basis.SequenceEqual(other.Basis);
    public override int GetHashCode() => HashCode.Combine(Key, Event, Recorded);
}
