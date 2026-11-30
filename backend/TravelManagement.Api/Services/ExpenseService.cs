using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IExpenseService
{
    Task<ServiceResult<List<ExpenseDto>>> GetExpensesForRequestAsync(int travelRequestId, string currentUserId, bool isManagerOrFinanceOrAdmin);
    Task<ServiceResult<ExpenseDto>> GetExpenseByIdAsync(int expenseId, string currentUserId, bool isManagerOrFinanceOrAdmin);
    Task<ServiceResult<ExpenseDto>> CreateExpenseAsync(int travelRequestId, string currentUserId, CreateExpenseDto dto);
    Task<ServiceResult<ExpenseDto>> FinanceDecisionAsync(int expenseId, string currentUserId, ExpenseDecisionDto dto);
    Task<ServiceResult<ExpenseDto>> UpdateReimbursementStatusAsync(int expenseId, string currentUserId, ReimbursementStatusDto dto);
    Task<ServiceResult<ReceiptFileDto>> UploadReceiptAsync(int expenseId, string currentUserId, IFormFile file);
    Task<ServiceResult<ExpenseDto>> DeleteReceiptAsync(int expenseId, string currentUserId, bool isAdmin);
    Task<ServiceResult<(FileStream Stream, string ContentType, string FileName)>> GetReceiptDownloadAsync(int expenseId, string currentUserId, bool isManagerOrFinanceOrAdmin);
}

