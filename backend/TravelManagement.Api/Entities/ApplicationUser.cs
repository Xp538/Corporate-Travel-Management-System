using Microsoft.AspNetCore.Identity;

namespace TravelManagement.Api.Entities;

// it inherits IdentityUser class of ASP.NET Core Identity feature
// so it can add various other columns into the table which is required for auth feature to work
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<TravelRequest> TravelRequests { get; set; } = new List<TravelRequest>();
    public ICollection<ApprovalAction> ApprovalActions { get; set; } = new List<ApprovalAction>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}
