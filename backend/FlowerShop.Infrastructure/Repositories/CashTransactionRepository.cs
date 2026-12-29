using FlowerShop.Application.Repositories;
using FlowerShop.Application.Common;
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
        IReadOnlyList<int>? tagIds,
        CancellationToken cancellationToken = default)
    {
        return await BuildListQuery(fromDate, toDate, type, tagIds)
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<CashTransactionPage> GetPageAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        IReadOnlyList<int>? tagIds,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = BuildListQuery(fromDate, toDate, type, tagIds);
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
        string? type,
        IReadOnlyList<int>? tagIds)
    {
        var query = dbContext.CashTransactions.AsNoTracking().Include(x => x.Tag).AsQueryable();
        if (fromDate.HasValue)
        {
            var from = BusinessTime.GetVietnamDayStartUtc(fromDate.Value);
            query = query.Where(x => x.TransactionDate >= from);
        }

        if (toDate.HasValue)
        {
            var to = BusinessTime.GetVietnamDayStartUtc(toDate.Value.Date.AddDays(1));
            query = query.Where(x => x.TransactionDate < to);
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(x => x.Type == type);
        }

        if (tagIds is { Count: > 0 })
        {
            var ids = tagIds.Distinct().ToArray();
            query = query.Where(x => x.TagId.HasValue && ids.Contains(x.TagId.Value));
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

    public Task<CashTransaction?> GetWithTagAsync(
        int id, CancellationToken cancellationToken = default) =>
        dbContext.CashTransactions.AsNoTracking().Include(x => x.Tag)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<CashTransactionTagTotal>> GetTagTotalsAsync(
        string type, DateTime fromDate, DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        var from = BusinessTime.GetVietnamDayStartUtc(fromDate);
        var to = BusinessTime.GetVietnamDayStartUtc(toDate);
        var totals = await dbContext.CashTransactions.AsNoTracking()
            .Where(x => x.Type == type && x.TransactionDate >= from && x.TransactionDate < to)
            .GroupBy(x => x.TagId)
            .Select(group => new { TagId = group.Key, Amount = group.Sum(x => x.Amount), Count = group.Count() })
            .ToListAsync(cancellationToken);
        var tagIds = totals.Where(x => x.TagId.HasValue).Select(x => x.TagId!.Value).ToArray();
        var tags = await dbContext.CashTransactionTags.AsNoTracking()
            .Where(x => tagIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        return totals.Select(x =>
        {
            var tag = x.TagId.HasValue && tags.TryGetValue(x.TagId.Value, out var value) ? value : null;
            var name = tag is null ? null : tag.IsDeleted ? $"{tag.Name} (đã xóa)" : tag.Name;
            return new CashTransactionTagTotal(x.TagId, name, tag?.Color, x.Amount, x.Count);
        }).ToList();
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
