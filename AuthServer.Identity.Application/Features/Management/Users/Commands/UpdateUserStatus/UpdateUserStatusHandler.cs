using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Security;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.UpdateUserStatus;

public sealed class UpdateUserStatusHandler(
    UserManager<AppUser> userManager,
    IUserSessionState sessionState,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdateUserStatusCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(UpdateUserStatusCommand request, CancellationToken cancellationToken)
    {
        await using var session = await sessionState.LockAsync([request.UserId], cancellationToken);
        var user = session.FindUser(request.UserId);
        if (user == null) return new ServiceResponse<bool>("Kullanıcı bulunamadı.");

        if (!request.IsActive && await AdministratorGuard.IsLastActiveAdministratorAsync(userManager, user))
            return new ServiceResponse<bool>("Son aktif yönetici pasifleştirilemez.");

        var before = new { isActive = user.IsActive };
        user.IsActive = request.IsActive;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return ServiceResponse<bool>.Fail("Güncelleme sırasında hata oluştu.", result.Errors.Select(e => e.Description).ToList());

        IReadOnlyList<Guid> revoked = [];
        if (!request.IsActive)
            revoked = await sessionState.RevokeAllAsync(
                user, "User deactivated by admin", currentUserService.IpAddress, cancellationToken);

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "UpdateUserStatusCommand",
            "AppUser",
            user.Id.ToString(),
            new { before, after = new { isActive = user.IsActive }, revokedSessionIds = revoked },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);
        await session.CommitAsync(cancellationToken);

        return new ServiceResponse<bool>(true, $"Kullanıcı durumu {(request.IsActive ? "Aktif" : "Pasif")} olarak güncellendi.");
    }
}
