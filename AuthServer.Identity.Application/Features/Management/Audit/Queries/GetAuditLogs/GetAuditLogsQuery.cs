using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Audit.Queries.GetAuditLogs;

public sealed class GetAuditLogsQuery : IRequest<ServiceResponse<PagedResponse<AuditLogEntryDto>>>
{
    public int Page { get; set; } = PaginationDefaults.DefaultPage;
    public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;
    public string? Search { get; set; }
    public string? Action { get; set; }
}
