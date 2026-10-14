using DataCast.Application.Common.Results;
using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Common;

// Shows failed results as a snackbar in the selected UI language, so pages only deal with the success path.
public sealed class ResultHandler(ISnackbar snackbar, IStringLocalizer<SharedResource> localizer, ILogger<ResultHandler> logger)
{
    public bool Handle(Result result)
    {
        if (result.IsSuccess)
            return true;

        var severity = result.FirstError?.Type == ErrorType.Validation ? Severity.Warning : Severity.Error;
        var messages = result.Errors.Select(Translate).Distinct();
        snackbar.Add(string.Join(Environment.NewLine, messages), severity);
        return false;
    }

    // Error codes map to "Error_" resource keys, e.g. Dataset.FileEmpty -> Error_Dataset_FileEmpty.
    // Unmapped codes get a generic translated message instead of leaking English text.
    private string Translate(Error error)
    {
        var localized = localizer["Error_" + error.Code.Replace('.', '_')];
        if (!localized.ResourceNotFound)
            return localized.Value;

        logger.LogWarning("No translation for error {Code}: {Message}", error.Code, error.Message);
        return localizer[error.Type == ErrorType.Validation ? "Error_InvalidInput" : "Error_Unexpected"].Value;
    }
}
