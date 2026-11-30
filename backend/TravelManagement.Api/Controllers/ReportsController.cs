using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Services;

namespace TravelManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportsService _reportsService;

    public ReportsController(IReportsService reportsService)
    {
        _reportsService = reportsService;
    }

    [HttpGet("travel-costs")]
    [Authorize(Roles = "Manager,Finance,Admin")]
    public async Task<ActionResult<TravelCostSummaryDto>> GetTravelCostSummary()
    {
        var summary = await _reportsService.GetTravelCostSummaryAsync();
        return Ok(summary);
    }

    [HttpGet("employee-travel-history")]
    public async Task<ActionResult<EmployeeTravelHistoryDto>> GetEmployeeTravelHistory([FromQuery] string? employeeId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized();
        }

        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var result = await _reportsService.GetEmployeeTravelHistoryAsync(
            currentUserId,
            isManagerOrFinanceOrAdmin,
            employeeId);

        if (result.IsUnauthorized) return Unauthorized();
        if (result.IsForbidden) return Forbid();
        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpGet("department-spend")]
    [Authorize(Roles = "Manager,Finance,Admin")]
    public async Task<ActionResult<DepartmentSpendReportDto>> GetDepartmentSpend()
    {
        var report = await _reportsService.GetDepartmentSpendAsync();
        return Ok(report);
    }
}
