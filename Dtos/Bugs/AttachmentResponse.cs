using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public record AttachmentResponse(Guid Id, string FileName, string Kind, long SizeBytes)
{
    public static AttachmentResponse From(Attachment attachment) =>
        new(attachment.Id, attachment.FileName, attachment.Kind.ToString(), attachment.SizeBytes);
}
