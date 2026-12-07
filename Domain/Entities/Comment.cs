using BugTracker.Domain.Exceptions;

namespace BugTracker.Domain.Entities;

public class Comment
{
    public Guid Id { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public DateTime? EditedAt { get; private set; }
    public Guid BugId { get; private set; }
    public Guid AuthorId { get; private set; }
    public ProjectMembership Author { get; private set; } = null!;

    internal Comment(Guid bugId, ProjectMembership author, string text)
    {
        BugId = bugId;
        Author = author;
        AuthorId = author.Id;
        Text = text;
    }

    private Comment() { }

    public void Edit(ProjectMembership by, string text)
    {
        if (!by.IsActive || by.Id != AuthorId)
            throw new ForbiddenException("Изменять комментарий может только его автор.");

        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Введите текст комментария.");

        Text = text.Trim();
        EditedAt = DateTime.UtcNow;
    }
}
