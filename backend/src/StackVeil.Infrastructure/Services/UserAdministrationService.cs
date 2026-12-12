using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StackVeil.Application.Abstractions;
using StackVeil.Application.Common;
using StackVeil.Application.DTOs;
using StackVeil.Domain.Common;
using StackVeil.Domain.Entities;

namespace StackVeil.Infrastructure.Services;

public sealed class UserAdministrationService(
    IStackVeilDbContext database,
    IPasswordHasher<User> passwordHasher) : IUserAdministrationService
{
    public async Task<PageResult<ManagedUserDto>> GetUsersAsync(
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var usersQuery = database.Users.AsNoTracking().Include(user => user.Roles).ThenInclude(userRole => userRole.Role);
        var totalCount = await usersQuery.CountAsync(cancellationToken);
        var users = await usersQuery
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.EmailNormalized)
            .Skip((page.NormalizedPage - 1) * page.NormalizedPageSize)
            .Take(page.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PageResult<ManagedUserDto>(
            users.Select(ToDto).ToArray(),
            page.NormalizedPage,
            page.NormalizedPageSize,
            totalCount);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken) =>
        await database.Roles.AsNoTracking()
            .OrderBy(role => role.DisplayName)
            .Select(role => new RoleDto(role.RoleKey, role.DisplayName))
            .ToListAsync(cancellationToken);

    public async Task<ManagedUserDto> GetUserAsync(Guid userId, CancellationToken cancellationToken) =>
        ToDto(await LoadUserAsync(userId, cancellationToken)
            ?? throw new ResourceNotFoundException("User", userId));

    public async Task<ManagedUserDto> CreateUserAsync(
        CreateUserRequest request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();
        if (await database.Users.AnyAsync(user => user.EmailNormalized == normalizedEmail, cancellationToken))
        {
            throw new ConflictException("A user with this email address already exists.");
        }

        var roles = await ResolveRolesAsync(request.RoleKeys, cancellationToken);
        var user = new User
        {
            Email = email,
            EmailNormalized = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            IsActive = true
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        user.Roles = roles.Select(role => new UserRole
        {
            User = user,
            RoleId = role.Id,
            GrantedByUserId = actorId
        }).ToList();

        database.Users.Add(user);
        AddAuditRecord(actorId, "user.created", "user", user.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetUserAsync(user.Id, cancellationToken);
    }

    public async Task<ManagedUserDto> UpdateUserRolesAsync(
        Guid userId,
        UpdateUserRolesRequest request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var user = await LoadUserAsync(userId, cancellationToken)
            ?? throw new ResourceNotFoundException("User", userId);
        var roles = await ResolveRolesAsync(request.RoleKeys, cancellationToken);
        var becomesAdmin = roles.Any(role => role.RoleKey == RoleKeys.Admin);
        await EnsureNotLastActiveAdminAsync(user, becomesAdmin, cancellationToken);

        user.Roles.Clear();
        foreach (var role in roles)
        {
            user.Roles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = role.Id,
                GrantedByUserId = actorId
            });
        }

        AddAuditRecord(actorId, "user.roles_changed", "user", user.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetUserAsync(user.Id, cancellationToken);
    }

    public async Task<ManagedUserDto> UpdateUserStatusAsync(
        Guid userId,
        UpdateUserStatusRequest request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var user = await LoadUserAsync(userId, cancellationToken)
            ?? throw new ResourceNotFoundException("User", userId);
        if (!request.IsActive && actorId == userId)
        {
            throw new ConflictException("You cannot deactivate your own account.");
        }

        if (user.IsActive == request.IsActive)
        {
            return ToDto(user);
        }

        if (!request.IsActive)
        {
            await EnsureNotLastActiveAdminAsync(
                user,
                becomesAdmin: false,
                cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var activeTokens = await database.RefreshTokens
                .Where(token => token.UserId == user.Id && token.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
            }
        }

        user.IsActive = request.IsActive;
        AddAuditRecord(actorId, request.IsActive ? "user.activated" : "user.deactivated", "user", user.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetUserAsync(user.Id, cancellationToken);
    }

    private async Task<User?> LoadUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await database.Users
            .Include(user => user.Roles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

    private async Task<List<Role>> ResolveRolesAsync(
        IReadOnlyList<string> requestedRoleKeys,
        CancellationToken cancellationToken)
    {
        var roleKeys = requestedRoleKeys
            .Select(roleKey => roleKey.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var roles = await database.Roles
            .Where(role => roleKeys.Contains(role.RoleKey))
            .ToListAsync(cancellationToken);
        if (roles.Count != roleKeys.Length)
        {
            throw new ConflictException("One or more requested roles are not defined.");
        }

        return roles;
    }

    private async Task EnsureNotLastActiveAdminAsync(
        User user,
        bool becomesAdmin,
        CancellationToken cancellationToken)
    {
        var currentlyAdmin = user.Roles.Any(userRole => userRole.Role.RoleKey == RoleKeys.Admin);
        if (user.IsActive && currentlyAdmin && !becomesAdmin)
        {
            var activeAdminCount = await database.Users.CountAsync(
                candidate => candidate.IsActive &&
                             candidate.Roles.Any(userRole => userRole.Role.RoleKey == RoleKeys.Admin),
                cancellationToken);
            if (activeAdminCount <= 1)
            {
                throw new ConflictException("The last active administrator cannot be removed or deactivated.");
            }
        }
    }

    private static ManagedUserDto ToDto(User user) =>
        new(
            user.Id,
            user.Email,
            user.DisplayName,
            user.IsActive,
            user.Roles.Select(userRole => userRole.Role.RoleKey)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(role => role, StringComparer.Ordinal)
                .ToArray(),
            user.CreatedAt);

    private void AddAuditRecord(Guid actorId, string action, string entityType, Guid entityId) =>
        database.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId
        });
}
