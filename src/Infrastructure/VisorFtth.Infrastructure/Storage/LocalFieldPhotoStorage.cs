using VisorFtth.Application.Common;

namespace VisorFtth.Infrastructure.Storage;

public sealed class LocalFieldPhotoStorage : IFieldPhotoStorage
{
    private readonly string _rootPath;

    public LocalFieldPhotoStorage(string uploadsPath)
    {
        var configured = string.IsNullOrWhiteSpace(uploadsPath)
            ? Path.Combine(AppContext.BaseDirectory, "data", "uploads")
            : uploadsPath;

        _rootPath = Path.GetFullPath(configured);
        Directory.CreateDirectory(_rootPath);
    }

    public Task<StoredPhotoFile> SaveAsync(
        Guid tenantId,
        Guid napBoxId,
        Stream content,
        string extension,
        CancellationToken ct) =>
        SaveScopedAsync(tenantId, "naps", napBoxId, content, extension, ct);

    public Task<StoredPhotoFile> SaveTicketPhotoAsync(
        Guid tenantId,
        Guid ticketId,
        Stream content,
        string extension,
        CancellationToken ct) =>
        SaveScopedAsync(tenantId, "tickets", ticketId, content, extension, ct);

    private async Task<StoredPhotoFile> SaveScopedAsync(
        Guid tenantId,
        string scopeFolder,
        Guid entityId,
        Stream content,
        string extension,
        CancellationToken ct)
    {
        var normalizedExt = extension.StartsWith('.') ? extension.ToLowerInvariant() : $".{extension.ToLowerInvariant()}";
        var fileName = $"{Guid.NewGuid():N}{normalizedExt}";
        var relativeDir = Path.Combine(tenantId.ToString("N"), scopeFolder, entityId.ToString("N"));
        var relativePath = Path.Combine(relativeDir, fileName);
        var fullPath = ResolveSafePath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, ct);
        await fileStream.FlushAsync(ct);

        var fileInfo = new FileInfo(fullPath);
        return new StoredPhotoFile(fileName, relativePath.Replace('\\', '/'), fileInfo.Length);
    }

    public Stream? OpenRead(string relativePath)
    {
        var fullPath = ResolveSafePath(relativePath);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public void DeleteIfExists(string relativePath)
    {
        var fullPath = ResolveSafePath(relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private string ResolveSafePath(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(_rootPath, normalized));
        var rootWithSep = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;

        if (!combined.StartsWith(rootWithSep, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Ruta de archivo fuera del directorio permitido.");
        }

        return combined;
    }
}
