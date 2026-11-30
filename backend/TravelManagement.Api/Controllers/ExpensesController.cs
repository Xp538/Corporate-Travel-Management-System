using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Services;

namespace TravelManagement.Api.Controllers;

[ApiController]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpensesController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    [HttpGet("api/travel-requests/{id}/expenses")]
    public async Task<ActionResult<IEnumerable<ExpenseDto>>> GetExpensesForRequest(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var result = await _expenseService.GetExpensesForRequestAsync(id, currentUserId, isManagerOrFinanceOrAdmin);
        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();

        return Ok(result.Data);
    }

    [HttpPost("api/travel-requests/{id}/expenses")]
    public async Task<ActionResult<ExpenseDto>> CreateExpense(int id, [FromBody] CreateExpenseDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _expenseService.CreateExpenseAsync(id, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return CreatedAtAction(nameof(GetExpenseById), new { expenseId = result.Data!.Id }, result.Data);
    }

    [HttpGet("api/expenses/{expenseId}")]
    public async Task<ActionResult<ExpenseDto>> GetExpenseById(int expenseId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var result = await _expenseService.GetExpenseByIdAsync(expenseId, currentUserId, isManagerOrFinanceOrAdmin);
        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();

        return Ok(result.Data);
    }

    [HttpPost("api/expenses/{expenseId}/finance-decision")]
    [Authorize(Roles = AppRoles.Finance)]
    public async Task<ActionResult<ExpenseDto>> FinanceDecision(int expenseId, [FromBody] ExpenseDecisionDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _expenseService.FinanceDecisionAsync(expenseId, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPut("api/expenses/{expenseId}/reimbursement-status")]
    [Authorize(Roles = AppRoles.Finance)]
    public async Task<ActionResult<ExpenseDto>> UpdateReimbursementStatus(int expenseId, [FromBody] ReimbursementStatusDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _expenseService.UpdateReimbursementStatusAsync(expenseId, currentUserId, dto);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPost("api/expenses/{expenseId}/receipt")]
    public async Task<ActionResult<ReceiptFileDto>> UploadReceipt(int expenseId, IFormFile file)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _expenseService.UploadReceiptAsync(expenseId, currentUserId, file);

        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpDelete("api/expenses/{expenseId}/receipt")]
    public async Task<ActionResult<ExpenseDto>> DeleteReceipt(int expenseId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await _expenseService.DeleteReceiptAsync(expenseId, currentUserId, isAdmin);
        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();
        if (result.IsBadRequest) return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpGet("api/expenses/{expenseId}/receipt")]
    public async Task<IActionResult> DownloadReceipt(int expenseId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isManagerOrFinanceOrAdmin = User.IsInRole(AppRoles.Manager) ||
                                        User.IsInRole(AppRoles.Finance) ||
                                        User.IsInRole(AppRoles.Admin);

        var result = await _expenseService.GetReceiptDownloadAsync(expenseId, currentUserId, isManagerOrFinanceOrAdmin);
        if (result.IsNotFound) return NotFound(new { message = result.ErrorMessage });
        if (result.IsForbidden) return Forbid();

        var (stream, contentType, fileName) = result.Data;
        return File(stream, contentType, fileName);
    }
}
