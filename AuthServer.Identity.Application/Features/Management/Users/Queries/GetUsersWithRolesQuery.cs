using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Users.Queries;

public class GetUsersWithRolesQuery : IRequest<ServiceResponse<List<UserWithRolesDto>>>
{
}
