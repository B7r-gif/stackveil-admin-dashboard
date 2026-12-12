using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackVeil.Application.Abstractions;
using StackVeil.Domain.Common;

namespace StackVeil.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = PermissionKeys.DashboardRead)]
public sealed class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetSummaryAsync(cancellationToken));
}
