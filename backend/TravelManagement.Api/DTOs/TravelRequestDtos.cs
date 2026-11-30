// about the DTO, for the response data comes in entity and then it was converted in the form of dto and
// for the request the data first stores in the dto and then converted to the entity so it can get stored inside the table is that right

// Request:   JSON body → DTO → (service copies fields) → Entity → saved to the table
// Response: Table → Entity → (service copies fields) → DTO → JSON


using System.ComponentModel.DataAnnotations;

namespace TravelManagement.Api.DTOs;

public class CreateTravelRequestDto
{
    [Required]
    [MaxLength(200)]
    public string Destination { get; set; } = string.Empty;

    [Required]
    public DateOnly DepartureDate { get; set; }

    [Required]
    public DateOnly ReturnDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Purpose { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "Estimated budget must be greater than zero.")]
    public decimal EstimatedBudget { get; set; }

    [Required]
    [MaxLength(50)]
    public string TravelClass { get; set; } = string.Empty;
}

public class UpdateTravelRequestDto
{
    [Required]
    [MaxLength(200)]
    public string Destination { get; set; } = string.Empty;

    [Required]
    public DateOnly DepartureDate { get; set; }

    [Required]
    public DateOnly ReturnDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Purpose { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "Estimated budget must be greater than zero.")]
    public decimal EstimatedBudget { get; set; }

    [Required]
    [MaxLength(50)]
    public string TravelClass { get; set; } = string.Empty;
}

public class TravelRequestListDto
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateOnly DepartureDate { get; set; }
    public DateOnly ReturnDate { get; set; }
    public decimal EstimatedBudget { get; set; }
    public string TravelClass { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; }
}

public class TravelRequestDetailDto
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateOnly DepartureDate { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public string TravelClass { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public List<ApprovalActionDto> ApprovalActions { get; set; } = new();
}

public class ApprovalDecisionDto
{
    [Required]
    public string Decision { get; set; } = string.Empty; // Approved or Rejected

    [MaxLength(1000)]
    public string? Comment { get; set; }
}

public class ApprovalActionDto
{
    public int Id { get; set; }
    public int TravelRequestId { get; set; }
    public string ApproverUserId { get; set; } = string.Empty;
    public string ApproverName { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public DateTime DecidedAtUtc { get; set; }
}
