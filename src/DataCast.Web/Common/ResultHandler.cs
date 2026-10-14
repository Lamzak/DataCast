using DataCast.Application.Common.Results;
using MudBlazor;

namespace DataCast.Web.Common;

// Shows failed results as a snackbar so pages only deal with the success path.
public sealed class ResultHandler(ISnackbar snackbar)
{
    public bool Handle(Result result)
    {
        if (result.IsSuccess)
            return true;

        var severity = result.FirstError?.Type == ErrorType.Validation ? Severity.Warning : Severity.Error;
        snackbar.Add(string.Join(Environment.NewLine, result.Errors.Select(e => e.Message)), severity);
        return false;
    }
}
