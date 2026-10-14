using DataCast.Application.Common.Results;
using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Common;

// Shows failed results as a snackbar so pages only deal with the success path.
public sealed class ResultHandler(ISnackbar snackbar, IStringLocalizer<SharedResource> localizer)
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
    private string Translate(Error error)
    {
        var localized = localizer["Error_" + error.Code.Replace('.', '_')];
        return localized.ResourceNotFound ? error.Message : localized.Value;
    }
}
