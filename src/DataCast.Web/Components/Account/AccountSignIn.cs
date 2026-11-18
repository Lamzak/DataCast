using DataCast.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace DataCast.Web.Components.Account;

// Signs in an account that was just created by sign-up or by accepting an invitation.
public sealed class AccountSignIn(UserManager<AppUser> users, SignInManager<AppUser> signIn)
{
    public async Task SignInAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId)
            ?? throw new InvalidOperationException($"The new account {userId} was not found.");
        await signIn.SignInAsync(user, isPersistent: false);
    }
}
