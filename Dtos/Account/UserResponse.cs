using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Account;

public record UserResponse(Guid Id, string Name, string Surname, string Email)
{
    public static UserResponse From(User user) => new(user.Id, user.Name, user.Surname, user.Email);
}
