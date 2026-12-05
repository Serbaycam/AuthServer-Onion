using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Auth.Commands.RevokeAll;

public sealed class RevokeAllTokensCommandHandler(
    ICurrentUserService currentUserService,
    IUserSessionState sessionState,
    IAuditService auditService) : IRequestHandler<RevokeAllTokensCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(RevokeAllTokensCommand request, CancellationToken cancellationToken)
    {
        await using var session = await sessionState.LockAsync([request.UserId], cancellationToken);
        var user = session.FindUser(request.UserId);
        IReadOnlyList<Guid> revoked = user == null
            ? []
            : await sessionState.RevokeAllAsync(user, "Admin force logout (Dashboard)", currentUserService.IpAddress, cancellationToken);
        // AuditService flushes staged RefreshToken revocations and the audit row together inside the Serializable transaction.
        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "RevokeAllTokensCommand",
            "AppUser",
            request.UserId.ToString(),
            new { userExists = user != null, revokedSessionIds = revoked, revokedSessionCount = revoked.Count },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);
        await session.CommitAsync(cancellationToken);
        return new ServiceResponse<bool>(true, revoked.Count == 0
            ? "Aktif oturum bulunmuyor."
            : $"{revoked.Count} adet oturum sonlandırıldı.");
    }
}
