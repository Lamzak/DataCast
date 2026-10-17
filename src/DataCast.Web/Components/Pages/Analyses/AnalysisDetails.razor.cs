using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses.Commands.DeleteAnalysis;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Application.Features.Analyses.Queries.GetAnalysis;
using DataCast.Domain.Enums;
using DataCast.Web.Common;
using DataCast.Web.Reports;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Pages.Analyses;

public partial class AnalysisDetails : IDisposable
{
    [Parameter] public Guid Id { get; set; }

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private IAnalysisProgressNotifier Notifier { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;
    [Inject] private AnalysisPdfReport PdfReport { get; set; } = null!;
    [Inject] private FileDownloader Downloader { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    private AnalysisDto? _analysis;
    private bool _loaded;
    private int _modelsTried;
    private bool _exporting;

    // Row models score files; forecasts and descriptions are complete on this page.
    private bool CanApply => _analysis is { Status: AnalysisStatus.Completed }
        && AnalysisSections.Of(_analysis.TaskType) == AnalysisSection.Predict && _analysis.TaskType != MlTaskType.Forecasting;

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

    private async Task DownloadPdfAsync()
    {
        _exporting = true;
        try
        {
            var pdf = await Task.Run(() => PdfReport.Generate(_analysis!));
            await Downloader.DownloadAsync(AnalysisPdfReport.FileName(_analysis!), pdf);
        }
        finally
        {
            _exporting = false;
        }
    }

    private async Task DeleteAsync()
    {
        if (!await DialogService.ConfirmDeleteAsync(L, "Analysis_DeleteTitle", "Analysis_DeleteMessage"))
            return;

        if (ResultHandler.Handle(await Sender.Send(new DeleteAnalysisCommand(Id))))
            Navigation.NavigateTo(SectionRoutes.List(AnalysisSections.Of(_analysis!.TaskType)));
    }

    public void Dispose() => Notifier.ProgressChanged -= OnProgressAsync;
}
