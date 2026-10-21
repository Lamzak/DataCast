using System.Globalization;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Agent.Queries.PlanQuestion;
using DataCast.Application.Features.Agent.Queries.SuggestQuestions;
using DataCast.Application.Features.Agent;
using DataCast.Application.Features.Analyses.Commands.CreateAnalysis;
using DataCast.Application.Features.Analyses;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Application.Features.Datasets.Queries.GetDatasetProfile;
using DataCast.Application.Features.Datasets.Queries.GetDatasets;
using DataCast.Domain.Enums;
using DataCast.Web.Common;
using DataCast.Web.Components.Shared;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Pages.Analyses;

// Two ways to build a plan: ask the AI (it plans, the user confirms), or Advanced (the user picks everything).
// Used by both sections: Describe (analyses/new) and Predict (predictions/new).
public partial class AnalysisForm
{
    private const int AskTab = 0;
    private const int AdvancedTab = 1;

    [Parameter, EditorRequired] public AnalysisSection Section { get; set; }
    [Parameter] public Guid? DatasetId { get; set; }
    [Parameter] public string? Question { get; set; }

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private PlanHandoff Handoff { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private Guid? _datasetId;
    private List<DatasetListItemDto>? _datasets;
    private DatasetProfileDto? _profile;
    private int _tab = AskTab;

    // Ask the AI.
    private string _askQuestion = string.Empty;
    private bool _planning;
    private string? _refusal;
    private bool _suggesting;
    private IReadOnlyList<SuggestedQuestion> _suggestions = [];

    // Advanced.
    private string? _target;
    private MlTaskType _taskType;
    private string _question = string.Empty;
    private HashSet<string> _features = [];
    private bool _starting;
    private string? _dateColumn;
    private TimeFrequency _frequency = TimeFrequency.Monthly;
    private SeriesAggregation _aggregation = SeriesAggregation.Sum;
    private int _horizon = 12;
    private string? _groupBy;
    private Extreme? _highlight;
    private int _highlightCount = 1;
    // Carried over from the agent's plan; the Advanced form has no fields for the window.
    private DateTime? _highlightFrom, _highlightTo;

    private static string Language => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "sq";

    private bool IsDescribe => Section == AnalysisSection.Describe;

    private string TitleKey => IsDescribe ? "Analysis_NewTitle" : "Prediction_NewTitle";

    private string SubtitleKey => IsDescribe ? "Analysis_NewSubtitle" : "Prediction_NewSubtitle";

    private string PlaceholderKey => IsDescribe ? "Ask_PlaceholderDescribe" : "Ask_Placeholder";

    private IReadOnlyList<MlTaskType> TaskTypes => AnalysisSections.TaskTypes(Section);

    private bool IsForecast => _taskType == MlTaskType.Forecasting;

    private bool IsDescription => _taskType == MlTaskType.Description;

    private bool TargetIsNumeric => _profile?.Profile.Columns.Any(c => c.Name == _target && c.DataType == ColumnDataType.Numeric) == true;

    // Columns a description can compare across: a handful of categories, not the target itself.
    private IEnumerable<ColumnProfile> GroupColumns =>
        _profile?.Profile.Columns.Where(c => c.Name != _target && AnalysisPlanRules.CanGroupBy(c)) ?? [];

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
        _askQuestion = Question ?? string.Empty;
        _datasetId = DatasetId;

        var datasets = await Sender.Send(new GetDatasetsQuery());
        _datasets = ResultHandler.Handle(datasets) ? datasets.Value : [];

        // A plan edited from the other section arrives with its dataset and opens in Advanced.
        if (Handoff.Take() is { } handoff)
        {
            _datasetId = handoff.DatasetId;
            await LoadProfileAsync(handoff.DatasetId);
            if (_profile is not null)
            {
                _askQuestion = handoff.Question;
                ApplyPlan(handoff.Plan, handoff.Question);
                _tab = AdvancedTab;
            }
            return;
        }

        if (_datasetId is { } id)
            await LoadProfileAsync(id);
    }

    private async Task SelectDatasetAsync(Guid? id)
    {
        _datasetId = id;
        _target = null;
        _profile = null;
        _suggestions = [];
        if (id is { } datasetId)
            await LoadProfileAsync(datasetId);
    }

    private async Task LoadProfileAsync(Guid id)
    {
        var result = await Sender.Send(new GetDatasetProfileQuery(id));
        _profile = ResultHandler.Handle(result) ? result.Value : null;
    }

    private async Task SuggestAsync()
    {
        _suggesting = true;
        try
        {
            var result = await Sender.Send(new SuggestQuestionsQuery(_profile!.Id, Section, Language));
            if (ResultHandler.Handle(result))
                _suggestions = result.Value;
        }
        finally
        {
            _suggesting = false;
        }
    }

