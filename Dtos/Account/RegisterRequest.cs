namespace BugTracker.Dtos.Account;

public record RegisterRequest(string? Name, string? Surname, string? Email, string? Password);
