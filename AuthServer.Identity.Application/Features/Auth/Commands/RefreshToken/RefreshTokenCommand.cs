using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Auth.Commands.RefreshToken;

public class RefreshTokenCommand : IRequest<ServiceResponse<TokenDto>>
{
    [Required]
    [StringLength(1024)]
    public string RefreshToken { get; set; } = string.Empty;
}
