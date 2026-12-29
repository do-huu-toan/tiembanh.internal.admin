using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class OrderRepository(
    AppDbContext dbContext,
    ILogger<OrderRepository> logger) : IOrderRepository
{
    public async Task<IReadOnlyList<Order>> GetAllAsync(
        OrderQuery request,
        CancellationToken cancellationToken = default)
    {
        return await ApplyListSort(BuildListQuery(request))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderPage> GetPageAsync(
        OrderQuery request,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = BuildListQuery(request);
        var total = await query.CountAsync(cancellationToken);
        var rows = await ApplyListSort(query)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new OrderPage(rows, total);
    }

    private IQueryable<Order> BuildListQuery(OrderQuery request)
    {
        var query = dbContext.Orders
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Items)
            .Include(x => x.Images)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            query = query.Where(x =>
                x.OrderCode.Contains(keyword) ||
                x.OrderSource.Contains(keyword) ||
                x.CustomerName.Contains(keyword) ||
                (x.CustomerPhone != null && x.CustomerPhone.Contains(keyword)));
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(x => x.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.DeliveryType))
        {
            var deliveryType = request.DeliveryType.Trim();
            query = deliveryType == "NONE"
                ? query.Where(x => x.DeliveryType == null)
                : query.Where(x => x.DeliveryType == deliveryType);
        }

        if (request.CreatedDate.HasValue)
        {
            var from = request.CreatedDate.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(x => x.CreatedAt >= from && x.CreatedAt < to);
        }

        if (request.CreatedFrom.HasValue)
        {
            var from = request.CreatedFrom.Value.Date;
            query = query.Where(x => x.CreatedAt >= from);
        }

        if (request.CreatedTo.HasValue)
        {
            var to = request.CreatedTo.Value.Date.AddDays(1);
            query = query.Where(x => x.CreatedAt < to);
        }

        if (request.DeliveryDate.HasValue)
        {
            var from = request.DeliveryDate.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(x =>
                x.DeliveryTime.HasValue &&
                x.DeliveryTime.Value >= from &&
                x.DeliveryTime.Value < to);
        }

        if (request.DeliveryFrom.HasValue)
        {
            var from = request.DeliveryFrom.Value.Date;
            query = query.Where(x =>
                x.DeliveryTime.HasValue &&
                x.DeliveryTime.Value >= from);
        }

        if (request.DeliveryTo.HasValue)
        {
            var to = request.DeliveryTo.Value.Date.AddDays(1);
            query = query.Where(x =>
                x.DeliveryTime.HasValue &&
                x.DeliveryTime.Value < to);
        }

        if (request.UpdatedFrom.HasValue)
        {
            var from = request.UpdatedFrom.Value.Date;
            query = query.Where(x => x.UpdatedAt >= from);
        }

        if (request.UpdatedTo.HasValue)
        {
            var to = request.UpdatedTo.Value.Date.AddDays(1);
            query = query.Where(x => x.UpdatedAt < to);
        }

        return query;
    }

    private static IOrderedQueryable<Order> ApplyListSort(IQueryable<Order> query)
    {
        return query
            .OrderByDescending(x => x.DeliveryTime.HasValue)
            .ThenByDescending(x => x.DeliveryTime)
            .ThenByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id);
    }

    public Task<Order?> GetDetailAsync(
        int id,
        bool trackChanges,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Orders
            .AsSplitQuery()
            .Include(x => x.Items)
            .Include(x => x.Images)
            .Include(x => x.Logs.OrderByDescending(log => log.CreatedAt))
            .Include(x => x.CompletionPaymentAdjustmentRequests
                .OrderByDescending(request => request.CreatedAt));

        return trackChanges
            ? query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            : query.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Order?> GetForUpdateAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var order = await GetLockedAsync(id, cancellationToken);
        if (order is not null)
        {
            await dbContext.Entry(order).Collection(x => x.Items).LoadAsync(cancellationToken);
        }
        return order;
    }

    public async Task<Order?> GetLockedAsync(int id, CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.Orders
            .FromSqlInterpolated($"SELECT * FROM \"Orders\" WHERE \"Id\" = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    public Task<Order?> GetWithAdjustmentsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Orders
            .Include(x => x.CompletionPaymentAdjustmentRequests)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return dbContext.Orders.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<OrderImage?> GetImageAsync(
        int orderId,
        int imageId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.OrderImages.FirstOrDefaultAsync(
            x => x.OrderId == orderId && x.Id == imageId,
            cancellationToken);
    }

    public Task<string?> GetLatestOrderCodeAsync(
        string prefix,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Orders
            .AsNoTracking()
            .Where(x => x.OrderCode.StartsWith(prefix))
            .OrderByDescending(x => x.OrderCode)
            .Select(x => x.OrderCode)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> TryAddAsync(
        Order order,
        int attempt,
        int maxAttempts,
        CancellationToken cancellationToken = default)
    {
        dbContext.Orders.Add(order);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsOrderCodeUniqueViolation(exception))
        {
            logger.LogWarning(
                exception,
                "Order code collision detected on save Attempt={Attempt}/{MaxAttempts} OrderCode={OrderCode}",
                attempt,
                maxAttempts,
                order.OrderCode);
            dbContext.ChangeTracker.Clear();
            return false;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Order order, CancellationToken cancellationToken = default)
    {
        dbContext.Orders.Remove(order);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task AddImagesAsync(
        IEnumerable<OrderImage> images,
        CancellationToken cancellationToken = default)
    {
        dbContext.OrderImages.AddRange(images);
        return Task.CompletedTask;
    }

    public Task AddLogAsync(
        OrderLog log,
        CancellationToken cancellationToken = default)
    {
        dbContext.OrderLogs.Add(log);
        return Task.CompletedTask;
    }

    public Task AddAdjustmentAsync(
        OrderCompletionPaymentAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        dbContext.OrderCompletionPaymentAdjustmentRequests.Add(request);
        return Task.CompletedTask;
    }

    public Task DeleteImageAsync(
        OrderImage image,
        CancellationToken cancellationToken = default)
    {
        dbContext.OrderImages.Remove(image);
        return Task.CompletedTask;
    }

    public void ReplaceItems(Order order, IReadOnlyCollection<OrderItem> items)
    {
        dbContext.OrderItems.RemoveRange(order.Items);
        order.Items = items.ToList();
    }

    private static bool IsOrderCodeUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException &&
               postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
               string.Equals(postgresException.ConstraintName, "IX_Orders_OrderCode", StringComparison.Ordinal);
    }
}
