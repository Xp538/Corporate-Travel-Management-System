using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface ITravelRequestService
{
    Task<List<TravelRequestListDto>> GetRequestsListAsync(
        string currentUserId,
        bool isManagerOrFinanceOrAdmin,
        string? status,
        int? departmentId,
        string? employeeId,
        DateOnly? fromDate,
        DateOnly? toDate);

// all the methods related to travel request feature, which implement logic for each feature  
    Task<ServiceResult<TravelRequestDetailDto>> GetRequestByIdAsync(int id, string currentUserId, bool isManagerOrFinanceOrAdmin);
    Task<ServiceResult<TravelRequestDetailDto>> CreateDraftAsync(string currentUserId, CreateTravelRequestDto dto);
    Task<ServiceResult<TravelRequestDetailDto>> UpdateDraftOrRejectedAsync(int id, string currentUserId, UpdateTravelRequestDto dto);
    Task<ServiceResult<TravelRequestDetailDto>> SubmitRequestAsync(int id, string currentUserId);
    Task<ServiceResult<TravelRequestDetailDto>> CancelRequestAsync(int id, string currentUserId);
    Task<ServiceResult<TravelRequestDetailDto>> MarkCompletedAsync(int id, string currentUserId);
    Task<ServiceResult<TravelRequestDetailDto>> ManagerDecisionAsync(int id, string currentUserId, ApprovalDecisionDto dto);
    Task<ServiceResult<TravelRequestDetailDto>> FinanceDecisionAsync(int id, string currentUserId, ApprovalDecisionDto dto);
    Task<ServiceResult<List<ApprovalActionDto>>> GetApprovalHistoryAsync(int id, string currentUserId, bool isManagerOrFinanceOrAdmin);
}

public class TravelRequestService : ITravelRequestService
{
    private readonly ITravelRequestRepository _travelRequestRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPolicyService _policyService;
    private readonly IAuditService _auditService;

    public TravelRequestService(
        ITravelRequestRepository travelRequestRepository,
        IUserRepository userRepository,
        IPolicyService policyService,
        IAuditService auditService)
    {
        _travelRequestRepository = travelRequestRepository;
        _userRepository = userRepository;
        _policyService = policyService;
        _auditService = auditService;
    }

    public async Task<List<TravelRequestListDto>> GetRequestsListAsync(
        string currentUserId,
        bool isManagerOrFinanceOrAdmin,
        string? status,
        int? departmentId,
        string? employeeId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        string? employeeScopeId = !isManagerOrFinanceOrAdmin ? currentUserId : null;
        string? filterEmployeeId = isManagerOrFinanceOrAdmin ? employeeId : null;

        return await _travelRequestRepository.GetRequestsListAsync(
            employeeScopeId,
            filterEmployeeId,
            status,
            departmentId,
            fromDate,
            toDate);
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> GetRequestByIdAsync(int id, string currentUserId, bool isManagerOrFinanceOrAdmin)
    {
        var request = await _travelRequestRepository.GetByIdWithDetailsAsync(id);
        if (request == null)
        {
            return ServiceResult<TravelRequestDetailDto>.NotFound($"Travel request #{id} not found.");

        }

        if (!isManagerOrFinanceOrAdmin && request.EmployeeId != currentUserId)
        {
            return ServiceResult<TravelRequestDetailDto>.Forbidden();
        }
        
        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(request));
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> CreateDraftAsync(string currentUserId, CreateTravelRequestDto dto)
    {   // validation returndate < departuredate
        if (dto.ReturnDate < dto.DepartureDate)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest("Return date cannot be earlier than departure date.");
        }
        // using the userRepository it fetches the currentUserId and then checks if the user exists or isactive == false 
        var user = await _userRepository.FindByIdAsync(currentUserId);
        if (user == null || !user.IsActive)
        {   
            return ServiceResult<TravelRequestDetailDto>.Unauthorized("User is inactive or not found.");
        }
        // creating new request from the input data
        var travelRequest = new TravelRequest
        {
            EmployeeId = user.Id,
            DepartmentId = user.DepartmentId,
            Destination = dto.Destination.Trim(),
            DepartureDate = dto.DepartureDate,
            ReturnDate = dto.ReturnDate,
            Purpose = dto.Purpose.Trim(),
            EstimatedBudget = dto.EstimatedBudget,
            TravelClass = dto.TravelClass,
            Status = RequestStatuses.Draft,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        // Add the newly created request to the Database
        await _travelRequestRepository.AddAsync(travelRequest);
        await _travelRequestRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            user.Id,
            "CREATE_DRAFT",
            "TravelRequest",
            travelRequest.Id.ToString(),
            $"Created travel request draft to {travelRequest.Destination} with budget ₹{travelRequest.EstimatedBudget:N2}");
        // Loads employeename and department name to sharing it with the travel request 
        await _travelRequestRepository.LoadNavigationsAsync(travelRequest);

        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(travelRequest));
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> UpdateDraftOrRejectedAsync(int id, string currentUserId, UpdateTravelRequestDto dto)
    {
        if (dto.ReturnDate < dto.DepartureDate)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest("Return date cannot be earlier than departure date.");
        }

