using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Constants;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Features.Management.Roles.Commands.UpdateRole;

public sealed class UpdateRoleHandler(
    RoleManager<AppRole> roleManager,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdateRoleCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var newRoleName = request.NewRoleName.Trim();
        if (string.IsNullOrWhiteSpace(newRoleName))
            return new ServiceResponse<bool>("Rol adı boş olamaz.");

        var role = await roleManager.FindByIdAsync(request.RoleId.Trim());
        if (role == null) return new ServiceResponse<bool>("Rol bulunamadı.");

        if (role.Name != null && RoleNames.ProtectedSystemRoles.Contains(role.Name))
            return new ServiceResponse<bool>("Sistem rolünün adı değiştirilemez.");

        var before = new { name = role.Name };
        role.Name = newRoleName;
        var result = await roleManager.UpdateAsync(role);
        if (!result.Succeeded)
            return ServiceResponse<bool>.Fail("Rol güncellenemedi.", result.Errors.Select(e => e.Description).ToList());

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "UpdateRoleCommand",
            "AppRole",
            role.Id.ToString(),
            new { before, after = new { name = role.Name } },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);

        return new ServiceResponse<bool>(true, "Rol güncellendi.");
    }
}
