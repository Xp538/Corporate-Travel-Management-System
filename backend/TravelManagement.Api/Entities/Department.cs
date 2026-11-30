namespace TravelManagement.Api.Entities;

public class Department
{
    // Actual Database Table Columns (called scalar properties)
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;



    // the department table has relationship with the ApplicationUser(AspNetUser) table
    // cuz each user belongs to a department, same goes for other two policies and travelrequest 
    // Policies are department wise and travelrequest also has department

    // Navigation Properties in EF Core
    // Properties representing relationships with other entities.

    // Represent One to Many relationships between tables
    // Department → ApplicationUser, Department → TravelPolicy, Department → TravelRequest
    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
    public ICollection<TravelPolicy> TravelPolicies { get; set; } = new List<TravelPolicy>();
    public ICollection<TravelRequest> TravelRequests { get; set; } = new List<TravelRequest>();
}
