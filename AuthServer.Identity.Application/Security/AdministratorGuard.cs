using AuthServer.Identity.Domain.Constants;
using AuthServer.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Security;

public static class AdministratorGuard
{
    public static async Task<bool> IsLastActiveAdministratorAsync(UserManager<AppUser> users, AppUser user)
    {
        if (!user.IsActive || !await users.IsInRoleAsync(user, RoleNames.SuperAdmin)) return false;
        return !(await users.GetUsersInRoleAsync(RoleNames.SuperAdmin)).Any(u => u.Id != user.Id && u.IsActive);
    }
}
