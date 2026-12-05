using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.UpdateUser;

public sealed class UpdateUserHandler(
    UserManager<AppUser> userManager,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdateUserCommand, ServiceResponse<bool>>
{
    public async Task<ServiceResponse<bool>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var email = request.Email.Trim();

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            return new ServiceResponse<bool>("Ad ve soyad alanları boş olamaz.");

        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null) return new ServiceResponse<bool>("Kullanıcı bulunamadı.");

        var before = new { firstName = user.FirstName, lastName = user.LastName, email = user.Email };

        if (!string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            var emailOwner = await userManager.FindByEmailAsync(email);
            if (emailOwner != null && emailOwner.Id != user.Id)
                return new ServiceResponse<bool>($"'{email}' adresi başka bir kullanıcı tarafından kullanılıyor.");

            user.Email = email;
            user.UserName = email;
            user.EmailConfirmed = true;
        }

        user.FirstName = firstName;
        user.LastName = lastName;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return ServiceResponse<bool>.Fail("Güncelleme sırasında hata oluştu.", result.Errors.Select(e => e.Description).ToList());

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "UpdateUserInfo",
            "AppUser",
            user.Id.ToString(),
            new { before, after = new { firstName = user.FirstName, lastName = user.LastName, email = user.Email } },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);

        return new ServiceResponse<bool>(true, "Kullanıcı bilgileri güncellendi.");
    }
}