    private async Task PlanAsync()
    {
        AgentPlan agentPlan;
        _planning = true;
        _refusal = null;
        try
        {
            var result = await Sender.Send(new PlanQuestionQuery(_profile!.Id, _askQuestion, Language));

            // Shown next to the question rather than as a snackbar: it explains what the data is missing.
            if (result.FirstError is { Code: AgentErrors.NotAnswerableCode } refusal)
            {
                _refusal = refusal.Message;
                return;
            }
            if (!ResultHandler.Handle(result))
                return;
            agentPlan = result.Value;
        }
        finally
        {
            _planning = false;
        }

        // A question that belongs to the other section is still planned; the dialog says where it will be saved.
        var planSection = AnalysisSections.Of(agentPlan.Plan.TaskType);

        // Hide the spinner before the dialog opens; the handler only re-renders when it finishes.
        StateHasChanged();
        var parameters = new DialogParameters<ConfirmPlanDialog>
        {
            { d => d.Plan, agentPlan.Plan },
            { d => d.Question, _askQuestion },
            { d => d.MovesTo, planSection == Section ? null : planSection }
        };
        var dialog = await DialogService.ShowAsync<ConfirmPlanDialog>(null, parameters, new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true });
        var outcome = await dialog.Result;
        if (outcome is null || outcome.Canceled)
            return;

        if (outcome.Data is ConfirmPlanDialog.PlanDecision.Edit)
        {
            if (planSection != Section)
            {
                Handoff.Set(_profile!.Id, _askQuestion, agentPlan.Plan);
                Navigation.NavigateTo(SectionRoutes.New(planSection));
                return;
            }

            ApplyPlan(agentPlan.Plan, _askQuestion);
            _tab = AdvancedTab;
            return;
        }

        await CreateAsync(_askQuestion, agentPlan.Plan);
    }

    // Opens the agent's plan in the Advanced form for changes.
    private void ApplyPlan(AnalysisPlan plan, string question)
    {
        _target = plan.TargetColumn;
        _taskType = plan.TaskType;
        _question = question;
        _features = plan.FeatureColumns.ToHashSet();
        _dateColumn = plan.DateColumn;
        _frequency = plan.Frequency ?? _frequency;
        _aggregation = plan.Aggregation;
        _horizon = plan.Horizon ?? _horizon;
        _groupBy = plan.GroupBy;
        _highlight = plan.Highlight;
        _highlightCount = plan.HighlightCount ?? 1;
        (_highlightFrom, _highlightTo) = (plan.HighlightFrom, plan.HighlightTo);
    }

    private void SelectTarget(string target)
    {
        _target = target;
        var column = _profile!.Profile.Columns.Single(c => c.Name == target);
        _features = AnalysisPlanRules.SuggestFeatures(_profile.Profile, target).ToHashSet();
        _question = L["Analysis_DefaultQuestion", target];
        SetTaskType(IsDescribe
            ? MlTaskType.Description
            : AnalysisPlanRules.SuggestTaskType(column, _profile.Profile) ?? MlTaskType.BinaryClassification);
    }

    private void SetTaskType(MlTaskType taskType)
    {
        _taskType = taskType;
        if (taskType == MlTaskType.Forecasting && _dateColumn is null && AnalysisPlanRules.SuggestDateColumn(_profile!.Profile) is { } date)
            SetDateColumn(date.Name);
    }

    private void SetDateColumn(string? column)
    {
        _dateColumn = column;
        if (column is not null)
            _groupBy = null;
        if (column is not null && _profile!.Profile.Columns.Single(c => c.Name == column).Date is { } date)
            SetFrequency(TimeSeriesRules.SuggestFrequency(date));
    }

    // A description is broken down by period or by group, not both.
    private void SetGroupBy(string? column)
    {
        _groupBy = column;
        if (column is not null)
            _dateColumn = null;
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

    private Task StartAsync()
    {
        var plan = IsDescription
            ? new AnalysisPlan
            {
                TaskType = MlTaskType.Description,
                TargetColumn = _target!,
                DateColumn = _dateColumn,
                Frequency = _dateColumn is null ? null : _frequency,
                GroupBy = _dateColumn is null ? _groupBy : null,
                Aggregation = _aggregation
            }
            : IsForecast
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

        // Marks only apply to breakdowns and forecasts.
        if (_highlight is { } extreme && AnalysisHighlights.Supports(plan))
            plan = plan with { Highlight = extreme, HighlightCount = _highlightCount, HighlightFrom = _highlightFrom, HighlightTo = _highlightTo };

        return CreateAsync(_question, plan);
    }

    private async Task CreateAsync(string question, AnalysisPlan plan)
    {
        _starting = true;
        try
        {
            var result = await Sender.Send(new CreateAnalysisCommand(_profile!.Id, question, plan with { Language = Language }));
            if (ResultHandler.Handle(result))
                Navigation.NavigateTo(SectionRoutes.Details(result.Value, plan.TaskType));
        }
        finally
        {
            _starting = false;
        }
    }
}
