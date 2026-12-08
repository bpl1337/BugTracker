using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public record CommentResponse(Guid Id, string Author, string Text, DateTime CreatedAt, DateTime? EditedAt)
{
    public static CommentResponse From(Comment comment) =>
        new(comment.Id, MemberNames.Of(comment.Author), comment.Text, comment.CreatedAt, comment.EditedAt);
}
