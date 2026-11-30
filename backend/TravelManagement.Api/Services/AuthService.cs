using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IAuthService
{
    Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequestDto request);
    Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request);
    Task<ServiceResult<UserProfileDto>> GetMeAsync(string userId);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ITokenService _tokenService;

    public AuthService(
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _tokenService = tokenService;
    }

    public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequestDto request)
    {   // checking the Department is active or not 
        var department = await _departmentRepository.GetActiveByIdAsync(request.DepartmentId);
        if (department == null)
        {
            return ServiceResult<AuthResponseDto>.BadRequest("Selected department is invalid or inactive.");
        }

        // checking the user already exists or not with email 
        var existingUser = await _userRepository.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            return ServiceResult<AuthResponseDto>.BadRequest("An account with this email already exists.");
        }
        
        var user = new ApplicationUser
        {   // Dto to entity mapping
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            DepartmentId = department.Id,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        // main method to Create a new user
        var result = await _userRepository.CreateUserAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ServiceResult<AuthResponseDto>.BadRequest("Registration failed.", errors);
        }
        // it will assign the role Employee to the new employee by default 
        await _userRepository.AddToRoleAsync(user, AppRoles.Employee);

        var roles = new List<string> { AppRoles.Employee };
        var (token, expiresAt) = _tokenService.GenerateToken(user, roles); // Token Generation for login

        var profile = new UserProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            DepartmentId = department.Id,
            DepartmentName = department.Name,
            Roles = roles,
            IsActive = user.IsActive
        };

        var response = new AuthResponseDto
        {
            Token = token,
            ExpiresAtUtc = expiresAt,
            User = profile
        };

        return ServiceResult<AuthResponseDto>.Success(response);
    }

    public async Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.FindByEmailWithDepartmentAsync(request.Email);
        if (user == null || !user.IsActive)
        {
            return ServiceResult<AuthResponseDto>.Unauthorized("Invalid email or password.");
        }

        var passwordValid = await _userRepository.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            return ServiceResult<AuthResponseDto>.Unauthorized("Invalid email or password.");
        }

        var roles = await _userRepository.GetRolesAsync(user);
        var (token, expiresAt) = _tokenService.GenerateToken(user, roles);

        var profile = new UserProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            DepartmentId = user.DepartmentId,
            DepartmentName = user.Department?.Name ?? string.Empty,
            Roles = roles.ToList(),
            IsActive = user.IsActive
        };

        var response = new AuthResponseDto
        {
            Token = token,
            ExpiresAtUtc = expiresAt,
            User = profile
        };

        return ServiceResult<AuthResponseDto>.Success(response);
    }

    public async Task<ServiceResult<UserProfileDto>> GetMeAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<UserProfileDto>.Unauthorized("Unauthorized user.");
        }

        var user = await _userRepository.FindByIdWithDepartmentAsync(userId);
        if (user == null || !user.IsActive)
        {
            return ServiceResult<UserProfileDto>.Unauthorized("User not found or inactive.");
        }

        var roles = await _userRepository.GetRolesAsync(user);

        var profile = new UserProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            DepartmentId = user.DepartmentId,
            DepartmentName = user.Department?.Name ?? string.Empty,
            Roles = roles.ToList(),
            IsActive = user.IsActive
        };

        return ServiceResult<UserProfileDto>.Success(profile);
    }
}
