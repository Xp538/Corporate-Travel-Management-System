using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Services;

namespace TravelManagement.Api.Controllers;

[ApiController]
[Route("api/travel-requests/{id}")]
[Authorize]
public class ItineraryController : ControllerBase
{
    private readonly IItineraryService _itineraryService;

    public ItineraryController(IItineraryService itineraryService)
    {
        _itineraryService = itineraryService;
    }

    [HttpGet("itinerary")]
    public async Task<ActionResult<ItineraryResponseDto>> GetItinerary(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var result = await _itineraryService.GetItineraryAsync(id, currentUserId, isManagerOrFinanceOrAdmin);
        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();

        return Ok(result.Data);
    }

    [HttpPost("segments")]
    public async Task<ActionResult<TravelSegmentDto>> AddSegment(int id, [FromBody] CreateTravelSegmentDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _itineraryService.AddSegmentAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return CreatedAtAction(nameof(GetItinerary), new { id }, result.Data);
    }

    [HttpPut("segments/{segmentId}")]
    public async Task<ActionResult<TravelSegmentDto>> UpdateSegment(int id, int segmentId, [FromBody] UpdateTravelSegmentDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _itineraryService.UpdateSegmentAsync(id, segmentId, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpDelete("segments/{segmentId}")]
    public async Task<IActionResult> DeleteSegment(int id, int segmentId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _itineraryService.DeleteSegmentAsync(id, segmentId, currentUserId);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return NoContent();
    }

    [HttpPost("stays")]
    public async Task<ActionResult<StayDetailDto>> AddStay(int id, [FromBody] CreateStayDetailDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _itineraryService.AddStayAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return CreatedAtAction(nameof(GetItinerary), new { id }, result.Data);
    }

    [HttpPut("stays/{stayId}")]
    public async Task<ActionResult<StayDetailDto>> UpdateStay(int id, int stayId, [FromBody] UpdateStayDetailDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _itineraryService.UpdateStayAsync(id, stayId, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpDelete("stays/{stayId}")]
    public async Task<IActionResult> DeleteStay(int id, int stayId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _itineraryService.DeleteStayAsync(id, stayId, currentUserId);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return NoContent();
    }
}
