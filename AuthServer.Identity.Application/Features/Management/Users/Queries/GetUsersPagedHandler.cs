using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Users.Queries;

public sealed class GetUsersPagedHandler(IApplicationDbContext context)
    : IRequestHandler<GetUsersPagedQuery, ServiceResponse<PagedResponse<UserWithRolesDto>>>
{
    public async Task<ServiceResponse<PagedResponse<UserWithRolesDto>>> Handle(
        GetUsersPagedQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = PaginationDefaults.Normalize(request.Page, request.PageSize);

        var query = context.Users.AsNoTracking();

        if (string.Equals(request.Status, "active", StringComparison.OrdinalIgnoreCase))
            query = query.Where(u => u.IsActive);
        else if (string.Equals(request.Status, "passive", StringComparison.OrdinalIgnoreCase))
            query = query.Where(u => !u.IsActive);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term) ||
                context.UserRoles.Any(ur => ur.UserId == u.Id &&
                    context.Roles.Any(r => r.Id == ur.RoleId && r.Name != null && r.Name.ToLower().Contains(term))));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var users = await query
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                u.FirstName,
                u.LastName,
                Email = u.Email ?? string.Empty,
                u.IsActive
            })
            .ToListAsync(cancellationToken);

        var rolesByUser = await GetUsersWithRolesHandler.LoadRolesByUserAsync(
            context, users.Select(u => u.Id).ToList(), cancellationToken);

        var items = users.Select(user => new UserWithRolesDto
        {
            Id = user.Id,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            Roles = rolesByUser.TryGetValue(user.Id, out var roles) ? roles : []
        }).ToList();

        return new ServiceResponse<PagedResponse<UserWithRolesDto>>(new PagedResponse<UserWithRolesDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        }, "Kullanıcı listesi başarıyla getirildi.");
    }
}