public class ExpenseService : IExpenseService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly ITravelRequestRepository _travelRequestRepository;
    private readonly IReceiptStorageService _receiptStorageService;
    private readonly IAuditService _auditService;

    public ExpenseService(
        IExpenseRepository expenseRepository,
        ITravelRequestRepository travelRequestRepository,
        IReceiptStorageService receiptStorageService,
        IAuditService auditService)
    {
        _expenseRepository = expenseRepository;
        _travelRequestRepository = travelRequestRepository;
        _receiptStorageService = receiptStorageService;
        _auditService = auditService;
    }

    public async Task<ServiceResult<List<ExpenseDto>>> GetExpensesForRequestAsync(int travelRequestId, string currentUserId, bool isManagerOrFinanceOrAdmin)
    {
        var request = await _travelRequestRepository.GetByIdAsync(travelRequestId);
        if (request == null)
        {
            return ServiceResult<List<ExpenseDto>>.NotFound($"Travel request #{travelRequestId} not found.");
        }

        if (!isManagerOrFinanceOrAdmin && request.EmployeeId != currentUserId)
        {
            return ServiceResult<List<ExpenseDto>>.Forbidden();
        }

        var expenses = await _expenseRepository.GetExpensesByRequestIdAsync(travelRequestId);
        var dtos = expenses.Select(MapToDto).ToList();
        return ServiceResult<List<ExpenseDto>>.Success(dtos);
    }

    public async Task<ServiceResult<ExpenseDto>> GetExpenseByIdAsync(int expenseId, string currentUserId, bool isManagerOrFinanceOrAdmin)
    {
        var expense = await _expenseRepository.GetByIdWithDetailsAsync(expenseId);
        if (expense == null)
        {
            return ServiceResult<ExpenseDto>.NotFound($"Expense #{expenseId} not found.");
        }

        if (!isManagerOrFinanceOrAdmin && expense.EmployeeId != currentUserId)
        {
            return ServiceResult<ExpenseDto>.Forbidden();
        }

        return ServiceResult<ExpenseDto>.Success(MapToDto(expense));
    }

    public async Task<ServiceResult<ExpenseDto>> CreateExpenseAsync(int travelRequestId, string currentUserId, CreateExpenseDto dto)
    {
        var request = await _travelRequestRepository.GetByIdAsync(travelRequestId);
        if (request == null)
        {
            return ServiceResult<ExpenseDto>.NotFound($"Travel request #{travelRequestId} not found.");
        }

        if (request.EmployeeId != currentUserId)
        {
            return ServiceResult<ExpenseDto>.Forbidden();
        }

        if (request.Status != RequestStatuses.Approved && request.Status != RequestStatuses.Completed)
        {
            return ServiceResult<ExpenseDto>.BadRequest(
                $"Expenses can only be submitted for Approved or Completed travel requests. Current status is '{request.Status}'.");
        }

        if (!ExpenseCategories.AllCategories.Contains(dto.Category, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<ExpenseDto>.BadRequest(
                $"Invalid expense category '{dto.Category}'. Allowed categories: {string.Join(", ", ExpenseCategories.AllCategories)}.");
        }

        // NEW: expense date must fall within the trip's approved dates (+2 day grace buffer for delays/filing time)
        //var graceEndDate = request.ReturnDate.AddDays(2);
        //if (dto.ExpenseDate < request.DepartureDate || dto.ExpenseDate > graceEndDate)
        //{
        //    return ServiceResult<ExpenseDto>.BadRequest(
        //        $"Expense date must be within the approved trip dates ({request.DepartureDate} to {graceEndDate}, including grace period).");
        //}

        var expense = new Expense
        {
            TravelRequestId = travelRequestId,
            EmployeeId = currentUserId,
            Category = dto.Category,
            Amount = dto.Amount,
            ExpenseDate = dto.ExpenseDate,
            Description = dto.Description.Trim(),
            Status = ExpenseStatuses.PendingFinanceReview,
            ReimbursementStatus = ReimbursementStatuses.NotEligible,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _expenseRepository.AddExpenseAsync(expense);
        await _expenseRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "CREATE_EXPENSE",
            "Expense",
            expense.Id.ToString(),
            $"Submitted {expense.Category} expense of ₹{expense.Amount:N2} for travel request #{travelRequestId}");

        await _expenseRepository.LoadEmployeeReferenceAsync(expense);

        return ServiceResult<ExpenseDto>.Success(MapToDto(expense));
    }

    public async Task<ServiceResult<ExpenseDto>> FinanceDecisionAsync(int expenseId, string currentUserId, ExpenseDecisionDto dto)
    {
        var expense = await _expenseRepository.GetByIdWithDetailsAsync(expenseId);
        if (expense == null)
        {
            return ServiceResult<ExpenseDto>.NotFound($"Expense #{expenseId} not found.");
        }

        if (expense.Status != ExpenseStatuses.PendingFinanceReview)
        {
            return ServiceResult<ExpenseDto>.BadRequest(
                $"Expense #{expenseId} is currently '{expense.Status}'. Decisions can only be made on pending expenses.");
        }

        var decision = dto.Decision.Trim();
        if (decision != ApprovalDecisions.Approved && decision != ApprovalDecisions.Rejected)
        {
            return ServiceResult<ExpenseDto>.BadRequest("Decision must be 'Approved' or 'Rejected'.");
        }

        if (decision == ApprovalDecisions.Rejected && string.IsNullOrWhiteSpace(dto.Comment))
        {
            return ServiceResult<ExpenseDto>.BadRequest("A comment is required when rejecting an expense.");
        }

        expense.Status = decision == ApprovalDecisions.Approved
            ? ExpenseStatuses.Approved
            : ExpenseStatuses.Rejected;

        expense.ReimbursementStatus = decision == ApprovalDecisions.Approved
            ? ReimbursementStatuses.Pending
            : ReimbursementStatuses.NotEligible;

        expense.FinanceComment = dto.Comment?.Trim();
        expense.ReviewedAtUtc = DateTime.UtcNow;

        await _expenseRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "EXPENSE_DECISION",
            "Expense",
            expense.Id.ToString(),
            $"Finance {decision.ToLowerInvariant()} expense #{expense.Id}. {(string.IsNullOrWhiteSpace(dto.Comment) ? "" : $"Comment: {dto.Comment}")}".Trim());

        return ServiceResult<ExpenseDto>.Success(MapToDto(expense));
    }

    public async Task<ServiceResult<ExpenseDto>> UpdateReimbursementStatusAsync(int expenseId, string currentUserId, ReimbursementStatusDto dto)
    {
        var expense = await _expenseRepository.GetByIdWithDetailsAsync(expenseId);
        if (expense == null)
        {
            return ServiceResult<ExpenseDto>.NotFound($"Expense #{expenseId} not found.");
        }

        if (expense.Status != ExpenseStatuses.Approved)
        {
            return ServiceResult<ExpenseDto>.BadRequest(
                $"Reimbursement status can only be updated for approved expenses. Current review status is '{expense.Status}'.");
        }

        var status = dto.Status.Trim();
        if (status != ReimbursementStatuses.Pending && status != ReimbursementStatuses.Paid)
        {
            return ServiceResult<ExpenseDto>.BadRequest("Reimbursement status must be 'Pending' or 'Paid'.");
        }

        expense.ReimbursementStatus = status;
        await _expenseRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "REIMBURSEMENT_UPDATE",
            "Expense",
            expense.Id.ToString(),
            $"Updated reimbursement status to '{status}' for expense #{expense.Id}");

        return ServiceResult<ExpenseDto>.Success(MapToDto(expense));
    }

    public async Task<ServiceResult<ReceiptFileDto>> UploadReceiptAsync(int expenseId, string currentUserId, IFormFile file)
    {
        var expense = await _expenseRepository.GetByIdWithDetailsAsync(expenseId);
        if (expense == null)
        {
            return ServiceResult<ReceiptFileDto>.NotFound($"Expense #{expenseId} not found.");
        }

        if (expense.EmployeeId != currentUserId)
        {
            return ServiceResult<ReceiptFileDto>.Forbidden();
        }

        if (expense.ReimbursementStatus == ReimbursementStatuses.Paid)
        {
            return ServiceResult<ReceiptFileDto>.BadRequest("Cannot modify receipts for an expense that has already been reimbursed (Paid).");
        }

        try
        {
            var isReplacing = expense.Receipt != null;
            var (storedFileName, relativeKey, contentType, sizeBytes) = await _receiptStorageService.SaveReceiptAsync(file);

            if (isReplacing)
            {
                _receiptStorageService.DeleteReceipt(expense.Receipt!.RelativeStorageKey);

                expense.Receipt.OriginalFileName = file.FileName;
                expense.Receipt.StoredFileName = storedFileName;
                expense.Receipt.RelativeStorageKey = relativeKey;
                expense.Receipt.ContentType = contentType;
                expense.Receipt.SizeBytes = sizeBytes;
                expense.Receipt.UploadedAtUtc = DateTime.UtcNow;
            }
            else
            {
                expense.Receipt = new ReceiptFile
                {
                    ExpenseId = expense.Id,
                    OriginalFileName = file.FileName,
                    StoredFileName = storedFileName,
                    RelativeStorageKey = relativeKey,
                    ContentType = contentType,
                    SizeBytes = sizeBytes,
                    UploadedAtUtc = DateTime.UtcNow
                };
            }

            if (expense.Status == ExpenseStatuses.Approved)
            {
                expense.Status = ExpenseStatuses.PendingFinanceReview;
                expense.ReimbursementStatus = ReimbursementStatuses.NotEligible;
            }

            await _expenseRepository.SaveChangesAsync();

            var actionName = isReplacing ? "REPLACE_RECEIPT" : "UPLOAD_RECEIPT";
            var actionDesc = isReplacing
                ? $"Replaced receipt with '{file.FileName}' ({sizeBytes / 1024} KB) for expense #{expense.Id}"
                : $"Uploaded receipt '{file.FileName}' ({sizeBytes / 1024} KB) for expense #{expense.Id}";

            await _auditService.LogAsync(
                currentUserId,
                actionName,
                "ReceiptFile",
                expense.Receipt.Id.ToString(),
                actionDesc);

            var resultDto = new ReceiptFileDto
            {
                Id = expense.Receipt.Id,
                ExpenseId = expense.Receipt.ExpenseId,
                OriginalFileName = expense.Receipt.OriginalFileName,
                ContentType = expense.Receipt.ContentType,
                SizeBytes = expense.Receipt.SizeBytes,
                UploadedAtUtc = expense.Receipt.UploadedAtUtc
            };

            return ServiceResult<ReceiptFileDto>.Success(resultDto);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<ReceiptFileDto>.BadRequest(ex.Message);
        }
    }

    public async Task<ServiceResult<ExpenseDto>> DeleteReceiptAsync(int expenseId, string currentUserId, bool isAdmin)
    {
        var expense = await _expenseRepository.GetByIdWithDetailsAsync(expenseId);
        if (expense == null)
        {
            return ServiceResult<ExpenseDto>.NotFound($"Expense #{expenseId} not found.");
        }

        if (!isAdmin && expense.EmployeeId != currentUserId)
        {
            return ServiceResult<ExpenseDto>.Forbidden();
        }

        if (expense.ReimbursementStatus == ReimbursementStatuses.Paid)
        {
            return ServiceResult<ExpenseDto>.BadRequest("Cannot delete receipts for an expense that has already been reimbursed (Paid).");
        }

        if (expense.Receipt == null)
        {
            return ServiceResult<ExpenseDto>.BadRequest("Expense does not have an attached receipt.");
        }

        var originalFileName = expense.Receipt.OriginalFileName;
        var relativeKey = expense.Receipt.RelativeStorageKey;

        _receiptStorageService.DeleteReceipt(relativeKey);
        _expenseRepository.RemoveReceiptFile(expense.Receipt);
        expense.Receipt = null;

        if (expense.Status == ExpenseStatuses.Approved)
        {
            expense.Status = ExpenseStatuses.PendingFinanceReview;
            expense.ReimbursementStatus = ReimbursementStatuses.NotEligible;
        }

        await _expenseRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "DELETE_RECEIPT",
            "Expense",
            expense.Id.ToString(),
            $"Removed receipt '{originalFileName}' from expense #{expense.Id}");

        return ServiceResult<ExpenseDto>.Success(MapToDto(expense));
    }

    public async Task<ServiceResult<(FileStream Stream, string ContentType, string FileName)>> GetReceiptDownloadAsync(
        int expenseId,
        string currentUserId,
        bool isManagerOrFinanceOrAdmin)
    {
        var expense = await _expenseRepository.GetByIdWithDetailsAsync(expenseId);
        if (expense == null || expense.Receipt == null)
        {
            return ServiceResult<(FileStream Stream, string ContentType, string FileName)>.NotFound("Receipt not found for this expense.");
        }

        if (!isManagerOrFinanceOrAdmin && expense.EmployeeId != currentUserId)
        {
            return ServiceResult<(FileStream Stream, string ContentType, string FileName)>.Forbidden();
        }

        var result = _receiptStorageService.GetReceiptStream(expense.Receipt.RelativeStorageKey);
        if (result == null || result.Value.Stream == null)
        {
            return ServiceResult<(FileStream Stream, string ContentType, string FileName)>.NotFound("Receipt file is missing from local storage.");
        }

        return ServiceResult<(FileStream Stream, string ContentType, string FileName)>.Success(
            (result.Value.Stream, result.Value.ContentType, expense.Receipt.OriginalFileName));
    }

    private static ExpenseDto MapToDto(Expense e)
    {
        return new ExpenseDto
        { // mapping entity => Dto 
            Id = e.Id,
            TravelRequestId = e.TravelRequestId,
            EmployeeId = e.EmployeeId,
            EmployeeName = e.Employee?.FullName ?? string.Empty,
            Category = e.Category,
            Amount = e.Amount,
            ExpenseDate = e.ExpenseDate,
            Description = e.Description,
            Status = e.Status,
            FinanceComment = e.FinanceComment,
            ReimbursementStatus = e.ReimbursementStatus,
            CreatedAtUtc = e.CreatedAtUtc,
            ReviewedAtUtc = e.ReviewedAtUtc,
            Receipt = e.Receipt == null ? null : new ReceiptFileDto
            {
                Id = e.Receipt.Id,
                ExpenseId = e.Receipt.ExpenseId,
                OriginalFileName = e.Receipt.OriginalFileName,
                ContentType = e.Receipt.ContentType,
                SizeBytes = e.Receipt.SizeBytes,
                UploadedAtUtc = e.Receipt.UploadedAtUtc
            }
        };
    }
}
