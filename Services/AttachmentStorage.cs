using BugTracker.Domain.Exceptions;

namespace BugTracker.Services;

public class AttachmentStorage
{
    private readonly string _rootPath;

    // Запоминает корневую папку, в которой на диске хранятся файлы вложений.
    public AttachmentStorage(string rootPath)
    {
        _rootPath = rootPath;
    }

    // Сохраняет содержимое вложения в файл с именем storageName; вызывается при загрузке файла к багу, CreateNew не даёт перезаписать существующий файл.
    public async Task SaveAsync(string storageName, Stream content)
    {
        Directory.CreateDirectory(_rootPath);
        await using var file = new FileStream(GetPath(storageName), FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(file);
    }

    // Открывает файл вложения на чтение для скачивания; если файла на диске нет, выбрасывает NotFoundException (ответ 404).
    public Stream Open(string storageName)
    {
        var path = GetPath(storageName);
        if (!File.Exists(path))
            throw new NotFoundException("Файл вложения не найден.");

        return new FileStream(path, FileMode.Open, FileAccess.Read);
    }

    // Удаляет файл вложения; нужен для отката, если запись о вложении не удалось сохранить в базе.
    public void Delete(string storageName)
    {
        File.Delete(GetPath(storageName));
    }

    // Собирает полный путь к файлу вложения из корневой папки и внутреннего имени файла.
    private string GetPath(string storageName) => Path.Combine(_rootPath, storageName);
}
