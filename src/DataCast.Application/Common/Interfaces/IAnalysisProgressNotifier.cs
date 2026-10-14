using DataCast.Application.Common.Models;

namespace DataCast.Application.Common.Interfaces;

// Singleton bridge between background jobs and Blazor circuits.
public interface IAnalysisProgressNotifier
{
    event Func<AnalysisProgress, Task>? ProgressChanged;

    Task NotifyAsync(AnalysisProgress progress);
}