        var request = await _travelRequestRepository.GetByIdWithDetailsAsync(id);
        if (request == null)
        {
            return ServiceResult<TravelRequestDetailDto>.NotFound($"Travel request #{id} not found.");
        }

        if (request.EmployeeId != currentUserId)
        {
            return ServiceResult<TravelRequestDetailDto>.Forbidden();
        }

        var allowedEditStatuses = new[]
        {
            RequestStatuses.Draft,
            RequestStatuses.RejectedByManager,
            RequestStatuses.RejectedByFinance
        };

        if (!allowedEditStatuses.Contains(request.Status))
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest(
                $"Cannot edit request in '{request.Status}' status. Only Draft or rejected requests can be updated.");
        }

        request.Destination = dto.Destination.Trim();
        request.DepartureDate = dto.DepartureDate;
        request.ReturnDate = dto.ReturnDate;
        request.Purpose = dto.Purpose.Trim();
        request.EstimatedBudget = dto.EstimatedBudget;
        request.TravelClass = dto.TravelClass;
        request.UpdatedAtUtc = DateTime.UtcNow;

        await _travelRequestRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "UPDATE_REQUEST",
            "TravelRequest",
            request.Id.ToString(),
            $"Updated travel request details (status: {request.Status})");

        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(request));
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> SubmitRequestAsync(int id, string currentUserId)
    {
        var request = await _travelRequestRepository.GetByIdWithDetailsAsync(id);
        // Not found? Return NotFound.
        if (request == null)
        {
            return ServiceResult<TravelRequestDetailDto>.NotFound($"Travel request #{id} not found.");
        }
        // Not your request? Return Forbidden.
        if (request.EmployeeId != currentUserId)
        {
            return ServiceResult<TravelRequestDetailDto>.Forbidden();
        }
        // Status not Draft or Rejected? Return BadRequest.
        var allowedSubmitStatuses = new[]
        {
            RequestStatuses.Draft,
            RequestStatuses.RejectedByManager,
            RequestStatuses.RejectedByFinance
        };
        // Status not Draft or Rejected? Return BadRequest.
        if (!allowedSubmitStatuses.Contains(request.Status))
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest($"Cannot submit request in '{request.Status}' status.");
        }
        // policy violation check
        var policyResult = await _policyService.ValidateRequestPolicyAsync(
            request.DepartmentId,
            request.EstimatedBudget,
            request.TravelClass);
        // policy violation check
        if (!policyResult.IsValid)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest(
                "Travel request violates company travel policy. Please correct the violations and resubmit.",
                policyResult.Violations);
        }
        // checking if the request is rejectedbefore and resubmitted by user 
        var isResubmission = request.Status == RequestStatuses.RejectedByManager ||
                             request.Status == RequestStatuses.RejectedByFinance;
        // update the status 
        request.Status = RequestStatuses.PendingManagerApproval;
        request.SubmittedAtUtc = DateTime.UtcNow;
        request.UpdatedAtUtc = DateTime.UtcNow;
        // DbContext runs a SQL update for updating the DB
        await _travelRequestRepository.SaveChangesAsync();
        // Auditing Logs 
        await _auditService.LogAsync(
            currentUserId,
            isResubmission ? "RESUBMIT_REQUEST" : "SUBMIT_REQUEST",
            "TravelRequest",
            request.Id.ToString(),
            isResubmission
                ? "Resubmitted travel request after corrections for Manager approval"
                : "Submitted travel request for Manager approval");
        // .Success(MapToDetailDto) to build the response object 
        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(request));
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> CancelRequestAsync(int id, string currentUserId)
    {
        var request = await _travelRequestRepository.GetByIdWithDetailsAsync(id);
        if (request == null)
        {
            return ServiceResult<TravelRequestDetailDto>.NotFound($"Travel request #{id} not found.");
        }

        if (request.EmployeeId != currentUserId)
        {
            return ServiceResult<TravelRequestDetailDto>.Forbidden();
        }

        var cancellableStatuses = new[]
        {
            RequestStatuses.Draft,
            RequestStatuses.PendingManagerApproval,
            RequestStatuses.PendingFinanceApproval,
            RequestStatuses.RejectedByManager,
            RequestStatuses.RejectedByFinance
        };

        if (!cancellableStatuses.Contains(request.Status))
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest($"Requests in '{request.Status}' status cannot be cancelled.");
        }

        request.Status = RequestStatuses.Cancelled;
        request.UpdatedAtUtc = DateTime.UtcNow;

        await _travelRequestRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "CANCEL_REQUEST",
            "TravelRequest",
            request.Id.ToString(),
            "Cancelled travel request");

        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(request));
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> MarkCompletedAsync(int id, string currentUserId)
    {
        var request = await _travelRequestRepository.GetByIdWithDetailsAsync(id);
        if (request == null)
        {
            return ServiceResult<TravelRequestDetailDto>.NotFound($"Travel request #{id} not found.");
        }

        if (request.EmployeeId != currentUserId)
        {
            return ServiceResult<TravelRequestDetailDto>.Forbidden();
        }

        if (request.Status != RequestStatuses.Approved)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest("Only approved travel requests can be marked completed.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.ReturnDate > today)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest($"Cannot complete travel before the return date has passed ({request.ReturnDate:yyyy-MM-dd}).");
        }

        request.Status = RequestStatuses.Completed;
        request.UpdatedAtUtc = DateTime.UtcNow;

        await _travelRequestRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "COMPLETE_REQUEST",
            "TravelRequest",
            request.Id.ToString(),
            "Marked travel as completed");

        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(request));
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> ManagerDecisionAsync(int id, string currentUserId, ApprovalDecisionDto dto)
    {
        var request = await _travelRequestRepository.GetByIdWithDetailsAsync(id);
        if (request == null)
        {
            return ServiceResult<TravelRequestDetailDto>.NotFound($"Travel request #{id} not found.");
        }

        if (request.Status != RequestStatuses.PendingManagerApproval)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest(
                $"Request is in '{request.Status}' status. Manager decision is only allowed when status is 'PendingManagerApproval'.");
        }

        var decision = dto.Decision.Trim();
        if (decision != ApprovalDecisions.Approved && decision != ApprovalDecisions.Rejected)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest("Decision must be either 'Approved' or 'Rejected'.");
        }

        if (decision == ApprovalDecisions.Rejected && string.IsNullOrWhiteSpace(dto.Comment))
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest("A comment is required when rejecting a travel request.");
        }

        var action = new ApprovalAction
        {
            TravelRequestId = request.Id,
            ApproverUserId = currentUserId,
            Stage = ApprovalStages.Manager,
            Decision = decision,
            Comment = dto.Comment?.Trim(),
            DecidedAtUtc = DateTime.UtcNow
        };
        // To Add ApprovalAction in the ApprovalActions Table 
        await _travelRequestRepository.AddApprovalActionAsync(action);

        if (decision == ApprovalDecisions.Approved)
        {
            request.Status = RequestStatuses.PendingFinanceApproval;
        }
        else
        {
            request.Status = RequestStatuses.RejectedByManager;
        }

        request.UpdatedAtUtc = DateTime.UtcNow;
        await _travelRequestRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "MANAGER_DECISION",
            "TravelRequest",
            request.Id.ToString(),
            $"Manager decision: {decision}. {(string.IsNullOrWhiteSpace(dto.Comment) ? "" : $"Comment: {dto.Comment}")}".Trim());

        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(request));
    }

    public async Task<ServiceResult<TravelRequestDetailDto>> FinanceDecisionAsync(int id, string currentUserId, ApprovalDecisionDto dto)
    {
        var request = await _travelRequestRepository.GetByIdWithDetailsAsync(id);
        if (request == null)
        {
            return ServiceResult<TravelRequestDetailDto>.NotFound($"Travel request #{id} not found.");
        }

        if (request.Status != RequestStatuses.PendingFinanceApproval)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest(
                $"Request is in '{request.Status}' status. Finance decision is only allowed when status is 'PendingFinanceApproval'.");
        }

        // checks whether the decision coming from frontend is "Approved" or "Rejected" or something else only the first 2 are allowed else error
        var decision = dto.Decision.Trim();
        if (decision != ApprovalDecisions.Approved && decision != ApprovalDecisions.Rejected)
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest("Decision must be either 'Approved' or 'Rejected'.");
        }

        if (decision == ApprovalDecisions.Rejected && string.IsNullOrWhiteSpace(dto.Comment))
        {
            return ServiceResult<TravelRequestDetailDto>.BadRequest("A comment is required when rejecting a travel request.");
        }

        var action = new ApprovalAction
        {
            TravelRequestId = request.Id,
            ApproverUserId = currentUserId,
            Stage = ApprovalStages.Finance,
            Decision = decision,
            Comment = dto.Comment?.Trim(),
            DecidedAtUtc = DateTime.UtcNow
        };

        await _travelRequestRepository.AddApprovalActionAsync(action);

        if (decision == ApprovalDecisions.Approved)
        {
            request.Status = RequestStatuses.Approved;
        }
        else
        {
            request.Status = RequestStatuses.RejectedByFinance;
        }

        request.UpdatedAtUtc = DateTime.UtcNow;
        await _travelRequestRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "FINANCE_DECISION",
            "TravelRequest",
            request.Id.ToString(),
            $"Finance decision: {decision}. {(string.IsNullOrWhiteSpace(dto.Comment) ? "" : $"Comment: {dto.Comment}")}".Trim());

        return ServiceResult<TravelRequestDetailDto>.Success(MapToDetailDto(request));
    }

    public async Task<ServiceResult<List<ApprovalActionDto>>> GetApprovalHistoryAsync(int id, string currentUserId, bool isManagerOrFinanceOrAdmin)
    {
        var request = await _travelRequestRepository.GetByIdAsync(id);
        if (request == null)
        {
            return ServiceResult<List<ApprovalActionDto>>.NotFound($"Travel request #{id} not found.");
        }

        if (!isManagerOrFinanceOrAdmin && request.EmployeeId != currentUserId)
        {
            return ServiceResult<List<ApprovalActionDto>>.Forbidden();
        }

        var history = await _travelRequestRepository.GetApprovalHistoryAsync(id);
        return ServiceResult<List<ApprovalActionDto>>.Success(history);
    }

    // Converts the database TravelRequest entity (and its ApprovalActions)
    // into a clean TravelRequestDetailDto to send back to the controller.
    private static TravelRequestDetailDto MapToDetailDto(TravelRequest r)
    {
        return new TravelRequestDetailDto
        {
            Id = r.Id,
            EmployeeId = r.EmployeeId,
            EmployeeName = r.Employee?.FullName ?? string.Empty,
            EmployeeEmail = r.Employee?.Email ?? string.Empty,
            DepartmentId = r.DepartmentId,
            DepartmentName = r.Department?.Name ?? string.Empty,
            Destination = r.Destination,
            DepartureDate = r.DepartureDate,
            ReturnDate = r.ReturnDate,
            Purpose = r.Purpose,
            EstimatedBudget = r.EstimatedBudget,
            TravelClass = r.TravelClass,
            Status = r.Status,
            CreatedAtUtc = r.CreatedAtUtc,
            UpdatedAtUtc = r.UpdatedAtUtc,
            SubmittedAtUtc = r.SubmittedAtUtc,
            ApprovalActions = r.ApprovalActions
                .OrderBy(a => a.DecidedAtUtc)
                .Select(a => new ApprovalActionDto
                {
                    Id = a.Id,
                    TravelRequestId = a.TravelRequestId,
                    ApproverUserId = a.ApproverUserId,
                    ApproverName = a.ApproverUser?.FullName ?? string.Empty,
                    Stage = a.Stage,
                    Decision = a.Decision,
                    Comment = a.Comment,
                    DecidedAtUtc = a.DecidedAtUtc
                })
                .ToList()
        };
    }
}
