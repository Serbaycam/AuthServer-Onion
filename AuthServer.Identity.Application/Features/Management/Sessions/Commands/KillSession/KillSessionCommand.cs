using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Validation;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Sessions.Commands.KillSession;

public class KillSessionCommand : IRequest<ServiceResponse<bool>>, IManagementCommand
{
    [NotEmptyGuid]
    public Guid TokenId { get; set; }
}
