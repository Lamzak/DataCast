using System.Linq.Expressions;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Domain.Entities;
using DataCast.Domain.Enums;

namespace DataCast.Application.Features.Analyses;

// The files on disk behind analyses (trained models, scored prediction files). The database removes the rows by
// cascade; these have to be deleted separately or they stay behind.
public sealed class AnalysisFiles(IBaseRepository<Analysis> analyses, IBaseRepository<Prediction> predictions, IFileStorage storage)
{
    private static readonly AnalysisStatus[] Running =
        [AnalysisStatus.Queued, AnalysisStatus.Profiling, AnalysisStatus.Training, AnalysisStatus.Explaining];

    // The storage keys of the matching analyses and their predictions. Fails while one is still running: its
    // background job would keep writing to a deleted analysis.
    public async Task<Result<List<string>>> CollectAsync(Expression<Func<Analysis, bool>> which, CancellationToken cancellationToken)
    {
        var rows = await analyses.ListAsync(a => new { a.Id, a.Status, a.ModelPath }, which, cancellationToken: cancellationToken);
        if (rows.Any(r => Running.Contains(r.Status)))
            return AnalysisErrors.StillRunning;

        var ids = rows.Select(r => r.Id).ToList();
        var predictionFiles = ids.Count == 0
            ? []
            : await predictions.ListAsync(p => p.ResultPath, p => ids.Contains(p.AnalysisId), cancellationToken: cancellationToken);

        return rows.Select(r => r.ModelPath).OfType<string>().Concat(predictionFiles).ToList();
    }

    public async Task DeleteAsync(IEnumerable<string> keys, CancellationToken cancellationToken)
    {
        foreach (var key in keys)
            await storage.DeleteAsync(key, cancellationToken);
    }
}
