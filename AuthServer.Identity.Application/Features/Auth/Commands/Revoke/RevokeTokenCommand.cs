using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Auth.Commands.Revoke;

public class RevokeTokenCommand : IRequest<ServiceResponse<bool>>
{
    [Required]
    [StringLength(1024)]
    public string Token { get; set; } = string.Empty;
}
