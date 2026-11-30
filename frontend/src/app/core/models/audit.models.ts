
// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For audit-logs

export interface AuditLogResponseDto {
  id: number;
  actorUserId?: string | null;
  actorName?: string | null;
  actorEmail?: string | null;
  action?: string | null;
  entityType?: string | null;
  entityId?: string | null;
  description?: string | null;
  occurredAtUtc: string;
}

export interface AuditLogResponseDtoPaginatedListDto {
  totalCount: number;
  page: number;
  pageSize: number;
  items?: AuditLogResponseDto[] | null;
}

