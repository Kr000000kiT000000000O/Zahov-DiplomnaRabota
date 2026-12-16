using System.Security.Claims;
using BikeStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BikeStore.Services;

public sealed class StoreClaimsFactory(UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (!identity.HasClaim(c => c.Type == identity.RoleClaimType))
            identity.AddClaim(new Claim(identity.RoleClaimType, "Client"));
        return identity;
    }
}
