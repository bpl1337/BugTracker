using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;

public class Attachment
{
    public const long MaxSizeBytes = 10485760;

    public Guid Id { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string StoragePath { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public AttachmentKind Kind { get; private set; }

    public Guid BugId { get; private set; }

    // Создаёт вложение к багу (лог или скриншот); вызывается из Bug при добавлении файла.
    internal Attachment(Guid bugId, AttachmentKind kind, string fileName, long sizeBytes, string storagePath)
    {
        BugId = bugId;
        Kind = kind;
        FileName = fileName;
        SizeBytes = sizeBytes;
        StoragePath = storagePath;
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private Attachment() { }

    // Проверяет вложение: размер до 10 МБ, для логов только .log/.txt, для скриншотов только .png/.jpg/.jpeg; нужен до сохранения файла.
    public static bool IsAcceptable(AttachmentKind kind, string fileName, long sizeBytes)
    {
        if (sizeBytes <= 0 || sizeBytes > MaxSizeBytes)
            return false;

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return kind switch
        {
            AttachmentKind.Log => ext is ".log" or ".txt",
            AttachmentKind.Screenshot => ext is ".png" or ".jpg" or ".jpeg",
            _ => false
        };
    }
}
