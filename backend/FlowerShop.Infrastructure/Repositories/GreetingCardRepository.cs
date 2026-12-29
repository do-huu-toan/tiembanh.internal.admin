using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class GreetingCardRepository(AppDbContext dbContext) : IGreetingCardRepository
{
    public async Task<(IReadOnlyList<GreetingCard> Items, int Total)> GetPageAsync(
        string? keyword,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.GreetingCards.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalized = keyword.Trim().ToLower();
            query = query.Where(card => card.SenderName.ToLower().Contains(normalized) ||
                                        card.RecipientName.ToLower().Contains(normalized) ||
                                        card.Message.ToLower().Contains(normalized));
        }

        if (!string.IsNullOrWhiteSpace(status) && status != "All")
        {
            var now = DateTime.UtcNow;
            query = status == "Expired"
                ? query.Where(card => card.Status == "Active" && card.ExpiresAtUtc.HasValue && card.ExpiresAtUtc <= now)
                : status == "Active"
                    ? query.Where(card => card.Status == "Active" &&
                                          (!card.ExpiresAtUtc.HasValue || card.ExpiresAtUtc > now))
                    : query.Where(card => card.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(card => card.CreatedAtUtc)
            .ThenByDescending(card => card.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<GreetingCard?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.GreetingCards.FirstOrDefaultAsync(card => card.Id == id, cancellationToken);

    public Task<GreetingCard?> GetActiveByTokenAsync(
        string token,
        DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        dbContext.GreetingCards.FirstOrDefaultAsync(
            card => card.PublicToken == token && card.Status == "Active" &&
                    (!card.ExpiresAtUtc.HasValue || card.ExpiresAtUtc > nowUtc),
            cancellationToken);

    public Task<bool> OrderExistsAsync(int orderId, CancellationToken cancellationToken = default) =>
        dbContext.Orders.AnyAsync(order => order.Id == orderId, cancellationToken);

    public async Task AddAsync(GreetingCard card, CancellationToken cancellationToken = default)
    {
        dbContext.GreetingCards.Add(card);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
