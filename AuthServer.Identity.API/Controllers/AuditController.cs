using AuthServer.Identity.Application.Features.Management.Audit.Queries.GetAuditLogs;
using AuthServer.Identity.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthServer.Identity.API.Controllers;

[Authorize(Roles = RoleNames.SuperAdmin)]
[Route("api/[controller]")]
[ApiController]
public sealed class AuditController(IMediator mediator) : ControllerBase
{
    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery(Name = "action")] string? action = null)
    {
        var response = await mediator.Send(new GetAuditLogsQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            Action = action
        }, HttpContext.RequestAborted);
        return response.Succeeded ? Ok(response) : BadRequest(response);
    }
}
