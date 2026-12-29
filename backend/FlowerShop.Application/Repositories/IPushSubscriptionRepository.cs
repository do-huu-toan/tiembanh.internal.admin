using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface IPushSubscriptionRepository
{
    Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default);
    Task<PushSubscription?> GetByEndpointAndUserAsync(
        string endpoint,
        int userId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PushSubscription>> GetForOrderNotificationsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PushSubscription>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);
    Task AddAsync(PushSubscription subscription, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(PushSubscription subscription, CancellationToken cancellationToken = default);
    Task DeleteByEndpointsAsync(IReadOnlyCollection<string> endpoints, CancellationToken cancellationToken = default);
    Task MarkDeliveredAsync(IReadOnlyCollection<string> endpoints, DateTime sentAt, CancellationToken cancellationToken = default);
}
