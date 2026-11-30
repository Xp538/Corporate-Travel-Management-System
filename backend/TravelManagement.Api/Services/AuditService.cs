using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IAuditService
{
    Task LogAsync(string? actorUserId, string action, string entityType, string entityId, string description);
    Task<PaginatedListDto<AuditLogResponseDto>> GetAuditLogsAsync(
        int page,
        int pageSize,
        string? entityType,
        string? action,
        string? actorUserId);
}

public class AuditService : IAuditService
{
    private readonly IAuditLogRepository _auditLogRepository;

    public AuditService(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    // method to save a new log inside the DB (called at the end of every major service class method, to add a log)
    public async Task LogAsync(string? actorUserId, string action, string entityType, string entityId, string description)
    {
        var audit = new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Description = description,
            OccurredAtUtc = DateTime.UtcNow
        };

        await _auditLogRepository.AddLogAsync(audit);
        await _auditLogRepository.SaveChangesAsync();
    }

    public async Task<PaginatedListDto<AuditLogResponseDto>> GetAuditLogsAsync(
        int page,
        int pageSize,
        string? entityType,
        string? action,
        string? actorUserId)
    {
        // simple value checks, if values are 0 or in negative it takes the the one assigned here
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var (totalCount, items) = await _auditLogRepository.GetLogsPagedAsync(
            page,
            pageSize,
            entityType,
            action,
            actorUserId);

        var dtos = items.Select(a => new AuditLogResponseDto
        {
            Id = a.Id,
            ActorUserId = a.ActorUserId,
            ActorName = a.ActorUser != null ? a.ActorUser.FullName : "System / Unknown",
            ActorEmail = a.ActorUser != null ? a.ActorUser.Email : null,
            Action = a.Action,
            EntityType = a.EntityType,
            EntityId = a.EntityId,
            Description = a.Description,
            OccurredAtUtc = a.OccurredAtUtc
        }).ToList();

        // It returns the paginated response object for the frontend/user to see the logs
        return new PaginatedListDto<AuditLogResponseDto>
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            Items = dtos
        };
    }
}
