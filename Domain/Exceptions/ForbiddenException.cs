namespace BugTracker.Domain.Exceptions;

public sealed class ForbiddenException : DomainException
{
    // Создаёт исключение «нет прав» с текстом ошибки; обработчик ошибок превратит его в ответ 403.
    public ForbiddenException(string message) : base(message)
    {
    }
}
