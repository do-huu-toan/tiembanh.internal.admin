namespace FlowerShop.Application.Repositories;

public interface IDashboardRepository
{
    Task<OrderPeriodMetrics> GetOrderPeriodMetricsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    Task<int> CountDeliverableOrdersAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    Task<decimal> SumCompletedOrderRevenueAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    Task<decimal> SumCashTransactionsAsync(
        string type,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RevenueDataPoint>> GetRevenueChartAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);
}
