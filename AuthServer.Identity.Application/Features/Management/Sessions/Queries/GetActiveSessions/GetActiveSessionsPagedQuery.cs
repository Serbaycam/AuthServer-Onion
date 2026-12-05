using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Sessions.Queries.GetActiveSessions;

public sealed class GetActiveSessionsPagedQuery : IRequest<ServiceResponse<PagedResponse<ActiveSessionDto>>>
{
    public Guid? CurrentSessionId { get; set; }
    public int Page { get; set; } = PaginationDefaults.DefaultPage;
    public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;
    public string? Search { get; set; }
}
