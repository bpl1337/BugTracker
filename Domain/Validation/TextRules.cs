using BugTracker.Domain.Exceptions;

namespace BugTracker.Domain.Validation;

internal static class TextRules
{
    public static string Required(string? value, int maxLength, string emptyMessage, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(emptyMessage);

        return Limit(value.Trim(), maxLength, fieldName);
    }

    public static string? Optional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return Limit(value.Trim(), maxLength, fieldName);
    }

    public static string Limit(string value, int maxLength, string fieldName)
    {
        if (value.Length > maxLength)
            throw new DomainException($"{fieldName} не длиннее {maxLength} символов.");

        return value;
    }
}
