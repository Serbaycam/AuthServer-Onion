using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Features.Management.Users.Commands.CreateUserByAdmin;

public class CreateUserByAdminCommand : IRequest<ServiceResponse<Guid>>, IManagementCommand
{
    [Required]
    [StringLength(256)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string Password { get; set; } = string.Empty;

    public List<string> Roles { get; set; } = [];
}
