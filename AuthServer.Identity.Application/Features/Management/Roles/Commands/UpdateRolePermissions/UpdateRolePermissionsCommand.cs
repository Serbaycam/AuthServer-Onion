using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Roles.Commands.UpdateRolePermissions;

public class UpdateRolePermissionsCommand : IRequest<ServiceResponse<bool>>, IManagementCommand
{
    [Required]
    [StringLength(256)]
    public string RoleId { get; set; } = string.Empty;

    public List<string> Permissions { get; set; } = [];
}
