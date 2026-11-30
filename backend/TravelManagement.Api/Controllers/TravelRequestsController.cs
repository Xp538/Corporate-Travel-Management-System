using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Services;

namespace TravelManagement.Api.Controllers;
 
[ApiController]
[Route("api/travel-requests")]
[Authorize]
public class TravelRequestsController : ControllerBase
{
    private readonly ITravelRequestService _travelRequestService;

    public TravelRequestsController(ITravelRequestService travelRequestService)
    {
        _travelRequestService = travelRequestService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TravelRequestListDto>>> GetRequests(
        [FromQuery] string? status,
        [FromQuery] int? departmentId,
        [FromQuery] string? employeeId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var results = await _travelRequestService.GetRequestsListAsync(
            currentUserId,
            isManagerOrFinanceOrAdmin,
            status,
            departmentId,
            employeeId,
            fromDate,
            toDate);

        return Ok(results);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TravelRequestDetailDto>> GetRequestById(int id)
    {   // gets the currentuserid and role of user
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var result = await _travelRequestService.GetRequestByIdAsync(id, currentUserId, isManagerOrFinanceOrAdmin);
        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();

        return Ok(result.Data);
    }

    [HttpPost]
    public async Task<ActionResult<TravelRequestDetailDto>> CreateDraft([FromBody] CreateTravelRequestDto dto)
    {   // checks the user entered data is correct or not as per the attributes defined in CreateTravelRequestDto
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _travelRequestService.CreateDraftAsync(currentUserId, dto);

        if (result.IsUnauthorized) return Unauthorized(new { message = result.ErrorMessage });
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return CreatedAtAction(nameof(GetRequestById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<TravelRequestDetailDto>> UpdateDraftOrRejected(int id, [FromBody] UpdateTravelRequestDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _travelRequestService.UpdateDraftOrRejectedAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPost("{id}/submit")]
    public async Task<ActionResult<TravelRequestDetailDto>> SubmitRequest(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _travelRequestService.SubmitRequestAsync(id, currentUserId);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest)
        {
            if (result.ErrorDetails != null)
            {
                return BadRequest(new { message = result.ErrorMessage, violations = result.ErrorDetails });
            }
            return BadRequest(new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }

    [HttpPost("{id}/cancel")]
    public async Task<ActionResult<TravelRequestDetailDto>> CancelRequest(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _travelRequestService.CancelRequestAsync(id, currentUserId);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPost("{id}/complete")]
    public async Task<ActionResult<TravelRequestDetailDto>> MarkCompleted(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _travelRequestService.MarkCompletedAsync(id, currentUserId);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPost("{id}/manager-decision")]
    [Authorize(Roles = AppRoles.Manager)]
    public async Task<ActionResult<TravelRequestDetailDto>> ManagerDecision(int id, [FromBody] ApprovalDecisionDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _travelRequestService.ManagerDecisionAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPost("{id}/finance-decision")]
    [Authorize(Roles = AppRoles.Finance)]
    public async Task<ActionResult<TravelRequestDetailDto>> FinanceDecision(int id, [FromBody] ApprovalDecisionDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _travelRequestService.FinanceDecisionAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpGet("{id}/approval-history")]
    public async Task<ActionResult<IEnumerable<ApprovalActionDto>>> GetApprovalHistory(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var result = await _travelRequestService.GetApprovalHistoryAsync(id, currentUserId, isManagerOrFinanceOrAdmin);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();

        return Ok(result.Data);
    }
}
