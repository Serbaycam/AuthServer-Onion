using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Sessions.Queries.GetActiveSessions;

public sealed class GetActiveSessionsPagedHandler(IApplicationDbContext context)
    : IRequestHandler<GetActiveSessionsPagedQuery, ServiceResponse<PagedResponse<ActiveSessionDto>>>
{
    public async Task<ServiceResponse<PagedResponse<ActiveSessionDto>>> Handle(
        GetActiveSessionsPagedQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = PaginationDefaults.Normalize(request.Page, request.PageSize);
        var now = DateTime.UtcNow;

        var query = context.RefreshTokens
            .AsNoTracking()
            .Where(x => x.RevokedDate == null && x.Expires > now &&
                x.AbsoluteExpiresAt > now && x.SecurityStamp == x.User.SecurityStamp);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                (x.User.Email != null && x.User.Email.ToLower().Contains(term)) ||
                x.User.FirstName.ToLower().Contains(term) ||
                x.User.LastName.ToLower().Contains(term) ||
                x.CreatedByIp.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ActiveSessionDto
            {
                TokenId = x.Id,
                UserEmail = x.User.Email ?? string.Empty,
                FullName = (x.User.FirstName + " " + x.User.LastName).Trim(),
                IpAddress = x.CreatedByIp,
                CreatedDate = x.CreatedDate,
                ExpirationDate = x.Expires,
                IsCurrentSession = x.Id == request.CurrentSessionId
            })
            .ToListAsync(cancellationToken);

        return new ServiceResponse<PagedResponse<ActiveSessionDto>>(new PagedResponse<ActiveSessionDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        }, "Aktif oturumlar başarıyla listelendi.");
    }
}
