using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Common;

public static class DialogExtensions
{
    // The same "are you sure" box for every delete; true only when the user confirms.
    public static async Task<bool> ConfirmDeleteAsync(
        this IDialogService dialogs, IStringLocalizer<SharedResource> l, string titleKey, string messageKey) =>
        await dialogs.ShowMessageBoxAsync(l[titleKey], l[messageKey].Value, yesText: l["Common_Delete"], cancelText: l["Common_Cancel"]) == true;
}
