using AuthServer.Identity.Application.Features.Auth.Commands.RevokeAll;
using AuthServer.Identity.Application.Features.Management.Users.Commands.AdminChangePassword;
using AuthServer.Identity.Application.Features.Management.Users.Commands.AssignRoles;
using AuthServer.Identity.Application.Features.Management.Users.Commands.CreateUserByAdmin;
using AuthServer.Identity.Application.Features.Management.Users.Commands.UpdateUser;
using AuthServer.Identity.Application.Features.Management.Users.Commands.UpdateUserStatus;
using AuthServer.Identity.Application.Features.Management.Users.Queries;
using AuthServer.Identity.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthServer.Identity.API.Controllers;

[Authorize(Roles = RoleNames.SuperAdmin)]
[Route("api/[controller]")]
[ApiController]
public sealed class UserManagementController(IMediator mediator) : ControllerBase
{
    [HttpGet("all-users")]
    public async Task<IActionResult> GetAll()
    {
        var response = await mediator.Send(new GetUsersWithRolesQuery(), HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null)
    {
        var response = await mediator.Send(new GetUsersPagedQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            Status = status
        }, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPost("create-user")]
    public async Task<IActionResult> CreateUser(CreateUserByAdminCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPut("update-user")]
    public async Task<IActionResult> UpdateUser(UpdateUserCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(AdminChangePasswordCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPost("assign-roles")]
    public async Task<IActionResult> AssignRoles(AssignRolesCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPost("update-status")]
    public async Task<IActionResult> UpdateStatus(UpdateUserStatusCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPost("revoke-all")]
    public async Task<IActionResult> RevokeAll([FromBody] RevokeAllTokensCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }
}
