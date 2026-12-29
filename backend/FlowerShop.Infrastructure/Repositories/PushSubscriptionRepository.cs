using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class PushSubscriptionRepository(
    AppDbContext dbContext) : IPushSubscriptionRepository
{
    public Task<PushSubscription?> GetByEndpointAsync(
        string endpoint,
        CancellationToken cancellationToken = default)
    {
        return dbContext.PushSubscriptions.FirstOrDefaultAsync(
            x => x.Endpoint == endpoint,
            cancellationToken);
    }

    public Task<PushSubscription?> GetByEndpointAndUserAsync(
        string endpoint,
        int userId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.PushSubscriptions.FirstOrDefaultAsync(
            x => x.Endpoint == endpoint && x.UserId == userId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<PushSubscription>> GetForOrderNotificationsAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PushSubscriptions
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x =>
                x.User != null &&
                x.User.IsActive &&
                (x.User.Role == "Admin" || x.User.ScreenPermissions.Contains("orders")))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PushSubscription>> GetByUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PushSubscriptions
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        PushSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        dbContext.PushSubscriptions.Add(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        PushSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        dbContext.PushSubscriptions.Remove(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteByEndpointsAsync(
        IReadOnlyCollection<string> endpoints,
        CancellationToken cancellationToken = default)
    {
        var subscriptions = await dbContext.PushSubscriptions
            .Where(x => endpoints.Contains(x.Endpoint))
            .ToListAsync(cancellationToken);
        if (subscriptions.Count == 0)
        {
            return;
        }

        dbContext.PushSubscriptions.RemoveRange(subscriptions);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task MarkDeliveredAsync(
        IReadOnlyCollection<string> endpoints,
        DateTime sentAt,
        CancellationToken cancellationToken = default)
    {
        return dbContext.PushSubscriptions
            .Where(x => endpoints.Contains(x.Endpoint))
            .ExecuteUpdateAsync(
                updates => updates
                    .SetProperty(x => x.LastNotificationSentAt, sentAt)
                    .SetProperty(x => x.UpdatedAt, sentAt),
                cancellationToken);
    }
}
