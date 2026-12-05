using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Validation;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Auth.Commands.RevokeAll;

public class RevokeAllTokensCommand : IRequest<ServiceResponse<bool>>, IManagementCommand
{
    [NotEmptyGuid]
    public Guid UserId { get; set; }
}
