using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Services;

namespace TravelManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = AppRoles.Admin)]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserListItemDto>>> GetUsers(
        [FromQuery] string? search = null,
        [FromQuery] int? departmentId = null,
        [FromQuery] string? role = null)
    {
        var users = await _userService.GetUsersAsync(search, departmentId, role);
        return Ok(users);
    }

    [HttpPost]
    public async Task<ActionResult<UserListItemDto>> CreateUser([FromBody] CreateAdminUserDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _userService.CreateUserAsync(currentUserId, dto);

        if (result.IsBadRequest)
        {
            if (result.ErrorDetails != null)
            {
                return BadRequest(new { message = result.ErrorMessage, errors = result.ErrorDetails });
            }
            return BadRequest(new { message = result.ErrorMessage });
        }

        return CreatedAtAction(nameof(GetUsers), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id}/role")]
    public async Task<ActionResult<UserListItemDto>> UpdateUserRole(string id, [FromBody] UpdateUserRoleDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _userService.UpdateUserRoleAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPatch("{id}/status")]
    public async Task<ActionResult<UserListItemDto>> ToggleUserStatus(string id, [FromBody] ToggleUserStatusDto dto)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _userService.ToggleUserStatusAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }
}
