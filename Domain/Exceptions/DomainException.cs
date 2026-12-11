namespace BugTracker.Domain.Exceptions;

public class DomainException : Exception
{
    // Создаёт общее исключение бизнес-правил с текстом ошибки; обработчик ошибок превратит его в ответ 400.
    public DomainException(string message) : base(message)
    {
    }
}
