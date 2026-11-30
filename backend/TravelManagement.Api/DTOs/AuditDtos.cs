// about the DTO, for the response data comes in entity and then it was converted in the form of dto and
// for the request the data first stores in the dto and then converted to the entity so it can get stored inside the table is that right

// Request:   JSON body → DTO → (service copies fields) → Entity → saved to the table
// Response: Table → Entity → (service copies fields) → DTO → JSON

namespace TravelManagement.Api.DTOs;

public class AuditLogResponseDto
{
    public long Id { get; set; }
    public string? ActorUserId { get; set; }
    public string? ActorName { get; set; }
    public string? ActorEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
}

public class PaginatedListDto<T>
{
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<T> Items { get; set; } = new();
}
