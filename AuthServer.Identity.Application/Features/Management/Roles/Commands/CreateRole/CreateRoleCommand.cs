using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Roles.Commands.CreateRole;

public class CreateRoleCommand : IRequest<ServiceResponse<string>>, IManagementCommand
{
    [Required]
    [StringLength(256)]
    public string RoleName { get; set; } = string.Empty;
}
