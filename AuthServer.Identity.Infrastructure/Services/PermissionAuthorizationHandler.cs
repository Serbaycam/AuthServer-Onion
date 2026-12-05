using System.Security.Claims;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Infrastructure.Services;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

public sealed class PermissionAuthorizationHandler(IApplicationDbContext db)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true) return;
        var idText = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idText, out var userId)) return;

        var isAuthorized = await (
            from u in db.Users.AsNoTracking()
            join ur in db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
            join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where u.Id == userId && u.IsActive &&
                (r.Name == RoleNames.SuperAdmin ||
                 db.RoleClaims.AsNoTracking().Any(rc =>
                     rc.RoleId == r.Id &&
                     rc.ClaimType != null && rc.ClaimType.ToLower() == "permission" &&
                     rc.ClaimValue == requirement.Permission))
            select u.Id
        ).AnyAsync();

        if (isAuthorized)
            context.Succeed(requirement);
    }
}
