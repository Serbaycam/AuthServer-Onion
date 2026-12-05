using System.Security.Claims;
using AuthServer.Identity.Application.Features.Management.Sessions.Commands.KillSession;
using AuthServer.Identity.Application.Features.Management.Sessions.Queries.GetActiveSessions;
using AuthServer.Identity.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthServer.Identity.API.Controllers;

[Authorize(Roles = RoleNames.SuperAdmin)]
[Route("api/[controller]")]
[ApiController]
public sealed class SessionManagementController(IMediator mediator) : ControllerBase
{
    [HttpGet("active-sessions")]
    public async Task<IActionResult> GetActiveSessions()
    {
        var query = new GetActiveSessionsQuery { CurrentSessionId = CurrentSessionId() };
        var response = await mediator.Send(query, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> GetActiveSessionsPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        var query = new GetActiveSessionsPagedQuery
        {
            CurrentSessionId = CurrentSessionId(),
            Page = page,
            PageSize = pageSize,
            Search = search
        };
        var response = await mediator.Send(query, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    [HttpPost("kill-session")]
    public async Task<IActionResult> KillSession(KillSessionCommand command)
    {
        var response = await mediator.Send(command, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }

    private Guid? CurrentSessionId() =>
        Guid.TryParse(User.FindFirstValue("sid"), out var id) ? id : null;
}
