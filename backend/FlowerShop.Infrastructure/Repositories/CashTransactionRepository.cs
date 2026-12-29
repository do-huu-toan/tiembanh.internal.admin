using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class CashTransactionRepository(
    AppDbContext dbContext) : ICashTransactionRepository
{
    public async Task<IReadOnlyList<CashTransaction>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        CancellationToken cancellationToken = default)
    {
        return await BuildListQuery(fromDate, toDate, type)
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<CashTransactionPage> GetPageAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = BuildListQuery(fromDate, toDate, type);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new CashTransactionPage(rows, total);
    }

    private IQueryable<CashTransaction> BuildListQuery(
        DateTime? fromDate,
        DateTime? toDate,
        string? type)
    {
        var query = dbContext.CashTransactions.AsNoTracking().AsQueryable();
        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(x => x.TransactionDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.Date.AddDays(1);
            query = query.Where(x => x.TransactionDate < to);
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(x => x.Type == type);
        }

        return query;
    }

    public Task<CashTransaction?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.CashTransactions.FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
    }

    public async Task AddAsync(
        CashTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        dbContext.CashTransactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(
        CashTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        CashTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        dbContext.CashTransactions.Remove(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
