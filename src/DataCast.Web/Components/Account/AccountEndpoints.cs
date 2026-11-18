using DataCast.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DataCast.Web.Components.Account;

public static class AccountEndpoints
{
    // A form post (with antiforgery) from the user menu; signing out clears the cookie and closes the circuit.
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost(AccountRoutes.Logout, async ([FromForm] string? returnUrl, SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.LocalRedirect(AccountRoutes.Login);
        });

        return app;
    }
}
