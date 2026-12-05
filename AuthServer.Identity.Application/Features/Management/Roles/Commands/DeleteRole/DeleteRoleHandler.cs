using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Constants;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Roles.Commands.DeleteRole;

public sealed class DeleteRoleHandler(
    RoleManager<AppRole> roleManager,
    IApplicationDbContext context,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<DeleteRoleCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(request.RoleId.Trim());
        if (role == null) return new ServiceResponse<bool>("Rol bulunamadı.");

        if (role.Name != null && RoleNames.ProtectedSystemRoles.Contains(role.Name))
            return new ServiceResponse<bool>("Bu temel sistem rolü silinemez.");

        var hasAssignedUsers = await context.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.RoleId == role.Id, cancellationToken);
        if (hasAssignedUsers)
            return new ServiceResponse<bool>("Kullanıcılara atanmış bir rol silinemez. Önce kullanıcıların rolünü değiştirin.");

        var before = new { name = role.Name };
        var result = await roleManager.DeleteAsync(role);
        if (!result.Succeeded)
            return ServiceResponse<bool>.Fail("Silme işlemi başarısız.", result.Errors.Select(e => e.Description).ToList());

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "DeleteRoleCommand",
            "AppRole",
            role.Id.ToString(),
            new { before, after = (object?)null },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);

        return new ServiceResponse<bool>(true, "Rol silindi.");
    }
}
