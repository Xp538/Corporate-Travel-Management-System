using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Data;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface IAuditLogRepository
{
    Task AddLogAsync(AuditLog log);
    Task<(int TotalCount, List<AuditLog> Items)> GetLogsPagedAsync(
        int page,
        int pageSize,
        string? entityType,
        string? action,
        string? actorUserId);
    Task SaveChangesAsync();
}

public class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public AuditLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddLogAsync(AuditLog log)
    {
        await _context.AuditLogs.AddAsync(log);
    }

    public async Task<(int TotalCount, List<AuditLog> Items)> GetLogsPagedAsync(
        int page,
        int pageSize,
        string? entityType,
        string? action,
        string? actorUserId)
    {
        var query = _context.AuditLogs
            .Include(a => a.ActorUser)
            .AsQueryable();

        // apply filters on the fetched values
        // if the filters were empty, null, whitespace then the filter conditions will be skipped 
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(a => a.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(a => a.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(actorUserId))
        {
            query = query.Where(a => a.ActorUserId == actorUserId);
        }

        // Count Total fetched logs 
        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.OccurredAtUtc) // puts the newest logs first
            .Skip((page - 1) * pageSize)             // skips records from earlier pages
            .Take(pageSize)                          // limits how many records are returned
            .ToListAsync();                          // Execute the Query

        return (totalCount, items);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
