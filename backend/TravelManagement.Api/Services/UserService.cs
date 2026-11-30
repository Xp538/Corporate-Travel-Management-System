using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IUserService
{
    Task<List<UserListItemDto>> GetUsersAsync(string? search, int? departmentId, string? role);
    Task<ServiceResult<UserListItemDto>> CreateUserAsync(string currentUserId, CreateAdminUserDto dto);
    Task<ServiceResult<UserListItemDto>> UpdateUserRoleAsync(string id, string currentUserId, UpdateUserRoleDto dto);
    Task<ServiceResult<UserListItemDto>> ToggleUserStatusAsync(string id, string currentUserId, ToggleUserStatusDto dto);
}

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IAuditService _auditService;

    public UserService(
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        IAuditService auditService)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _auditService = auditService;
    }

    public async Task<List<UserListItemDto>> GetUsersAsync(string? search, int? departmentId, string? role)
    {
        var users = await _userRepository.GetUsersQueryAsync(search, departmentId);
        var userRolesLookup = await _userRepository.GetUserRolesLookupAsync();

        var result = new List<UserListItemDto>();

        foreach (var user in users)
        {
            userRolesLookup.TryGetValue(user.Id, out var roles);
            roles ??= new List<string>();

            var primaryRole = roles.FirstOrDefault() ?? AppRoles.Employee;

            if (!string.IsNullOrWhiteSpace(role) && !roles.Contains(role, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            result.Add(new UserListItemDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                DepartmentId = user.DepartmentId,
                DepartmentName = user.Department?.Name ?? "Unassigned",
                Role = primaryRole,
                Roles = roles,
                IsActive = user.IsActive,
                CreatedAtUtc = user.CreatedAtUtc
            });
        }

        return result;
    }

    public async Task<ServiceResult<UserListItemDto>> CreateUserAsync(string currentUserId, CreateAdminUserDto dto)
    {
        if (!AppRoles.AllRoles.Contains(dto.Role, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<UserListItemDto>.BadRequest($"Invalid role '{dto.Role}'. Allowed roles: {string.Join(", ", AppRoles.AllRoles)}");
        }

        var department = await _departmentRepository.GetActiveByIdAsync(dto.DepartmentId);
        if (department == null)
        {
            return ServiceResult<UserListItemDto>.BadRequest("Selected department is invalid or inactive.");
        }

        var existingUser = await _userRepository.FindByEmailAsync(dto.Email);
        if (existingUser != null)
        {
            return ServiceResult<UserListItemDto>.BadRequest("A user with this email address already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName.Trim(),
            DepartmentId = department.Id,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await _userRepository.CreateUserAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors.Select(e => e.Description).ToList();
            return ServiceResult<UserListItemDto>.BadRequest("Failed to create user.", errors);
        }

        var normalizedRole = AppRoles.AllRoles.First(r => r.Equals(dto.Role, StringComparison.OrdinalIgnoreCase));
        await _userRepository.AddToRoleAsync(user, normalizedRole);

        await _auditService.LogAsync(
            currentUserId,
            "ADMIN_CREATE_USER",
            "ApplicationUser",
            user.Id,
            $"Admin created user '{user.Email}' ({user.FullName}) with role '{normalizedRole}' in department '{department.Name}'.");

        var responseDto = new UserListItemDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            DepartmentId = department.Id,
            DepartmentName = department.Name,
            Role = normalizedRole,
            Roles = new List<string> { normalizedRole },
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAtUtc
        };

        return ServiceResult<UserListItemDto>.Success(responseDto);
    }

    public async Task<ServiceResult<UserListItemDto>> UpdateUserRoleAsync(string id, string currentUserId, UpdateUserRoleDto dto)
    {
        if (!AppRoles.AllRoles.Contains(dto.Role, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<UserListItemDto>.BadRequest($"Invalid role '{dto.Role}'. Allowed roles: {string.Join(", ", AppRoles.AllRoles)}");
        }

        var user = await _userRepository.FindByIdWithDepartmentAsync(id);
        if (user == null)
        {
            return ServiceResult<UserListItemDto>.NotFound($"User with ID '{id}' was not found.");
        }

        if (currentUserId == id && !dto.Role.Equals(AppRoles.Admin, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<UserListItemDto>.BadRequest("You cannot remove the Admin role from your own account.");
        }

        if (dto.DepartmentId.HasValue && dto.DepartmentId.Value != user.DepartmentId)
        {
            var dept = await _departmentRepository.GetActiveByIdAsync(dto.DepartmentId.Value);
            if (dept == null)
            {
                return ServiceResult<UserListItemDto>.BadRequest("Selected department is invalid or inactive.");
            }
            user.DepartmentId = dept.Id;
            user.Department = dept;
        }

        var currentRoles = await _userRepository.GetRolesAsync(user);
        var normalizedRole = AppRoles.AllRoles.First(r => r.Equals(dto.Role, StringComparison.OrdinalIgnoreCase));

        if (!currentRoles.Contains(normalizedRole))
        {
            await _userRepository.RemoveFromRolesAsync(user, currentRoles);
            await _userRepository.AddToRoleAsync(user, normalizedRole);
        }

        await _userRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "ADMIN_UPDATE_USER_ROLE",
            "ApplicationUser",
            user.Id,
            $"Admin changed role for '{user.Email}' from [{string.Join(", ", currentRoles)}] to '{normalizedRole}'. Department: '{user.Department?.Name}'.");

        var responseDto = new UserListItemDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            DepartmentId = user.DepartmentId,
            DepartmentName = user.Department?.Name ?? "Unassigned",
            Role = normalizedRole,
            Roles = new List<string> { normalizedRole },
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAtUtc
        };

        return ServiceResult<UserListItemDto>.Success(responseDto);
    }

    public async Task<ServiceResult<UserListItemDto>> ToggleUserStatusAsync(string id, string currentUserId, ToggleUserStatusDto dto)
    {
        var user = await _userRepository.FindByIdWithDepartmentAsync(id);
        if (user == null)
        {
            return ServiceResult<UserListItemDto>.NotFound($"User with ID '{id}' was not found.");
        }

        if (currentUserId == id && !dto.IsActive)
        {
            return ServiceResult<UserListItemDto>.BadRequest("You cannot deactivate your own account.");
        }

        user.IsActive = dto.IsActive;
        await _userRepository.SaveChangesAsync();

        var roles = await _userRepository.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? AppRoles.Employee;

        await _auditService.LogAsync(
            currentUserId,
            "ADMIN_TOGGLE_USER_STATUS",
            "ApplicationUser",
            user.Id,
            $"Admin set active status of '{user.Email}' to {dto.IsActive}.");

        var responseDto = new UserListItemDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            DepartmentId = user.DepartmentId,
            DepartmentName = user.Department?.Name ?? "Unassigned",
            Role = primaryRole,
            Roles = roles.ToList(),
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAtUtc
        };

        return ServiceResult<UserListItemDto>.Success(responseDto);
    }
}
