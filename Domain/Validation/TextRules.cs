using BugTracker.Domain.Exceptions;

namespace BugTracker.Domain.Validation;

internal static class TextRules
{
    // Проверяет обязательное текстовое поле: обрезает пробелы, при пустом значении бросает исключение, затем проверяет максимальную длину.
    public static string Required(string? value, int maxLength, string emptyMessage, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(emptyMessage);

        return Limit(value.Trim(), maxLength, fieldName);
    }

    // Обрабатывает необязательное поле: пустое значение превращает в null, иначе обрезает пробелы и проверяет длину.
    public static string? Optional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return Limit(value.Trim(), maxLength, fieldName);
    }

    // Проверяет, что строка не длиннее допустимого; общее правило длины для всех текстовых полей.
    public static string Limit(string value, int maxLength, string fieldName)
    {
        if (value.Length > maxLength)
            throw new DomainException($"{fieldName} не длиннее {maxLength} символов.");

        return value;
    }
}
