using System.ComponentModel.DataAnnotations;

namespace TravelManagement.Api.DTOs;

public class CreateExpenseDto
{
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty; // Food, Stay, Transport, Other

    [Range(0.01, double.MaxValue, ErrorMessage = "Expense amount must be greater than zero.")]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly ExpenseDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;
}

public class ReceiptFileDto
{
    public int Id { get; set; }
    public int ExpenseId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }
}

public class ExpenseDto
{
    public int Id { get; set; }
    public int TravelRequestId { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // PendingFinanceReview, Approved, Rejected
    public string? FinanceComment { get; set; }
    public string ReimbursementStatus { get; set; } = string.Empty; // NotEligible, Pending, Paid
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public ReceiptFileDto? Receipt { get; set; }
}

public class ExpenseDecisionDto
{
    [Required]
    public string Decision { get; set; } = string.Empty; // Approved or Rejected

    [MaxLength(1000)]
    public string? Comment { get; set; }
}

public class ReimbursementStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty; // Pending or Paid
}
