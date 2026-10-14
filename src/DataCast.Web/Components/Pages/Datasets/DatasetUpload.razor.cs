using DataCast.Application.Common.Models;
using DataCast.Application.Features.Datasets;
using DataCast.Application.Features.Datasets.Commands.CreateDataset;
using DataCast.Application.Features.Datasets.Commands.StageDatasetFile;
using DataCast.Application.Features.Datasets.Queries.PreviewDatasetFile;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Datasets;

public partial class DatasetUpload
{
    private static readonly string[] StepLabels = ["Upload_StepUpload", "Upload_StepReview", "Upload_StepProfile"];
    private static readonly string Accept = string.Join(",", DatasetFileRules.AllowedExtensions);

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private int _step;
    private bool _busy;
    private bool _saving;
    private string _fileKey = string.Empty;
    private string _fileName = string.Empty;
    private string _name = string.Empty;
    private FileFormat _format = new();
    private IReadOnlyList<string> _sheetNames = [];
    private TabularData _table = new([], []);

    private bool IsExcel => _format.FileType == SourceFileType.Excel;

    private (string Value, string Label)[] DelimiterOptions =>
    [
        (",", L["Sep_Comma"]), (";", L["Sep_Semicolon"]), ("\t", L["Sep_Tab"]), ("|", $"{L["Sep_Pipe"]} (|)")
    ];

    private (string Value, string Label)[] DecimalOptions => [(".", L["Sep_Dot"]), (",", L["Sep_Comma"])];

    private (string Value, string Label)[] ThousandsOptions =>
    [
        ("", L["Sep_None"]), (".", L["Sep_Dot"]), (",", L["Sep_Comma"]), (" ", L["Sep_Space"])
    ];

    private async Task UploadAsync(IBrowserFile file)
    {
        _busy = true;
        try
        {
            // The command validates the size before the stream is read.
            await using var stream = file.OpenReadStream(Math.Max(file.Size, 1));
            var result = await Sender.Send(new StageDatasetFileCommand(file.Name, file.Size, stream));
            if (!ResultHandler.Handle(result))
                return;

            var preview = result.Value;
            _fileKey = preview.FileKey;
            _fileName = preview.FileName;
            _format = preview.Format;
            _sheetNames = preview.SheetNames;
            _table = preview.Preview;
            _name = Path.GetFileNameWithoutExtension(preview.FileName);
            _step = 1;
        }
        finally
        {
            _busy = false;
        }
    }

    private Task SetDelimiterAsync(string value) => RefreshPreviewAsync(_format with { Delimiter = value });

    private Task SetDecimalAsync(string value) => RefreshPreviewAsync(_format with
    {
        DecimalSeparator = value,
        ThousandsSeparator = _format.ThousandsSeparator == value ? null : _format.ThousandsSeparator
    });

    private Task SetThousandsAsync(string value) =>
        RefreshPreviewAsync(_format with { ThousandsSeparator = string.IsNullOrEmpty(value) ? null : value });

    private Task SetHeaderAsync(bool value) => RefreshPreviewAsync(_format with { HasHeader = value });

    private Task SetSkipRowsAsync(int value) => RefreshPreviewAsync(_format with { SkipRows = Math.Clamp(value, 0, 50) });

    private Task SetTransposeAsync(bool value) => RefreshPreviewAsync(_format with { Transpose = value });

    private Task SetSheetAsync(string value) => RefreshPreviewAsync(_format with { SheetName = value });

    private async Task RefreshPreviewAsync(FileFormat format)
    {
        _format = format;
        _busy = true;
        try
        {
            var result = await Sender.Send(new PreviewDatasetFileQuery(_fileKey, format));
            if (ResultHandler.Handle(result))
                _table = result.Value;
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task SaveAsync()
    {
        _busy = _saving = true;
        try
        {
            var result = await Sender.Send(new CreateDatasetCommand(_fileKey, _fileName, _name, _format));
            if (ResultHandler.Handle(result))
            {
                _step = 2;
                Navigation.NavigateTo($"datasets/{result.Value}");
            }
        }
        finally
        {
            _busy = _saving = false;
        }
    }

    private void Restart()
    {
        _step = 0;
        _fileKey = string.Empty;
        _table = new TabularData([], []);
    }

    private static string LabelOf((string Value, string Label)[] options, string? value) =>
        options.FirstOrDefault(o => o.Value == (value ?? string.Empty)).Label ?? value ?? string.Empty;
}
