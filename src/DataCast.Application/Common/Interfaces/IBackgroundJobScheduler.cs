namespace DataCast.Application.Common.Interfaces;

// Keeps Hangfire out of the Application layer.
public interface IBackgroundJobScheduler
{
    string EnqueueAnalysis(Guid analysisId);
}
