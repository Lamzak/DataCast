using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Application.Features.Analyses.Commands.CreateAnalysis;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Application.Features.Datasets.Queries.GetDatasetProfile;
using DataCast.Application.Features.Datasets.Queries.GetDatasets;
using DataCast.Domain.Enums;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Analyses;

// Advanced mode: the user builds the plan. The AI agent will fill the same plan from a business question.
public partial class AnalysisNew
{
    private static readonly MlTaskType[] TaskTypes =
    [
        MlTaskType.Forecasting, MlTaskType.BinaryClassification, MlTaskType.MulticlassClassification, MlTaskType.Regression
    ];

    [SupplyParameterFromQuery] public Guid? DatasetId { get; set; }

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private List<DatasetListItemDto>? _datasets;
    private DatasetProfileDto? _profile;
    private string? _target;
    private MlTaskType _taskType;
    private string _question = string.Empty;
    private HashSet<string> _features = [];
    private bool _starting;

    // Forecasting settings.
    private string? _dateColumn;
    private TimeFrequency _frequency = TimeFrequency.Monthly;
    private SeriesAggregation _aggregation = SeriesAggregation.Sum;
    private int _horizon = 12;

    private bool IsForecast => _taskType == MlTaskType.Forecasting;

    // Forecasting needs a numeric target and a date column.
    private bool CanForecast =>
        _profile is not null
        && AnalysisPlanRules.SuggestDateColumn(_profile.Profile) is not null
        && _profile.Profile.Columns.Any(c => c.Name == _target && c.DataType == ColumnDataType.Numeric);

    private int? HistoryPeriods =>
        _profile?.Profile.Columns.FirstOrDefault(c => c.Name == _dateColumn)?.Date is { } date
            ? TimeSeriesRules.PeriodCount(date.Min, date.Max, _frequency)
            : null;

    protected override async Task OnInitializedAsync()
    {
        var datasets = await Sender.Send(new GetDatasetsQuery());
        _datasets = ResultHandler.Handle(datasets) ? datasets.Value : [];

        if (DatasetId is { } id)
            await LoadProfileAsync(id);
    }

    private async Task SelectDatasetAsync(Guid? id)
    {
        DatasetId = id;
        _target = null;
        _profile = null;
        if (id is { } datasetId)
            await LoadProfileAsync(datasetId);
    }

    private async Task LoadProfileAsync(Guid id)
    {
        var result = await Sender.Send(new GetDatasetProfileQuery(id));
        _profile = ResultHandler.Handle(result) ? result.Value : null;
    }

    private void SelectTarget(string target)
    {
        _target = target;
        var column = _profile!.Profile.Columns.Single(c => c.Name == target);
        _features = AnalysisPlanRules.SuggestFeatures(_profile.Profile, target).ToHashSet();
        _question = L["Analysis_DefaultQuestion", target];
        SetTaskType(AnalysisPlanRules.SuggestTaskType(column, _profile.Profile) ?? MlTaskType.BinaryClassification);
    }

    private void SetTaskType(MlTaskType taskType)
    {
        _taskType = taskType;
        if (taskType == MlTaskType.Forecasting && _dateColumn is null && AnalysisPlanRules.SuggestDateColumn(_profile!.Profile) is { } date)
            SetDateColumn(date.Name);
    }

    private void SetDateColumn(string column)
    {
        _dateColumn = column;
        if (_profile!.Profile.Columns.Single(c => c.Name == column).Date is { } date)
            SetFrequency(TimeSeriesRules.SuggestFrequency(date));
    }

    private void SetFrequency(TimeFrequency frequency)
    {
        _frequency = frequency;
        _horizon = TimeSeriesRules.SuggestHorizon(frequency);
    }

    private void ToggleFeature(string column, bool selected)
    {
        if (selected)
            _features.Add(column);
        else
            _features.Remove(column);
    }

    private async Task StartAsync()
    {
        _starting = true;
        try
        {
            var plan = IsForecast
                ? new AnalysisPlan
                {
                    TaskType = MlTaskType.Forecasting,
                    TargetColumn = _target!,
                    DateColumn = _dateColumn,
                    Frequency = _frequency,
                    Aggregation = _aggregation,
                    Horizon = _horizon
                }
                : new AnalysisPlan
                {
                    TaskType = _taskType,
                    TargetColumn = _target!,
                    // Keep the dataset's column order so plans are stable.
                    FeatureColumns = _profile!.Profile.Columns.Select(c => c.Name).Where(_features.Contains).ToList()
                };

            var result = await Sender.Send(new CreateAnalysisCommand(_profile!.Id, _question, plan));
            if (ResultHandler.Handle(result))
                Navigation.NavigateTo($"analyses/{result.Value}");
        }
        finally
        {
            _starting = false;
        }
    }
}
