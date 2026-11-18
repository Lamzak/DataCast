using DataCast.Application.Common.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DataCast.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    // Relative paths resolve against the app's content root.
    public string RootPath { get; set; } = "storage";
}

// Local disk storage; swappable for Azure Blob or S3 behind IFileStorage.
internal sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<StorageOptions> options, IHostEnvironment environment)
    {
        _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.RootPath));
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        var key = $"{folder}/{Guid.NewGuid():N}{extension}";
        var path = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, cancellationToken);
        return key;
    }

    public Stream OpenRead(string key) =>
        new FileStream(Resolve(key), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);

    public Task<string> MoveAsync(string key, string folder, string fileName, CancellationToken cancellationToken = default)
    {
        var targetKey = $"{folder}/{fileName}";
        var target = Resolve(targetKey);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Move(Resolve(key), target);
        return Task.FromResult(targetKey);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = Resolve(key);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    public bool Exists(string key) => File.Exists(Resolve(key));

    public long GetSize(string key) => new FileInfo(Resolve(key)).Length;

    // Keys of the folders directly inside a folder, e.g. one per company.
    public IReadOnlyList<string> ListFolders(string folder)
    {
        var directory = new DirectoryInfo(Resolve(folder));
        return directory.Exists
            ? directory.EnumerateDirectories().Select(d => $"{folder}/{d.Name}").ToList()
            : [];
    }

    public IReadOnlyList<string> ListOlderThan(string folder, DateTime cutoffUtc)
    {
        var directory = new DirectoryInfo(Resolve(folder));
        if (!directory.Exists)
            return [];

        return directory.EnumerateFiles()
            .Where(file => file.LastWriteTimeUtc < cutoffUtc)
            .Select(file => $"{folder}/{file.Name}")
            .ToList();
    }

    // Keys must stay inside the storage root.
    private string Resolve(string key)
    {
        var path = Path.GetFullPath(Path.Combine(_root, key));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Storage key '{key}' points outside the storage root.");
        return path;
    }
}
