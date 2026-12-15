namespace Drywall;

public record Approval(int RevisionNumber, string RevisionHash, DateTimeOffset Recorded,
    string Person, string Decision, string EvidenceHash);
