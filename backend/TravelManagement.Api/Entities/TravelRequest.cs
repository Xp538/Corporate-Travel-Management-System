namespace TravelManagement.Api.Entities;

public class TravelRequest
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public ApplicationUser Employee { get; set; } = null!;
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public string Destination { get; set; } = string.Empty;
    public DateOnly DepartureDate { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public string TravelClass { get; set; } = string.Empty;
    public string Status { get; set; } = RequestStatuses.Draft;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAtUtc { get; set; }

    public ICollection<ApprovalAction> ApprovalActions { get; set; } = new List<ApprovalAction>();
    public ICollection<TravelSegment> TravelSegments { get; set; } = new List<TravelSegment>();
    public ICollection<StayDetail> StayDetails { get; set; } = new List<StayDetail>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}

public class ApprovalAction
{
    public int Id { get; set; }
    public int TravelRequestId { get; set; }
    public TravelRequest TravelRequest { get; set; } = null!;
    public string ApproverUserId { get; set; } = string.Empty;
    public ApplicationUser ApproverUser { get; set; } = null!;
    public string Stage { get; set; } = string.Empty; // Manager or Finance
    public string Decision { get; set; } = string.Empty; // Approved or Rejected
    public string? Comment { get; set; }
    public DateTime DecidedAtUtc { get; set; } = DateTime.UtcNow;
}
