namespace BugTracker.Domain.Exceptions;

public sealed class NotFoundException : DomainException
{
    // Создаёт исключение «не найдено» с текстом ошибки; обработчик ошибок превратит его в ответ 404.
    public NotFoundException(string message) : base(message)
    {
    }
}
