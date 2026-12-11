namespace BugTracker.Domain;

public static class AppClock
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    // Возвращает сегодняшнюю дату по времени Новосибирска; от неё считаются дедлайны и просрочка, чтобы дата не зависела от пояса сервера.
    public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone));

    // Определяет часовой пояс проекта (Новосибирск); если его нет в системе, подставляет фиксированный UTC+7.
    private static TimeZoneInfo ResolveZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Novosibirsk", out var zone))
            return zone;

        return TimeZoneInfo.CreateCustomTimeZone("UTC+07", TimeSpan.FromHours(7), "UTC+07", "UTC+07");
    }
}
