using BugTracker.Domain.Exceptions;

namespace BugTracker.Services;

public class AttachmentStorage
{
    private readonly string _rootPath;

    public AttachmentStorage(string rootPath)
    {
        _rootPath = rootPath;
    }

    public async Task SaveAsync(string storageName, Stream content)
    {
        Directory.CreateDirectory(_rootPath);
        await using var file = new FileStream(GetPath(storageName), FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(file);
    }

    public Stream Open(string storageName)
    {
        var path = GetPath(storageName);
        if (!File.Exists(path))
            throw new NotFoundException("Файл вложения не найден.");

        return new FileStream(path, FileMode.Open, FileAccess.Read);
    }

    public void Delete(string storageName)
    {
        File.Delete(GetPath(storageName));
    }

    private string GetPath(string storageName) => Path.Combine(_rootPath, storageName);
}
