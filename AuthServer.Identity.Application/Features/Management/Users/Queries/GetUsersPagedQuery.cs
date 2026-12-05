using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Users.Queries;

public sealed class GetUsersPagedQuery : IRequest<ServiceResponse<PagedResponse<UserWithRolesDto>>>
{
    public int Page { get; set; } = PaginationDefaults.DefaultPage;
    public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;
    public string? Search { get; set; }
    public string? Status { get; set; }
}
