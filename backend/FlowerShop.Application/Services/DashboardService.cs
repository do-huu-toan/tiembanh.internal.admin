using FlowerShop.Application.Common;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;

namespace FlowerShop.Application.Services;

public sealed class DashboardService(
    IDashboardRepository dashboardRepository,
    IOrderRepository orderRepository,
    ICashTransactionRepository cashTransactionRepository,
    IDashboardReportExporter dashboardReportExporter) : IDashboardService
{
    public async Task<DashboardSummaryResponse> GetSummaryAsync(
        bool canViewFinance,
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        var today = BusinessTime.GetVietnamToday();
        var startOfWeek = today.AddDays(
            -(int)today.DayOfWeek + (today.DayOfWeek == DayOfWeek.Sunday ? -6 : 1));
        var startOfMonth = new DateTime(today.Year, today.Month, 1);
        var nextDay = today.AddDays(1);
        var nextWeek = startOfWeek.AddDays(7);
        var nextMonth = startOfMonth.AddMonths(1);
        var dueSoonFrom = nextDay;
        var dueSoonTo = today.AddDays(4);

        var todayStats = await BuildPeriodAsync(
            "today", "Hôm nay", today, nextDay, cancellationToken);
        var weekStats = await BuildPeriodAsync(
            "week", "Tuần này", startOfWeek, nextWeek, cancellationToken);
        var monthStats = await BuildPeriodAsync(
            "month", "Tháng này", startOfMonth, nextMonth, cancellationToken);

        var deliveryTodayOrders = await dashboardRepository.CountDeliverableOrdersAsync(
            today, nextDay, cancellationToken);
        var dueSoonOrders = await dashboardRepository.CountDeliverableOrdersAsync(
            dueSoonFrom, dueSoonTo, cancellationToken);
        var reportMonth = ResolveReportMonth(year, month, today);
        var nextReportMonth = reportMonth.AddMonths(1);

        decimal? revenueThisMonth = null;
        decimal? incomeThisMonth = null;
        decimal? expenseThisMonth = null;
        decimal? estimatedProfit = null;
        if (canViewFinance)
        {
            revenueThisMonth = await dashboardRepository.SumCompletedOrderRevenueAsync(
                reportMonth, nextReportMonth, cancellationToken);
            incomeThisMonth = await dashboardRepository.SumCashTransactionsAsync(
                "INCOME", reportMonth, nextReportMonth, cancellationToken);
            expenseThisMonth = await dashboardRepository.SumCashTransactionsAsync(
                "EXPENSE", reportMonth, nextReportMonth, cancellationToken);
            estimatedProfit = revenueThisMonth + incomeThisMonth - expenseThisMonth;
        }

        var reportMonthStats = await BuildPeriodAsync(
            "month",
            $"Tháng {reportMonth:MM/yyyy}",
            reportMonth,
            nextReportMonth,
            cancellationToken);

        var reportMonthResponse = new DashboardMonthResponse(
            reportMonthStats.Key,
            reportMonthStats.Title,
            reportMonthStats.From,
            reportMonthStats.To,
            reportMonthStats.TotalOrders,
            reportMonthStats.PendingApprovalOrders,
            reportMonthStats.CreatedOrders,
            reportMonthStats.ProcessingOrders,
            reportMonthStats.DeliveredOrders,
            reportMonthStats.CompletedOrders,
            reportMonthStats.CancelledOrders,
            revenueThisMonth,
            incomeThisMonth,
            expenseThisMonth,
            estimatedProfit,
            canViewFinance);

        return new DashboardSummaryResponse(
            [todayStats, weekStats, monthStats],
            todayStats,
            weekStats,
            reportMonthResponse,
            new DashboardOperationsResponse(
                new DashboardOperationResponse(
                    "Cần giao hôm nay",
                    today.ToString("yyyy-MM-dd"),
                    today.ToString("yyyy-MM-dd"),
                    deliveryTodayOrders),
                new DashboardOperationResponse(
                    "Sắp đến hạn",
                    dueSoonFrom.ToString("yyyy-MM-dd"),
                    dueSoonTo.AddDays(-1).ToString("yyyy-MM-dd"),
                    dueSoonOrders)));
    }

    public async Task<IReadOnlyList<RevenueChartResponse>> GetRevenueChartAsync(
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        var now = BusinessTime.GetVietnamToday();
        var start = ResolveReportMonth(year, month, now);
        var end = start.AddMonths(1);
        var points = await dashboardRepository.GetRevenueChartAsync(start, end, cancellationToken);
        return points
            .Select(x => new RevenueChartResponse(x.Date, x.Revenue))
            .ToList();
    }

    public async Task<DashboardReportFile> ExportMonthlyReportAsync(
        bool canViewFinance,
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        var summary = await GetSummaryAsync(canViewFinance, year, month, cancellationToken);
        var chart = await GetRevenueChartAsync(year, month, cancellationToken);
        var completedOrders = await GetCompletedOrderReportRowsAsync(summary.Month, cancellationToken);
        var cashTransactions = canViewFinance
            ? await GetCashTransactionReportRowsAsync(summary.Month, cancellationToken)
            : [];

        return await dashboardReportExporter.ExportMonthlyReportAsync(
            summary.Month,
            chart,
            completedOrders,
            cashTransactions,
            cancellationToken);
    }

    private async Task<IReadOnlyList<DashboardCompletedOrderReportRow>> GetCompletedOrderReportRowsAsync(
        DashboardMonthResponse month,
        CancellationToken cancellationToken)
    {
        var from = DateTime.Parse(month.From);
        var to = DateTime.Parse(month.To);
        var orders = await orderRepository.GetAllAsync(
            new OrderQuery(
                null,
                "COMPLETED",
                null,
                null,
                null,
                null,
                from,
                to,
                null,
                null),
            cancellationToken);

        return orders
            .Where(x => x.DeliveryTime.HasValue)
            .Select(x => new DashboardCompletedOrderReportRow(
                x.Id,
                x.OrderCode,
                x.CustomerName,
                x.CustomerPhone,
                x.TotalPaidAmount,
                x.DeliveryTime!.Value))
            .ToList();
    }

    private async Task<IReadOnlyList<DashboardCashTransactionReportRow>> GetCashTransactionReportRowsAsync(
        DashboardMonthResponse month,
        CancellationToken cancellationToken)
    {
        var from = DateTime.Parse(month.From);
        var to = DateTime.Parse(month.To);
        var transactions = await cashTransactionRepository.GetAllAsync(
            from,
            to,
            null,
            null,
            cancellationToken);

        return transactions
            .Select(x => new DashboardCashTransactionReportRow(
                x.Id,
                x.Type,
                x.Category,
                x.Amount,
                x.Description,
                x.TransactionDate))
            .ToList();
    }

    private async Task<DashboardPeriodResponse> BuildPeriodAsync(
        string key,
        string title,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var metrics = await dashboardRepository.GetOrderPeriodMetricsAsync(
            from, to, cancellationToken);

        return new DashboardPeriodResponse(
            key,
            title,
            from.ToString("yyyy-MM-dd"),
            to.AddDays(-1).ToString("yyyy-MM-dd"),
            metrics.TotalOrders,
            metrics.PendingApprovalOrders,
            metrics.CreatedOrders,
            metrics.ProcessingOrders,
            metrics.DeliveredOrders,
            metrics.CompletedOrders,
            metrics.CancelledOrders);
    }

    private static DateTime ResolveReportMonth(int? year, int? month, DateTime fallback)
    {
        if (!year.HasValue ||
            !month.HasValue ||
            year.Value is < 1 or > 9999 ||
            month.Value is < 1 or > 12)
        {
            return new DateTime(fallback.Year, fallback.Month, 1);
        }

        return new DateTime(year.Value, month.Value, 1);
    }
}
