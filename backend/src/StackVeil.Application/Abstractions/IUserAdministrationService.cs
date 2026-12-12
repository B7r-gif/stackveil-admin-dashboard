using StackVeil.Application.DTOs;

namespace StackVeil.Application.Abstractions;

public interface IUserAdministrationService
{
    Task<PageResult<ManagedUserDto>> GetUsersAsync(PageRequest page, CancellationToken cancellationToken);
    Task<ManagedUserDto> GetUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken);
    Task<ManagedUserDto> CreateUserAsync(
        CreateUserRequest request,
        Guid actorId,
        CancellationToken cancellationToken);
    Task<ManagedUserDto> UpdateUserRolesAsync(
        Guid userId,
        UpdateUserRolesRequest request,
        Guid actorId,
        CancellationToken cancellationToken);
    Task<ManagedUserDto> UpdateUserStatusAsync(
        Guid userId,
        UpdateUserStatusRequest request,
        Guid actorId,
        CancellationToken cancellationToken);
}
