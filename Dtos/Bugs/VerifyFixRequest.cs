using BugTracker.Domain.Enums;

namespace BugTracker.Dtos.Bugs;

public record VerifyFixRequest(VerificationResult Result, string? Release, string? Reason);
