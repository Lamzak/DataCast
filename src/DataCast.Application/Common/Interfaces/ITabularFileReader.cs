using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;

namespace DataCast.Application.Common.Interfaces;

// Reads CSV and Excel files stored in IFileStorage.
public interface ITabularFileReader
{
    Task<Result<FileInspection>> InspectAsync(string fileKey, CancellationToken cancellationToken = default);

    Task<Result<TabularData>> ReadAsync(
        string fileKey,
        FileFormat format,
        int? maxRows = null,
        CancellationToken cancellationToken = default);
}
