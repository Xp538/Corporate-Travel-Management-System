namespace TravelManagement.Api.Entities;

public static class AppRoles
{
    public const string Employee = "Employee";
    public const string Manager = "Manager";
    public const string Finance = "Finance";
    public const string Admin = "Admin";

    public static readonly string[] AllRoles = [Employee, Manager, Finance, Admin];
}

public static class RequestStatuses
{
    public const string Draft = "Draft";
    public const string PendingManagerApproval = "PendingManagerApproval";
    public const string RejectedByManager = "RejectedByManager";
    public const string PendingFinanceApproval = "PendingFinanceApproval";
    public const string RejectedByFinance = "RejectedByFinance";
    public const string Approved = "Approved";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";

    public static readonly string[] AllStatuses =
    [
        Draft,
        PendingManagerApproval,
        RejectedByManager,
        PendingFinanceApproval,
        RejectedByFinance,
        Approved,
        Cancelled,
        Completed
    ];
}

public static class ApprovalStages
{
    public const string Manager = "Manager";
    public const string Finance = "Finance";
}

public static class ApprovalDecisions
{
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class ExpenseCategories
{
    public const string Food = "Food";
    public const string Stay = "Stay";
    public const string Transport = "Transport";
    public const string Other = "Other";

    public static readonly string[] AllCategories = [Food, Stay, Transport, Other];
}

public static class ExpenseStatuses
{
    public const string PendingFinanceReview = "PendingFinanceReview";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class ReimbursementStatuses
{
    public const string NotEligible = "NotEligible";
    public const string Pending = "Pending";
    public const string Paid = "Paid";
}

public static class TravelClasses
{
    public const string Economy = "Economy";
    public const string PremiumEconomy = "PremiumEconomy";
    public const string Business = "Business";
    public const string First = "First";

    public static readonly string[] AllClasses = [Economy, PremiumEconomy, Business, First];
}
