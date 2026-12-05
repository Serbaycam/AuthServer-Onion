using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Audit.Queries.GetAuditLogs;

public sealed class GetAuditLogsHandler(IApplicationDbContext context)
    : IRequestHandler<GetAuditLogsQuery, ServiceResponse<PagedResponse<AuditLogEntryDto>>>
{
    public async Task<ServiceResponse<PagedResponse<AuditLogEntryDto>>> Handle(
        GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = PaginationDefaults.Normalize(request.Page, request.PageSize);

        var query = context.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            var actionFilter = request.Action.Trim();
            query = query.Where(log => log.Action == actionFilter);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            var matchingUserIds = await context.Users
                .AsNoTracking()
                .Where(u => (u.Email != null && u.Email.ToLower().Contains(term)) ||
                            u.FirstName.ToLower().Contains(term) ||
                            u.LastName.ToLower().Contains(term))
                .Select(u => u.Id.ToString())
                .ToListAsync(cancellationToken);

            query = query.Where(log =>
                log.Action.ToLower().Contains(term) ||
                log.EntityName.ToLower().Contains(term) ||
                log.EntityId.ToLower().Contains(term) ||
                log.IpAddress.ToLower().Contains(term) ||
                log.UserId.ToLower().Contains(term) ||
                matchingUserIds.Contains(log.UserId));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var logs = await query
            .OrderByDescending(log => log.CreatedDate)
            .ThenByDescending(log => log.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(log => new
            {
                log.Id,
                log.UserId,
                log.Action,
                log.EntityName,
                log.EntityId,
                log.IpAddress,
                log.CreatedDate,
                log.Details
            })
            .ToListAsync(cancellationToken);

        var userGuids = logs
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

        var items = logs.Select(log => new AuditLogEntryDto
        {
            Id = log.Id,
            UserId = log.UserId,
            UserEmail = userEmails.TryGetValue(log.UserId, out var email) && !string.IsNullOrEmpty(email) ? email : log.UserId,
            Action = log.Action,
            EntityName = log.EntityName,
            EntityId = log.EntityId,
            IpAddress = log.IpAddress,
            CreatedDate = log.CreatedDate,
            Details = log.Details
        }).ToList();

        return new ServiceResponse<PagedResponse<AuditLogEntryDto>>(new PagedResponse<AuditLogEntryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }
}
