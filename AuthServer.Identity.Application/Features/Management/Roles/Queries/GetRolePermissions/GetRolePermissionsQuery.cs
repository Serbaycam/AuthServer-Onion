using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Roles.Queries.GetRolePermissions;

public class GetRolePermissionsQuery : IRequest<ServiceResponse<List<PermissionDto>>>
{
    [Required]
    [StringLength(256)]
    public string RoleId { get; set; } = string.Empty;
}
