using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Validation;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.AdminChangePassword;

public class AdminChangePasswordCommand : IRequest<ServiceResponse<bool>>, IManagementCommand
{
    [NotEmptyGuid]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(256)]
    public string NewPassword { get; set; } = string.Empty;
}
