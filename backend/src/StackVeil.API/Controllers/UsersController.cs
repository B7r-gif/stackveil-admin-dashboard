using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackVeil.Application.Abstractions;
using StackVeil.Application.DTOs;
using StackVeil.Domain.Common;

namespace StackVeil.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(IUserAdministrationService userService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionKeys.UsersRead)]
    public async Task<IActionResult> Users(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        Ok(await userService.GetUsersAsync(new PageRequest(page, pageSize), cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionKeys.UsersRead)]
    public async Task<IActionResult> GetUser(Guid id, CancellationToken cancellationToken) =>
        Ok(await userService.GetUserAsync(id, cancellationToken));

    [HttpGet("roles")]
    [Authorize(Policy = PermissionKeys.UsersRead)]
    public async Task<IActionResult> Roles(CancellationToken cancellationToken) =>
        Ok(await userService.GetRolesAsync(cancellationToken));

    [HttpPost]
    [Authorize(Policy = PermissionKeys.UsersManage)]
    public async Task<IActionResult> CreateUser(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorId))
        {
            return Unauthorized();
        }

        var user = await userService.CreateUserAsync(request, actorId, cancellationToken);
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
    }

    [HttpPut("{id:guid}/roles")]
    [Authorize(Policy = PermissionKeys.UsersManage)]
    public async Task<IActionResult> UpdateRoles(
        Guid id,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await userService.UpdateUserRolesAsync(id, request, actorId, cancellationToken));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PermissionKeys.UsersManage)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await userService.UpdateUserStatusAsync(id, request, actorId, cancellationToken));
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
