using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Sessions.Queries.GetActiveSessions;

public sealed class GetActiveSessionsHandler(IApplicationDbContext context)
    : IRequestHandler<GetActiveSessionsQuery, ServiceResponse<List<ActiveSessionDto>>>
{
    public async Task<ServiceResponse<List<ActiveSessionDto>>> Handle(GetActiveSessionsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var activeSessions = await context.RefreshTokens
            .AsNoTracking()
            .Where(x => x.RevokedDate == null && x.Expires > now &&
                x.AbsoluteExpiresAt > now && x.SecurityStamp == x.User.SecurityStamp)
            .OrderByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.Id)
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

        return new ServiceResponse<List<ActiveSessionDto>>(activeSessions, "Aktif oturumlar başarıyla listelendi.");
    }
}
