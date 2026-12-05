using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Features.Management.Roles.Commands.CreateRole;

public sealed class CreateRoleHandler(
    RoleManager<AppRole> roleManager,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<CreateRoleCommand, ServiceResponse<string>>
{
    public async Task<ServiceResponse<string>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var roleName = request.RoleName.Trim();
        if (string.IsNullOrWhiteSpace(roleName))
            return new ServiceResponse<string>("Rol adı boş olamaz.");

        if (await roleManager.RoleExistsAsync(roleName))
            return new ServiceResponse<string>("Bu rol zaten mevcut.");

        var role = new AppRole { Name = roleName };
        var result = await roleManager.CreateAsync(role);
        if (!result.Succeeded)
            return ServiceResponse<string>.Fail("Rol oluşturulamadı.", result.Errors.Select(e => e.Description).ToList());

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "CreateRoleCommand",
            "AppRole",
            role.Id.ToString(),
            new { before = (object?)null, after = new { name = role.Name } },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);

        return new ServiceResponse<string>(roleName, "Rol başarıyla oluşturuldu.");
    }
}
