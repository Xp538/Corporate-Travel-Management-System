using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IPolicyService
{
    Task<PolicyValidationResult> ValidateRequestPolicyAsync(int departmentId, decimal estimatedBudget, string travelClass);
    Task<List<PolicyDto>> GetPoliciesAsync();
    Task<ServiceResult<PolicyDto>> CreatePolicyAsync(string currentUserId, CreatePolicyDto dto);
    Task<ServiceResult<PolicyDto>> UpdatePolicyAsync(int id, string currentUserId, UpdatePolicyDto dto);
}

public class PolicyService : IPolicyService
{
    private readonly IPolicyRepository _policyRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IAuditService _auditService;

    public PolicyService(
        IPolicyRepository policyRepository,
        IDepartmentRepository departmentRepository,
        IAuditService auditService)
    {
        _policyRepository = policyRepository;
        _departmentRepository = departmentRepository;
        _auditService = auditService;
    }

    public async Task<PolicyValidationResult> ValidateRequestPolicyAsync(int departmentId, decimal estimatedBudget, string travelClass)
    {
        var result = new PolicyValidationResult();

        // 1. Try finding department-specific active policy
        var policy = await _policyRepository.GetActivePolicyForDepartmentAsync(departmentId);

        // 2. Fall back to default active policy (DepartmentId == null)
        if (policy == null)
        {
            policy = await _policyRepository.GetActiveDefaultPolicyAsync();
        }

        // 3. If no active policy exists, reject with configuration error
        if (policy == null)
        {
            result.Violations.Add(new PolicyViolationItemDto
            {
                Code = "POLICY_NOT_CONFIGURED",
                Message = "No active travel policy is configured for your department or default organization policy. Please contact an Administrator."
            });
            return result;
        }

        // 4. Validate budget limit
        if (estimatedBudget > policy.MaximumEstimatedBudget)
        {
            result.Violations.Add(new PolicyViolationItemDto
            {
                Code = "BUDGET_LIMIT_EXCEEDED",
                Message = $"Estimated budget of ₹{estimatedBudget:N2} exceeds the allowed policy maximum of ₹{policy.MaximumEstimatedBudget:N2}."
            });
        }

        // 5. Validate travel class
        var allowedClassNames = policy.AllowedClasses.Select(c => c.TravelClass).ToList();
        if (!allowedClassNames.Contains(travelClass, StringComparer.OrdinalIgnoreCase))
        {
            var allowedFormatted = string.Join(", ", allowedClassNames);
            result.Violations.Add(new PolicyViolationItemDto
            {
                Code = "TRAVEL_CLASS_DISALLOWED",
                Message = $"Travel class '{travelClass}' is not permitted by policy. Allowed class(es): {allowedFormatted}."
            });
        }

        return result;
    }

    public async Task<List<PolicyDto>> GetPoliciesAsync()
    {
        var policies = await _policyRepository.GetAllPoliciesWithDetailsAsync();
        return policies.Select(p => new PolicyDto
        {
            Id = p.Id,
            DepartmentId = p.DepartmentId,
            DepartmentName = p.Department != null ? p.Department.Name : "Default (All Departments)",
            MaximumEstimatedBudget = p.MaximumEstimatedBudget,
            AllowedClasses = p.AllowedClasses.Select(c => c.TravelClass).ToList(),
            IsActive = p.IsActive,
            UpdatedAtUtc = p.UpdatedAtUtc
        }).ToList();
    }

    public async Task<ServiceResult<PolicyDto>> CreatePolicyAsync(string currentUserId, CreatePolicyDto dto)
    {
        if (dto.DepartmentId.HasValue)
        {
            var dept = await _departmentRepository.GetByIdAsync(dto.DepartmentId.Value);
            if (dept == null)
            {
                return ServiceResult<PolicyDto>.BadRequest("Department not found.");
            }

            var hasActiveDeptPolicy = await _policyRepository.ExistsActivePolicyForDepartmentAsync(dto.DepartmentId.Value);
            if (dto.IsActive && hasActiveDeptPolicy)
            {
                return ServiceResult<PolicyDto>.BadRequest("An active policy already exists for this department.");
            }
        }
        else
        {
            var hasActiveDefault = await _policyRepository.ExistsActiveDefaultPolicyAsync();
            if (dto.IsActive && hasActiveDefault)
            {
                return ServiceResult<PolicyDto>.BadRequest("An active default policy already exists.");
            }
        }

        var policy = new TravelPolicy
        {
            DepartmentId = dto.DepartmentId,
            MaximumEstimatedBudget = dto.MaximumEstimatedBudget,
            IsActive = dto.IsActive,
            UpdatedAtUtc = DateTime.UtcNow,
            AllowedClasses = dto.AllowedClasses
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(c => new TravelPolicyAllowedClass { TravelClass = c })
                .ToList()
        };

        await _policyRepository.AddPolicyAsync(policy);
        await _policyRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "CREATE_POLICY",
            "TravelPolicy",
            policy.Id.ToString(),
            $"Created travel policy for {(dto.DepartmentId.HasValue ? $"department #{dto.DepartmentId}" : "default")} with max budget ₹{dto.MaximumEstimatedBudget:N2}");

        string deptName = "Default (All Departments)";
        if (dto.DepartmentId.HasValue)
        {
            var dept = await _departmentRepository.GetByIdAsync(dto.DepartmentId.Value);
            if (dept != null) deptName = dept.Name;
        }

        var resultDto = new PolicyDto
        {
            Id = policy.Id,
            DepartmentId = policy.DepartmentId,
            DepartmentName = deptName,
            MaximumEstimatedBudget = policy.MaximumEstimatedBudget,
            AllowedClasses = policy.AllowedClasses.Select(c => c.TravelClass).ToList(),
            IsActive = policy.IsActive,
            UpdatedAtUtc = policy.UpdatedAtUtc
        };

        return ServiceResult<PolicyDto>.Success(resultDto);
    }

    public async Task<ServiceResult<PolicyDto>> UpdatePolicyAsync(int id, string currentUserId, UpdatePolicyDto dto)
    {
        var policy = await _policyRepository.GetByIdWithClassesAsync(id);
        if (policy == null)
        {
            return ServiceResult<PolicyDto>.NotFound($"Policy #{id} not found.");
        }

        policy.MaximumEstimatedBudget = dto.MaximumEstimatedBudget;
        policy.IsActive = dto.IsActive;
        policy.UpdatedAtUtc = DateTime.UtcNow;

        _policyRepository.RemovePolicyClasses(policy.AllowedClasses);
        policy.AllowedClasses = dto.AllowedClasses
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(c => new TravelPolicyAllowedClass { TravelClass = c, TravelPolicyId = policy.Id })
            .ToList();

        await _policyRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "UPDATE_POLICY",
            "TravelPolicy",
            policy.Id.ToString(),
            $"Updated travel policy #{policy.Id} with max budget ₹{dto.MaximumEstimatedBudget:N2}");

        var resultDto = new PolicyDto
        {
            Id = policy.Id,
            DepartmentId = policy.DepartmentId,
            DepartmentName = policy.Department != null ? policy.Department.Name : "Default (All Departments)",
            MaximumEstimatedBudget = policy.MaximumEstimatedBudget,
            AllowedClasses = policy.AllowedClasses.Select(c => c.TravelClass).ToList(),
            IsActive = policy.IsActive,
            UpdatedAtUtc = policy.UpdatedAtUtc
        };

        return ServiceResult<PolicyDto>.Success(resultDto);
    }
}
