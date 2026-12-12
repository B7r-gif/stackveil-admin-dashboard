namespace StackVeil.Application.DTOs;

public sealed record ManagedUserDto(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt);

public sealed record CreateUserRequest(
    string Email,
    string DisplayName,
    string Password,
    IReadOnlyList<string> RoleKeys);

public sealed record UpdateUserRolesRequest(IReadOnlyList<string> RoleKeys);

public sealed record UpdateUserStatusRequest(bool IsActive);

public sealed record RoleDto(string RoleKey, string DisplayName);
