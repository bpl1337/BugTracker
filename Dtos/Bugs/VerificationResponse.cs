using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public record VerificationResponse(DateTime VerifiedAt, string Tester, string Result, string? ReturnReason)
{
    public static VerificationResponse From(FixVerification verification) =>
        new(verification.VerifiedAt, MemberNames.Of(verification.Tester), verification.Result.ToString(), verification.ReturnReason);
}
