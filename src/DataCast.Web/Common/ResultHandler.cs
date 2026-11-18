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
        snackbar.Add(string.Join(Environment.NewLine, Messages(result)), severity);
        return false;
    }

    // The translated errors of a failed result, for pages that show them inline (account forms have no snackbar).
    public IReadOnlyList<string> Messages(Result result) => result.Errors.Select(Translate).Distinct().ToList();

    // Error codes map to "Error_" resource keys, e.g. Dataset.FileEmpty -> Error_Dataset_FileEmpty. A "{0}" in the
    // translation receives the error's message (e.g. missing column names). Unmapped codes get a generic message.
    private string Translate(Error error)
    {
        var localized = localizer["Error_" + error.Code.Replace('.', '_'), error.Message];
        if (!localized.ResourceNotFound)
            return localized.Value;

        logger.LogWarning("No translation for error {Code}: {Message}", error.Code, error.Message);
        return localizer[error.Type == ErrorType.Validation ? "Error_InvalidInput" : "Error_Unexpected"].Value;
    }
}
