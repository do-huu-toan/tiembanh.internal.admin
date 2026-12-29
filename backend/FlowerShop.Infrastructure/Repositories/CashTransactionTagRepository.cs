using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class CashTransactionTagRepository(AppDbContext dbContext) : ICashTransactionTagRepository
{
    public async Task<IReadOnlyList<CashTransactionTag>> GetAllAsync(
        string? type, CancellationToken cancellationToken = default)
    {
        var query = dbContext.CashTransactionTags.AsNoTracking().Where(x => !x.IsDeleted);
        if (type is not null)
            query = query.Where(x => x.Type == type);
        return await query.OrderBy(x => x.Type).ThenBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public Task<CashTransactionTag?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.CashTransactionTags.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<bool> TryAddAsync(CashTransactionTag tag, CancellationToken cancellationToken = default)
    {
        dbContext.CashTransactionTags.Add(tag);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(tag).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> TryUpdateAsync(
        CashTransactionTag tag, string name, string nameKey, string color,
        CancellationToken cancellationToken = default)
    {
        var oldName = tag.Name;
        var oldNameKey = tag.NameKey;
        var oldColor = tag.Color;
        tag.Name = name;
        tag.NameKey = nameKey;
        tag.Color = color;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            tag.Name = oldName;
            tag.NameKey = oldNameKey;
            tag.Color = oldColor;
            return false;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<bool> TryDeleteAsync(CashTransactionTag tag, CancellationToken cancellationToken = default)
    {
        dbContext.CashTransactionTags.Remove(tag);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            dbContext.Entry(tag).State = EntityState.Unchanged;
            return false;
        }
    }

}
