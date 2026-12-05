using System.Security.Claims;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Constants;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Features.Management.Roles.Commands.UpdateRolePermissions;

public sealed class UpdateRolePermissionsHandler(
    RoleManager<AppRole> roleManager,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdateRolePermissionsCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(request.RoleId.Trim());
        if (role == null) return new ServiceResponse<bool>("Rol bulunamadı.");

        if (request.Permissions == null || request.Permissions.Any(p => !Permissions.AllSet.Contains(p)))
            return new ServiceResponse<bool>("Geçersiz yetki listesi.");

        var desiredPermissions = request.Permissions
            .Distinct(StringComparer.Ordinal)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();
        var desiredSet = desiredPermissions.ToHashSet(StringComparer.Ordinal);

        var existingClaims = await roleManager.GetClaimsAsync(role);
        var existingPermissionClaims = existingClaims
            .Where(c => string.Equals(c.Type, "permission", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var before = new
        {
            permissions = existingPermissionClaims
                .Select(c => c.Value)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToArray()
        };

        // Remove only claims no longer desired (and any duplicate/non-canonical case claims).
        var keptPermissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var claim in existingPermissionClaims)
        {
            if (claim.Type == "permission" && desiredSet.Contains(claim.Value) && keptPermissions.Add(claim.Value))
                continue;

            var removeResult = await roleManager.RemoveClaimAsync(role, claim);
            if (!removeResult.Succeeded)
                return ServiceResponse<bool>.Fail("Yetki kaldırılamadı.", removeResult.Errors.Select(e => e.Description).ToList());
        }

        // Add only newly granted permissions.
        foreach (var permission in desiredPermissions)
        {
            if (keptPermissions.Contains(permission))
                continue;

            var addResult = await roleManager.AddClaimAsync(role, new Claim("permission", permission));
            if (!addResult.Succeeded)
                return ServiceResponse<bool>.Fail("Yetki eklenemedi.", addResult.Errors.Select(e => e.Description).ToList());
        }

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "UpdateRolePermissions",
            "AppRole",
            role.Id.ToString(),
            new { before, after = new { permissions = desiredPermissions } },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);

        return new ServiceResponse<bool>(true, $"{role.Name} rolüne ait yetkiler başarıyla güncellendi.");
    }
}
