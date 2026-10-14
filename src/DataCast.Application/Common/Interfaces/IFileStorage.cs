namespace DataCast.Application.Common.Interfaces;

// Files are addressed by a relative key such as "datasets/{id}.csv"; only the key is stored in the database.
public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    Stream OpenRead(string key);

    Task<string> MoveAsync(string key, string folder, string fileName, CancellationToken cancellationToken = default);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    bool Exists(string key);

    long GetSize(string key);

    // Keys in a folder whose files were last written before the cutoff.
    IReadOnlyList<string> ListOlderThan(string folder, DateTime cutoffUtc);
}
