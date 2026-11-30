using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Services;

namespace TravelManagement.Api.Controllers;

[ApiController]
[Route("api/admin/audit-logs")]
[Authorize(Roles = AppRoles.Admin)]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedListDto<AuditLogResponseDto>>> GetAuditLogs(
        // for filters, the values come through Query Parameters in the URL 
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? entityType = null,
        [FromQuery] string? action = null,
        [FromQuery] string? actorUserId = null)
    {
        var result = await _auditService.GetAuditLogsAsync(page, pageSize, entityType, action, actorUserId);
        return Ok(result);
    }
}
