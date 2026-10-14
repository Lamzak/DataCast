using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Datasets.Queries.PreviewDatasetFile;

// Re-reads the staged file after the user corrects the detected format.
public sealed record PreviewDatasetFileQuery(string FileKey, FileFormat Format) : IQuery<Result<TabularData>>;

public sealed class PreviewDatasetFileQueryHandler(IFileStorage storage, ITabularFileReader reader)
    : IQueryHandler<PreviewDatasetFileQuery, Result<TabularData>>
{
    public async ValueTask<Result<TabularData>> Handle(PreviewDatasetFileQuery query, CancellationToken cancellationToken)
    {
        if (!storage.Exists(query.FileKey))
            return DatasetErrors.StagedFileMissing;

        return await reader.ReadAsync(query.FileKey, query.Format, DatasetFileRules.PreviewRowCount, cancellationToken);
    }
}
