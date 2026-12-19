namespace Drywall;

public record Approval(int RevisionNumber, string RevisionHash, DateTimeOffset Recorded,
    string Person, string Decision, string EvidenceHash);

// A contractor's documented decision to export a customer estimate with an open
// readiness item. It applies only while the item's fingerprint is unchanged: any
// change to the measurement, its page scale or the drawing makes it lapse.
public record Acceptance(string Key, string Fingerprint, string Note, DateTimeOffset Recorded);
