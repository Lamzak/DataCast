using DataCast.Application.Features.Members;
using DataCast.Application.Features.Members.Commands.CreateInvitation;
using DataCast.Application.Features.Members.Commands.RemoveMember;
using DataCast.Application.Features.Members.Commands.RevokeInvitation;
using DataCast.Application.Features.Members.Queries.GetMembers;
using DataCast.Web.Common;
using DataCast.Web.Components.Account;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using MudBlazor;

namespace DataCast.Web.Components.Pages;

// The company's accounts. Owners invite colleagues (the link is emailed and also shown once) and remove members.
public partial class Members
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IDialogService Dialogs { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private MembersDto? _members;
    private string? _email;
    private string? _invitedEmail;
    private string? _link;
    private bool _emailSent;
    private bool _busy;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        var result = await Sender.Send(new GetMembersQuery());
        if (ResultHandler.Handle(result))
            _members = result.Value;
    }

    private async Task InviteAsync()
    {
        _busy = true;
        try
        {
            var email = _email?.Trim() ?? string.Empty;
            var result = await Sender.Send(new CreateInvitationCommand(email, SupportedCultures.Current));
            if (!ResultHandler.Handle(result))
                return;

            // The token is only in this link; the database keeps its hash.
            _link = Navigation.ToAbsoluteUri($"{AccountRoutes.Join.TrimStart('/')}/{result.Value.Token}").ToString();
            _emailSent = result.Value.EmailSent;
            _invitedEmail = email;
            _email = null;
            await LoadAsync();
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task CopyLinkAsync()
    {
        try
        {
            await Js.InvokeVoidAsync("navigator.clipboard.writeText", _link);
            Snackbar.Add(L["Members_LinkCopied"], Severity.Success);
        }
        catch (JSException)
        {
            // Some browsers block the clipboard; the link stays on screen to copy by hand.
            Snackbar.Add(L["Members_CopyFailed"], Severity.Warning);
        }
    }

    private async Task RemoveAsync(MemberDto member)
    {
        if (!await Dialogs.ConfirmDeleteAsync(L, "Members_RemoveTitle", "Members_RemoveMessage"))
            return;

        if (ResultHandler.Handle(await Sender.Send(new RemoveMemberCommand(member.UserId))))
            await LoadAsync();
    }

    private async Task RevokeAsync(InvitationDto invitation)
    {
        if (!await Dialogs.ConfirmDeleteAsync(L, "Members_RevokeTitle", "Members_RevokeMessage"))
            return;

        if (ResultHandler.Handle(await Sender.Send(new RevokeInvitationCommand(invitation.Id))))
            await LoadAsync();
    }
}
