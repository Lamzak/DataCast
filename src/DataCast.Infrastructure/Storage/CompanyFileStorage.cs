using DataCast.Application.Common.Interfaces;

namespace DataCast.Infrastructure.Storage;

// Files of each company live under "companies/{id}/": new keys get the prefix and another company's keys are refused.
internal sealed class CompanyFileStorage(LocalFileStorage storage, ICurrentUser user) : IFileStorage
{
    public const string CompaniesFolder = "companies";

    public static string RootOf(Guid companyId) => $"{CompaniesFolder}/{companyId:N}";

    private string Root => user.CompanyId is { } companyId
        ? RootOf(companyId)
        : throw new InvalidOperationException("Files can only be stored for a company.");

    public Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default) =>
        storage.SaveAsync(content, $"{Root}/{folder}", extension, cancellationToken);

    public Stream OpenRead(string key) => storage.OpenRead(Allowed(key));

    public Task<string> MoveAsync(string key, string folder, string fileName, CancellationToken cancellationToken = default) =>
        storage.MoveAsync(Allowed(key), $"{Root}/{folder}", fileName, cancellationToken);

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
        storage.DeleteAsync(Allowed(key), cancellationToken);

    public bool Exists(string key) => storage.Exists(Allowed(key));

    public long GetSize(string key) => storage.GetSize(Allowed(key));

    public IReadOnlyList<string> ListOlderThan(string folder, DateTime cutoffUtc) =>
        storage.ListOlderThan($"{Root}/{folder}", cutoffUtc);

    // Keys from before companies existed have no prefix; they are only reachable through the company's own rows.
    private string Allowed(string key)
    {
        var root = Root;
        if (key.Contains("..", StringComparison.Ordinal) || key.Contains('\\'))
            throw new InvalidOperationException($"Storage key '{key}' is not allowed.");
        if (key.StartsWith(CompaniesFolder + "/", StringComparison.Ordinal) && !key.StartsWith(root + "/", StringComparison.Ordinal))
            throw new InvalidOperationException($"Storage key '{key}' belongs to another company.");
        return key;
    }
}
