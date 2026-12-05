using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Validation;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.UpdateUserStatus;

public class UpdateUserStatusCommand : IRequest<ServiceResponse<bool>>, IManagementCommand
{
    [NotEmptyGuid]
    public Guid UserId { get; set; }

    public bool IsActive { get; set; }
}
