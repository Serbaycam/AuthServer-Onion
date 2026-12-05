using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Constants;
using AuthServer.Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.CreateUserByAdmin;

public sealed class CreateUserByAdminHandler(
    UserManager<AppUser> userManager,
    RoleManager<AppRole> roleManager,
    IAuditService auditService,
    ICurrentUserService currentUserService)
    : IRequestHandler<CreateUserByAdminCommand, ServiceResponse<Guid>>
{
    public async Task<ServiceResponse<Guid>> Handle(CreateUserByAdminCommand request, CancellationToken cancellationToken)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var email = request.Email.Trim();

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            return new ServiceResponse<Guid>("Ad ve soyad alanları boş olamaz.");

        var requestedRoles = request.Roles?
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];
        if (requestedRoles.Count == 0)
            requestedRoles.Add(RoleNames.Basic);

        // Single batched role lookup instead of N+1 RoleExistsAsync calls.
        var normalizedRequested = requestedRoles
            .Select(r => roleManager.NormalizeKey(r))
            .ToList();
        var existingRoles = await roleManager.Roles
            .AsNoTracking()
            .Where(r => r.NormalizedName != null && normalizedRequested.Contains(r.NormalizedName))
            .Select(r => new { r.NormalizedName, r.Name })
            .ToListAsync(cancellationToken);

        var canonicalRoles = new List<string>(requestedRoles.Count);
        foreach (var roleName in requestedRoles)
        {
            var normalized = roleManager.NormalizeKey(roleName);
            var matched = existingRoles.FirstOrDefault(r => r.NormalizedName == normalized);
            if (matched?.Name == null)
                return new ServiceResponse<Guid>("Rol bulunamadı.");
            canonicalRoles.Add(matched.Name);
        }

        var userExists = await userManager.FindByEmailAsync(email);
        if (userExists != null)
            return new ServiceResponse<Guid>("Bu email adresi zaten kullanımda.");

        var user = new AppUser
        {
            Email = email,
            UserName = email,
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return ServiceResponse<Guid>.Fail("Kullanıcı oluşturulamadı.", result.Errors.Select(e => e.Description).ToList());

        var roleResult = await userManager.AddToRolesAsync(user, canonicalRoles);
        if (!roleResult.Succeeded)
            return ServiceResponse<Guid>.Fail("Roller atanamadı.", roleResult.Errors.Select(e => e.Description).ToList());

        await auditService.LogAsync(
            currentUserService.UserId ?? "System",
            "CreateUserByAdmin",
            "AppUser",
            user.Id.ToString(),
            new
            {
                before = (object?)null,
                after = new
                {
                    firstName = user.FirstName,
                    lastName = user.LastName,
                    email = user.Email,
                    isActive = user.IsActive,
                    roles = canonicalRoles.OrderBy(role => role, StringComparer.Ordinal).ToArray()
                }
            },
            currentUserService.IpAddress ?? "Unknown",
            cancellationToken);

        return new ServiceResponse<Guid>(user.Id, "Kullanıcı başarıyla oluşturuldu.");
    }
}
