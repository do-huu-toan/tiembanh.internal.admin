using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface IOrderRepository
{
    Task<IReadOnlyList<Order>> GetAllAsync(OrderQuery query, CancellationToken cancellationToken = default);
    Task<OrderPage> GetPageAsync(
        OrderQuery query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<Order?> GetDetailAsync(int id, bool trackChanges, CancellationToken cancellationToken = default);
    Task<Order?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default);
    Task<Order?> GetLockedAsync(int id, CancellationToken cancellationToken = default);
    Task<Order?> GetWithAdjustmentsAsync(int id, CancellationToken cancellationToken = default);
    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderImage?> GetImageAsync(int orderId, int imageId, CancellationToken cancellationToken = default);
    Task<string?> GetLatestOrderCodeAsync(string prefix, CancellationToken cancellationToken = default);
    Task<bool> TryAddAsync(
        Order order,
        int attempt,
        int maxAttempts,
        CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(Order order, CancellationToken cancellationToken = default);
    Task AddImagesAsync(IEnumerable<OrderImage> images, CancellationToken cancellationToken = default);
    Task AddLogAsync(OrderLog log, CancellationToken cancellationToken = default);
    Task AddAdjustmentAsync(
        OrderCompletionPaymentAdjustmentRequest request,
        CancellationToken cancellationToken = default);
    Task DeleteImageAsync(OrderImage image, CancellationToken cancellationToken = default);
    void ReplaceItems(Order order, IReadOnlyCollection<OrderItem> items);
}
