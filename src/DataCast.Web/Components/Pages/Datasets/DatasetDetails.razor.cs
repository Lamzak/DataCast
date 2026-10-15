using DataCast.Application.Features.Datasets.Queries.GetDatasetFile;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Datasets.Commands.DeleteDataset;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Application.Features.Datasets.Queries.GetDatasetProfile;
using DataCast.Domain.Enums;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Pages.Datasets;

public partial class DatasetDetails
{
    [Parameter] public Guid Id { get; set; }

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private FileDownloader Downloader { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private DatasetProfileDto? _dataset;
    private bool _loaded;

    private string Subtitle => _dataset is null
        ? string.Empty
        : $"{_dataset.OriginalFileName} · {Formatters.FileSize(_dataset.FileSizeBytes)} · " +
          L["Profile_Uploaded", Formatters.DateTime(_dataset.CreatedAt)];

    private double MissingShare
    {
        get
        {
            var profile = _dataset!.Profile;
            var cells = (double)profile.RowCount * profile.ColumnCount;
            return cells == 0 ? 0 : profile.MissingCells / cells;
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        _loaded = false;
        var result = await Sender.Send(new GetDatasetProfileQuery(Id));
        _dataset = result.IsSuccess ? result.Value : null;
        _loaded = true;
    }

    private async Task DownloadAsync()
    {
        var file = await Sender.Send(new GetDatasetFileQuery(_dataset!.Id));
        if (ResultHandler.Handle(file))
            await Downloader.DownloadAsync(file.Value);
    }

    private async Task DeleteAsync()
    {
        var confirmed = await DialogService.ShowMessageBoxAsync(
            L["Profile_DeleteTitle"],
            L["Profile_DeleteMessage"].Value,
            yesText: L["Common_Delete"],
            cancelText: L["Common_Cancel"]);

        if (confirmed != true)
            return;

        var result = await Sender.Send(new DeleteDatasetCommand(Id));
        if (ResultHandler.Handle(result))
            Navigation.NavigateTo("datasets");
    }

    private string Summary(ColumnProfile column) => column.DataType switch
    {
        ColumnDataType.Numeric when column.Numeric is { } n =>
            $"{Formatters.Number(n.Min)} - {Formatters.Number(n.Max)} · {L["Profile_Mean"]} {Formatters.Number(n.Mean)}",
        ColumnDataType.DateTime when column.Date is { } d =>
            $"{d.Min:d} - {d.Max:d} · {L[$"Frequency_{d.Frequency}"]}",
        ColumnDataType.Categorical or ColumnDataType.Boolean when column.TopValues is { Count: > 0 } top =>
            string.Join(", ", top.Take(3).Select(v => $"{v.Value} ({v.Count:N0})")),
        _ when column.IsIdentifier => L["Profile_Identifier"],
        _ => "-"
    };

    private static Color TypeColor(ColumnProfile column) => column.DataType switch
    {
        ColumnDataType.Numeric => Color.Primary,
        ColumnDataType.Categorical => Color.Info,
        ColumnDataType.Boolean => Color.Tertiary,
        ColumnDataType.DateTime => Color.Success,
        _ => Color.Default
    };

    private static string IssueIcon(QualityIssue issue) => issue.Type switch
    {
        QualityIssueType.HighMissing or QualityIssueType.InvalidValues or QualityIssueType.DuplicateRows
            => Icons.Material.Outlined.WarningAmber,
        _ => Icons.Material.Outlined.Info
    };

    private static Color IssueColor(QualityIssue issue) => issue.Type switch
    {
        QualityIssueType.HighMissing or QualityIssueType.InvalidValues or QualityIssueType.DuplicateRows => Color.Warning,
        _ => Color.Info
    };
}
