using AuthServer.Identity.Application.Features.Management.Roles.Commands.CreateRole;
using AuthServer.Identity.Application.Features.Management.Roles.Commands.DeleteRole;
using AuthServer.Identity.Application.Features.Management.Roles.Commands.UpdateRole;
using AuthServer.Identity.Application.Features.Management.Roles.Commands.UpdateRolePermissions;
using AuthServer.Identity.Application.Features.Management.Roles.Queries.GetRolePermissions;
using AuthServer.Identity.Application.Features.Management.Roles.Queries.GetRoles;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthServer.Identity.API.Controllers;

[Authorize(Roles = RoleNames.SuperAdmin)]
[Route("api/[controller]")]
[ApiController]
public sealed class RoleManagementController(IMediator mediator) : ControllerBase
{
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles()
    {
        var response = await mediator.Send(new GetRolesQuery(), HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPost("role")]
    public async Task<IActionResult> CreateRole(CreateRoleCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPut("role")]
    public async Task<IActionResult> UpdateRole(UpdateRoleCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpDelete("role/{id}")]
    public async Task<IActionResult> DeleteRole(string id)
    {
        var response = await mediator.Send(new DeleteRoleCommand { RoleId = id }, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpGet("permissions")]
    public IActionResult GetAllPermissions()
    {
        return Ok(new ServiceResponse<List<string>>(Permissions.All.ToList()));
    }

    [HttpPost("permissions")]
    public async Task<IActionResult> UpdatePermissions(UpdateRolePermissionsCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpGet("role-permissions/{id}")]
    public async Task<IActionResult> GetRolePermissions(string id)
    {
        var response = await mediator.Send(new GetRolePermissionsQuery { RoleId = id }, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }
}
