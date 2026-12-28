using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;

public class FixVerification
{
    public Guid Id { get; private set; }
    public string? ReturnReason { get; private set; }
    public DateTime VerifiedAt { get; private init; } = DateTime.UtcNow;
    public VerificationResult Result { get; private set; }
    public Guid BugId { get; private set; }
    public Guid TesterId { get; private set; }
    public Tester Tester { get; private set; } = null!;

    internal FixVerification(Guid bugId, Tester tester, VerificationResult result, string? returnReason)
    {
        BugId = bugId;
        Tester = tester;
        TesterId = tester.Id;
        Result = result;
        ReturnReason = returnReason;
    }

    private FixVerification() { }
}
