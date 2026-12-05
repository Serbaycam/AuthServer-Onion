using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Security;
using AuthServer.Identity.Application.Wrappers;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Sessions.Commands.KillSession;

public sealed class KillSessionHandler(
    IApplicationDbContext context,
    IAuditService auditService,
    ICurrentUserService currentUserService,
    IUserSessionState sessionState)
    : IRequestHandler<KillSessionCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(KillSessionCommand request, CancellationToken cancellationToken)
    {
        var ownerId = await context.RefreshTokens.AsNoTracking()
            .Where(token => token.Id == request.TokenId)
            .Select(token => (Guid?)token.UserId)
            .SingleOrDefaultAsync(cancellationToken);
        if (ownerId == null) return new ServiceResponse<bool>("Oturum bulunamadı.");

        await using var session = await sessionState.LockAsync([ownerId.Value], cancellationToken);
        var token = await context.RefreshTokens.FirstOrDefaultAsync(x => x.Id == request.TokenId, cancellationToken);
        if (token == null) return new ServiceResponse<bool>("Oturum bulunamadı.");

        var revoked = await RefreshTokenRevocation.RevokeChainAsync(
            context, token, "Terminated by Administrator (Kill Session)", currentUserService.IpAddress, cancellationToken);

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "KillSession",
            "RefreshToken",
            token.Id.ToString(),
            new { targetUserId = token.UserId, requestedSessionId = token.Id, revokedSessionIds = revoked },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);
        await session.CommitAsync(cancellationToken);

        return new ServiceResponse<bool>(true, revoked.Count == 0
            ? "Bu oturum zaten sonlandırılmış."
            : "Oturum başarıyla sonlandırıldı.");
    }
}
