using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Domain.Entities;

namespace AuthServer.Identity.Application.Interfaces;

public interface ITokenService
{
    Task<TokenDto> CreateTokenAsync(AppUser user, IList<string> roles, Guid sessionId, DateTime? absoluteExpiration = null);
    DateTime GetAbsoluteSessionExpiration(DateTime createdAt);
    string GenerateRefreshToken();
}
