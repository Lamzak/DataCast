using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;

namespace DataCast.Application.Common.Interfaces;

// Answers questions about the data as it is: totals, averages and extremes, per period or per group. No model.
public interface IDescriptionEngine
{
    Result<TrainedModel> Describe(TabularData data, FileFormat format, DatasetProfile profile, AnalysisPlan plan);
}
