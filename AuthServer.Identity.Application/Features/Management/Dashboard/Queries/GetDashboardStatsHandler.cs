using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Dashboard.Queries;

public sealed class GetDashboardStatsHandler(IApplicationDbContext context)
    : IRequestHandler<GetDashboardStatsQuery, ServiceResponse<DashboardStatsDto>>
{
    public async Task<ServiceResponse<DashboardStatsDto>> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var userCounts = await context.Users
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Active = g.Count(u => u.IsActive)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var totalUsers = userCounts?.Total ?? 0;
        var activeUsers = userCounts?.Active ?? 0;

        var totalRoles = await context.Roles.AsNoTracking().CountAsync(cancellationToken);

        var activeSessions = await context.RefreshTokens
            .AsNoTracking()
            .CountAsync(x => x.RevokedDate == null && x.Expires > now &&
                x.AbsoluteExpiresAt > now && x.SecurityStamp == x.User.SecurityStamp, cancellationToken);

        var lastLogs = await context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.Id)
            .Take(10)
            .Select(x => new { x.UserId, x.Action, x.CreatedDate, x.IpAddress })
            .ToListAsync(cancellationToken);

        var userGuids = lastLogs
            .Select(x => Guid.TryParse(x.UserId, out var id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var userEmails = userGuids.Count == 0
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : await context.Users
                .AsNoTracking()
                .Where(u => userGuids.Contains(u.Id))
                .Select(u => new { u.Id, Email = u.Email ?? string.Empty })
                .ToDictionaryAsync(u => u.Id.ToString(), u => u.Email, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var logDtos = lastLogs.Select(x => new AuditLogDto
        {
            Action = x.Action,
            Date = x.CreatedDate,
            IpAddress = x.IpAddress,
            UserEmail = userEmails.TryGetValue(x.UserId, out var email) && !string.IsNullOrEmpty(email) ? email : x.UserId
        }).ToList();

        var stats = new DashboardStatsDto
        {
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            PassiveUsers = totalUsers - activeUsers,
            TotalRoles = totalRoles,
            TotalActiveSessions = activeSessions,
            LatestActivities = logDtos
        };

        return new ServiceResponse<DashboardStatsDto>(stats);
    }
}
