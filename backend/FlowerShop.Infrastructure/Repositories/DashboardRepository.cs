using FlowerShop.Application.Repositories;
using FlowerShop.Application.Common;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class DashboardRepository(AppDbContext dbContext) : IDashboardRepository
{
    public async Task<OrderPeriodMetrics> GetOrderPeriodMetricsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var orders = dbContext.Orders.AsNoTracking();
        return new OrderPeriodMetrics(
            await orders.CountAsync(
                x => x.DeliveryTime.HasValue &&
                     x.DeliveryTime.Value >= from &&
                     x.DeliveryTime.Value < to,
                cancellationToken),
            await CountByStatusAsync("PENDING_APPROVAL", from, to, cancellationToken),
            await CountByStatusAsync("CREATED", from, to, cancellationToken),
            await CountByStatusAsync("PROCESSING", from, to, cancellationToken),
            await CountByStatusAsync("DELIVERED", from, to, cancellationToken),
            await CountByStatusAsync("COMPLETED", from, to, cancellationToken),
            await CountByStatusAsync("CANCELLED", from, to, cancellationToken));
    }

    public Task<int> CountDeliverableOrdersAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Orders.AsNoTracking().CountAsync(
            x => x.DeliveryTime.HasValue &&
                 x.DeliveryTime.Value >= from &&
                 x.DeliveryTime.Value < to &&
                 x.Status != "COMPLETED" &&
                 x.Status != "CANCELLED",
            cancellationToken);
    }

    public async Task<decimal> SumCompletedOrderRevenueAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var values = await dbContext.Orders
            .AsNoTracking()
            .Where(x =>
                x.Status == "COMPLETED" &&
                x.DeliveryTime.HasValue &&
                x.DeliveryTime.Value >= from &&
                x.DeliveryTime.Value < to)
            .Select(x => x.TotalPaidAmount)
            .ToListAsync(cancellationToken);
        return values.Sum();
    }

    public async Task<decimal> SumCashTransactionsAsync(
        string type,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = BusinessTime.GetVietnamDayStartUtc(from);
        var toUtc = BusinessTime.GetVietnamDayStartUtc(to);
        var values = await dbContext.CashTransactions
            .AsNoTracking()
            .Where(x =>
                x.Type == type &&
                x.TransactionDate >= fromUtc &&
                x.TransactionDate < toUtc)
            .Select(x => x.Amount)
            .ToListAsync(cancellationToken);
        return values.Sum();
    }

    public async Task<IReadOnlyList<RevenueDataPoint>> GetRevenueChartAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var orders = await dbContext.Orders
            .AsNoTracking()
            .Where(x =>
                x.Status == "COMPLETED" &&
                x.DeliveryTime.HasValue &&
                x.DeliveryTime.Value >= from &&
                x.DeliveryTime.Value < to)
            .Select(x => new
            {
                DeliveryDate = x.DeliveryTime!.Value,
                x.TotalPaidAmount
            })
            .ToListAsync(cancellationToken);

        return orders
            .GroupBy(x => x.DeliveryDate.Date)
            .Select(x => new RevenueDataPoint(x.Key, x.Sum(order => order.TotalPaidAmount)))
            .OrderBy(x => x.Date)
            .ToList();
    }

    private Task<int> CountByStatusAsync(
        string status,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        return dbContext.Orders.AsNoTracking().CountAsync(
            x => x.Status == status &&
                 x.DeliveryTime.HasValue &&
                 x.DeliveryTime.Value >= from &&
                 x.DeliveryTime.Value < to,
            cancellationToken);
    }
}
