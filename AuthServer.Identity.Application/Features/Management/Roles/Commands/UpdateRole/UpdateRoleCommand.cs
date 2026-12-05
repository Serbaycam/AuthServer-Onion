using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Roles.Commands.UpdateRole;

public class UpdateRoleCommand : IRequest<ServiceResponse<bool>>, IManagementCommand
{
    [Required]
    [StringLength(256)]
    public string RoleId { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string NewRoleName { get; set; } = string.Empty;
}
