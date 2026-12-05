using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Security;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Constants;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.AssignRoles;

public sealed class AssignRolesHandler(
    UserManager<AppUser> userManager,
    RoleManager<AppRole> roleManager,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<AssignRolesCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(AssignRolesCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null) return new ServiceResponse<bool>("Kullanıcı bulunamadı.");

        var requestedRoles = request.Roles?
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];
        if (requestedRoles.Count == 0)
            requestedRoles.Add(RoleNames.Basic);

        // Single batched lookup for all requested roles.
        var normalizedRequested = requestedRoles
            .Select(r => roleManager.NormalizeKey(r))
            .ToList();
        var existingRoles = await roleManager.Roles
            .AsNoTracking()
            .Where(r => r.NormalizedName != null && normalizedRequested.Contains(r.NormalizedName))
            .Select(r => new { r.NormalizedName, r.Name })
            .ToListAsync(cancellationToken);

        var canonicalRoles = new List<string>(requestedRoles.Count);
        foreach (var roleName in requestedRoles)
        {
            var normalized = roleManager.NormalizeKey(roleName);
            var matched = existingRoles.FirstOrDefault(r => r.NormalizedName == normalized);
            if (matched?.Name == null)
                return new ServiceResponse<bool>($"'{roleName}' isimli rol sistemde bulunamadı.");
            canonicalRoles.Add(matched.Name);
        }

        if (!canonicalRoles.Contains(RoleNames.SuperAdmin, StringComparer.OrdinalIgnoreCase) &&
            await AdministratorGuard.IsLastActiveAdministratorAsync(userManager, user))
            return new ServiceResponse<bool>("Son aktif yöneticinin rolü kaldırılamaz.");

        var currentRoles = await userManager.GetRolesAsync(user);

        var rolesToRemove = currentRoles.Except(canonicalRoles, StringComparer.OrdinalIgnoreCase).ToList();
        var rolesToAdd = canonicalRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToList();

        if (rolesToRemove.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
                return ServiceResponse<bool>.Fail("Mevcut roller silinirken hata oluştu.", removeResult.Errors.Select(e => e.Description).ToList());
        }

        if (rolesToAdd.Count > 0)
        {
            var addResult = await userManager.AddToRolesAsync(user, rolesToAdd);
            if (!addResult.Succeeded)
                return ServiceResponse<bool>.Fail("Yeni roller atanırken hata oluştu.", addResult.Errors.Select(e => e.Description).ToList());
        }

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "AssignRolesCommand",
            "AppUser",
            user.Id.ToString(),
            new
            {
                before = new { roles = currentRoles.OrderBy(role => role, StringComparer.Ordinal).ToArray() },
                after = new { roles = canonicalRoles.OrderBy(role => role, StringComparer.Ordinal).ToArray() }
            },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);

        return new ServiceResponse<bool>(true, "Roller başarıyla güncellendi.");
    }
}
