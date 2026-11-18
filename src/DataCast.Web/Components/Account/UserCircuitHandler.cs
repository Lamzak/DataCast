using DataCast.Infrastructure.Identity;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace DataCast.Web.Components.Account;

// Hands the circuit's user to CurrentUser, since HttpContext is not reliable inside a circuit.
internal sealed class UserCircuitHandler(AuthenticationStateProvider authentication, CurrentUser currentUser)
    : CircuitHandler, IDisposable
{
    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        authentication.AuthenticationStateChanged += OnAuthenticationChanged;
        currentUser.SetUser((await authentication.GetAuthenticationStateAsync()).User);
    }

    public override async Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken) =>
        currentUser.SetUser((await authentication.GetAuthenticationStateAsync()).User);

    private void OnAuthenticationChanged(Task<AuthenticationState> state) => _ = UpdateAsync(state);

    private async Task UpdateAsync(Task<AuthenticationState> state) => currentUser.SetUser((await state).User);

    public void Dispose() => authentication.AuthenticationStateChanged -= OnAuthenticationChanged;
}
