using BugTracker.Domain.Exceptions;
using BugTracker.Domain.Validation;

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

    // Создаёт комментарий к багу от имени участника проекта; вызывается из Bug при добавлении комментария.
    internal Comment(Guid bugId, ProjectMembership author, string text)
    {
        BugId = bugId;
        Author = author;
        AuthorId = author.Id;
        Text = text;
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private Comment() { }

    // Проверяет и обрезает текст комментария (обязателен, до 4000 символов); общий для создания и редактирования.
    internal static string NormalizeText(string? text)
    {
        return TextRules.Required(text, 4000, "Введите текст комментария.", "Комментарий");
    }

    // Меняет текст комментария и ставит время правки; доступно только автору, пока он активный участник проекта.
    public void Edit(ProjectMembership by, string? text)
    {
        if (!by.IsActive || by.Id != AuthorId)
            throw new ForbiddenException("Изменять комментарий может только его автор.");

        Text = NormalizeText(text);
        EditedAt = DateTime.UtcNow;
    }
}
