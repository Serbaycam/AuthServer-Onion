using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Features.Management.Roles.Queries.GetRolePermissions;

public sealed class GetRolePermissionsHandler(RoleManager<AppRole> roleManager)
    : IRequestHandler<GetRolePermissionsQuery, ServiceResponse<List<PermissionDto>>>
{
    public async Task<ServiceResponse<List<PermissionDto>>> Handle(
        GetRolePermissionsQuery request,
        CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(request.RoleId.Trim());
        if (role is null)
            return new ServiceResponse<List<PermissionDto>>("Rol bulunamadı.");

        var claims = await roleManager.GetClaimsAsync(role);

        var permissions = claims
            .Where(c => string.Equals(c.Type, "permission", StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Value)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(v => v, StringComparer.Ordinal)
            .Select(v => new PermissionDto { PermissionName = v })
            .ToList();

        return new ServiceResponse<List<PermissionDto>>(permissions);
    }
}
