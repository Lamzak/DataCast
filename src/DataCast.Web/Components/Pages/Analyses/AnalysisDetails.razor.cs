using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Application.Features.Analyses.Queries.GetAnalysis;
using DataCast.Domain.Enums;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Analyses;

public partial class AnalysisDetails : IDisposable
{
    [Parameter] public Guid Id { get; set; }

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private IAnalysisProgressNotifier Notifier { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private AnalysisDto? _analysis;
    private bool _loaded;
    private int _modelsTried;

    private bool IsRunning => _analysis?.Status is AnalysisStatus.Queued or AnalysisStatus.Profiling or AnalysisStatus.Training or AnalysisStatus.Explaining;

    private string Subtitle => _analysis is null
        ? string.Empty
        : $"{L[$"TaskType_{_analysis.TaskType}"]} · {_analysis.TargetColumn} · {Formatters.DateTime(_analysis.CreatedAt)}";

    private string ErrorText
    {
        get
        {
            var localized = L["Error_" + (_analysis?.ErrorCode ?? string.Empty).Replace('.', '_')];
            return localized.ResourceNotFound ? L["Error_Unexpected"] : localized.Value;
        }
    }

    protected override void OnInitialized() => Notifier.ProgressChanged += OnProgressAsync;

    protected override async Task OnParametersSetAsync()
    {
        _loaded = false;
        await LoadAsync();
        _loaded = true;
    }

    private async Task LoadAsync()
    {
        var result = await Sender.Send(new GetAnalysisQuery(Id));
        _analysis = result.IsSuccess ? result.Value : null;
    }

    // Raised on a Hangfire worker thread; InvokeAsync moves back onto this circuit.
    private async Task OnProgressAsync(AnalysisProgress progress)
    {
        if (progress.AnalysisId != Id)
            return;

        await InvokeAsync(async () =>
        {
            _modelsTried = progress.ModelsTried;
            if (progress.Status != _analysis?.Status)
                await LoadAsync();
            StateHasChanged();
        });
    }

    private static IEnumerable<string> HeadlineMetrics(TrainingResult result) =>
        MetricFormatter.Headline.TryGetValue(result.TaskType.ToString(), out var names) ? names : result.Metrics.Select(m => m.Name);

    private static double? Metric(IEnumerable<MetricValue> metrics, string name) =>
        metrics.FirstOrDefault(m => m.Name == name)?.Value;

    private static string PeriodLabel(DateTime period, TimeFrequency frequency) => frequency switch
    {
        TimeFrequency.Yearly => period.ToString("yyyy"),
        TimeFrequency.Quarterly => $"Q{(period.Month - 1) / 3 + 1} {period:yyyy}",
        TimeFrequency.Monthly => period.ToString("MMMM yyyy"),
        _ => period.ToString("d")
    };

    public void Dispose() => Notifier.ProgressChanged -= OnProgressAsync;
}
