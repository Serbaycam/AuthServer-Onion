using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Roles.Queries.GetRoles;

public sealed class GetRolesHandler(RoleManager<AppRole> roleManager)
    : IRequestHandler<GetRolesQuery, ServiceResponse<List<RoleDto>>>
{
    public async Task<ServiceResponse<List<RoleDto>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var roles = await roleManager.Roles
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new RoleDto { Id = x.Id.ToString(), Name = x.Name ?? string.Empty })
            .ToListAsync(cancellationToken);

        return new ServiceResponse<List<RoleDto>>(roles);
    }
}
