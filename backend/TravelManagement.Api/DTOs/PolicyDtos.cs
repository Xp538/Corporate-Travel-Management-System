using System.ComponentModel.DataAnnotations;

namespace TravelManagement.Api.DTOs;

public class PolicyDto
{
    public int Id { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public decimal MaximumEstimatedBudget { get; set; }
    public List<string> AllowedClasses { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class CreatePolicyDto
{
    public int? DepartmentId { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Maximum estimated budget must be greater than zero.")]
    public decimal MaximumEstimatedBudget { get; set; }

    [MinLength(1, ErrorMessage = "At least one allowed travel class must be provided.")]
    public List<string> AllowedClasses { get; set; } = new();

    public bool IsActive { get; set; } = true;
}

public class UpdatePolicyDto
{
    [Range(0.01, double.MaxValue, ErrorMessage = "Maximum estimated budget must be greater than zero.")]
    public decimal MaximumEstimatedBudget { get; set; }

    [MinLength(1, ErrorMessage = "At least one allowed travel class must be provided.")]
    public List<string> AllowedClasses { get; set; } = new();

    public bool IsActive { get; set; }
}

public class PolicyViolationItemDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class PolicyValidationResult
{
    public bool IsValid => Violations.Count == 0;
    public List<PolicyViolationItemDto> Violations { get; set; } = new();
}
