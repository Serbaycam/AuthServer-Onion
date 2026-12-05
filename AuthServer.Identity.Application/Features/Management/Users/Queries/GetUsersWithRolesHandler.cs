using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Users.Queries;

public sealed class GetUsersWithRolesHandler(IApplicationDbContext context)
    : IRequestHandler<GetUsersWithRolesQuery, ServiceResponse<List<UserWithRolesDto>>>
{
    public async Task<ServiceResponse<List<UserWithRolesDto>>> Handle(GetUsersWithRolesQuery request, CancellationToken cancellationToken)
    {
        var users = await context.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Select(u => new
            {
                u.Id,
                u.FirstName,
                u.LastName,
                Email = u.Email ?? string.Empty,
                u.IsActive
            })
            .ToListAsync(cancellationToken);

        var rolesByUser = await LoadRolesByUserAsync(context, users.Select(u => u.Id).ToList(), cancellationToken);

        var result = users.Select(user => new UserWithRolesDto
        {
            Id = user.Id,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            Roles = rolesByUser.TryGetValue(user.Id, out var roles) ? roles : []
        }).ToList();

        return new ServiceResponse<List<UserWithRolesDto>>(result, "Kullanıcı listesi başarıyla getirildi.");
    }

    internal static async Task<Dictionary<Guid, List<string>>> LoadRolesByUserAsync(
        IApplicationDbContext context, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
            return new Dictionary<Guid, List<string>>();

        var pairs = await (
            from ur in context.UserRoles.AsNoTracking()
            join r in context.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId) && r.Name != null
            select new { ur.UserId, RoleName = r.Name! }
        ).ToListAsync(cancellationToken);

        return pairs
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.RoleName).OrderBy(name => name, StringComparer.Ordinal).ToList());
    }
}
