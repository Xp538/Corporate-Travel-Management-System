using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Data;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface IExpenseRepository
{
    Task<List<Expense>> GetExpensesByRequestIdAsync(int travelRequestId);
    Task<Expense?> GetByIdWithDetailsAsync(int expenseId);
    Task<Expense?> GetByIdAsync(int expenseId);
    Task AddExpenseAsync(Expense expense);
    Task UpdateExpenseAsync(Expense expense);
    void RemoveReceiptFile(ReceiptFile receipt);
    Task LoadEmployeeReferenceAsync(Expense expense);
    Task SaveChangesAsync();
}

public class ExpenseRepository : IExpenseRepository
{
    private readonly ApplicationDbContext _context;

    public ExpenseRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Expense>> GetExpensesByRequestIdAsync(int travelRequestId)
    {
        return await _context.Expenses
            .Include(e => e.Employee)
            .Include(e => e.Receipt)
            .Where(e => e.TravelRequestId == travelRequestId)
            .OrderByDescending(e => e.ExpenseDate)
            .ToListAsync();
    }

    public async Task<Expense?> GetByIdWithDetailsAsync(int expenseId)
    {
        return await _context.Expenses
            .Include(e => e.Employee)
            .Include(e => e.Receipt)
            .FirstOrDefaultAsync(e => e.Id == expenseId);
    }

    public async Task<Expense?> GetByIdAsync(int expenseId)
    {
        return await _context.Expenses.FindAsync(expenseId);
    }

    public async Task AddExpenseAsync(Expense expense)
    {
        await _context.Expenses.AddAsync(expense);
    }

    public Task UpdateExpenseAsync(Expense expense)
    {
        _context.Expenses.Update(expense);
        return Task.CompletedTask;
    }

    public void RemoveReceiptFile(ReceiptFile receipt)
    {
        _context.ReceiptFiles.Remove(receipt);
    }

    public async Task LoadEmployeeReferenceAsync(Expense expense)
    {
        await _context.Entry(expense).Reference(e => e.Employee).LoadAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
