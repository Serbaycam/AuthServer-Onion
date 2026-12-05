using AuthServer.Identity.Application.Features.Management.Dashboard.Queries;
using AuthServer.Identity.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthServer.Identity.API.Controllers;

[Authorize(Roles = RoleNames.SuperAdmin)]
[Route("api/[controller]")]
[ApiController]
public sealed class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var response = await mediator.Send(new GetDashboardStatsQuery(), HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }
}
