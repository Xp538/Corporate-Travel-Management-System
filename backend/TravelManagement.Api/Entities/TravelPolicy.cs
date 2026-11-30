namespace TravelManagement.Api.Entities;

public class TravelPolicy
{
    public int Id { get; set; }
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public decimal MaximumEstimatedBudget { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<TravelPolicyAllowedClass> AllowedClasses { get; set; } = new List<TravelPolicyAllowedClass>();
}

public class TravelPolicyAllowedClass
{
    public int Id { get; set; }
    public int TravelPolicyId { get; set; }
    public TravelPolicy TravelPolicy { get; set; } = null!;
    public string TravelClass { get; set; } = string.Empty;
}
