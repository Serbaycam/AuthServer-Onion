using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.AdminChangePassword;

public sealed class AdminChangePasswordHandler(
    UserManager<AppUser> userManager,
    IAuditService auditService,
    ICurrentUserService currentUserService,
    IUserSessionState sessionState)
    : IRequestHandler<AdminChangePasswordCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(AdminChangePasswordCommand request, CancellationToken cancellationToken)
    {
        await using var session = await sessionState.LockAsync([request.UserId], cancellationToken);
        var user = session.FindUser(request.UserId);
        if (user == null) return new ServiceResponse<bool>("Kullanıcı bulunamadı.");

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!result.Succeeded)
            return ServiceResponse<bool>.Fail("Şifre değiştirilemedi.", result.Errors.Select(e => e.Description).ToList());

        // ResetPasswordAsync already rotated the stamp. Serialize revocation with session issuance.
        var revoked = await sessionState.RevokeAllAsync(
            user, "Password changed by Admin", currentUserService.IpAddress, cancellationToken, rotateSecurityStamp: false);

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "AdminChangePassword",
            "AppUser",
            user.Id.ToString(),
            new { passwordChanged = true, sessionsInvalidated = true, revokedSessionIds = revoked },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);
        await session.CommitAsync(cancellationToken);

        return new ServiceResponse<bool>(true, "Şifre başarıyla değiştirildi ve eski oturumlar kapatıldı.");
    }
}
