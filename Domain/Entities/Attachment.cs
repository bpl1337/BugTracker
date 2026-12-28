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

    internal Attachment(Guid bugId, AttachmentKind kind, string fileName, long sizeBytes, string storagePath)
    {
        BugId = bugId;
        Kind = kind;
        FileName = fileName;
        SizeBytes = sizeBytes;
        StoragePath = storagePath;
    }

    private Attachment() { }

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
