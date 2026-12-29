using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface IGreetingCardRepository
{
    Task<(IReadOnlyList<GreetingCard> Items, int Total)> GetPageAsync(
        string? keyword,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<GreetingCard?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<GreetingCard?> GetActiveByTokenAsync(string token, DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<bool> OrderExistsAsync(int orderId, CancellationToken cancellationToken = default);
    Task AddAsync(GreetingCard card, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
