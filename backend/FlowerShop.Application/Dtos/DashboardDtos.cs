namespace FlowerShop.Application.Dtos;

public sealed record DashboardPeriodResponse(
    string Key,
    string Title,
    string From,
    string To,
    int TotalOrders,
    int PendingApprovalOrders,
    int CreatedOrders,
    int ProcessingOrders,
    int DeliveredOrders,
    int CompletedOrders,
    int CancelledOrders);

public sealed record DashboardMonthResponse(
    string Key,
    string Title,
    string From,
    string To,
    int TotalOrders,
    int PendingApprovalOrders,
    int CreatedOrders,
    int ProcessingOrders,
    int DeliveredOrders,
    int CompletedOrders,
    int CancelledOrders,
    decimal? TotalRevenue,
    decimal? TotalIncome,
    decimal? TotalExpense,
    decimal? EstimatedProfit,
    bool CanViewFinance);

public sealed record DashboardOperationResponse(
    string Title,
    string From,
    string To,
    int Count);

public sealed record DashboardOperationsResponse(
    DashboardOperationResponse DeliveryToday,
    DashboardOperationResponse DueSoon);

public sealed record DashboardSummaryResponse(
    IReadOnlyList<DashboardPeriodResponse> Periods,
    DashboardPeriodResponse Today,
    DashboardPeriodResponse Week,
    DashboardMonthResponse Month,
    DashboardOperationsResponse Operations);

public sealed record RevenueChartResponse(DateTime Date, decimal Revenue);

public sealed record DashboardReportFile(
    string FileName,
    string ContentType,
    byte[] Content);

public sealed record DashboardCashTransactionReportRow(
    int Id,
    string Type,
    string Category,
    decimal Amount,
    string? Description,
    DateTime TransactionDate);

public sealed record DashboardCompletedOrderReportRow(
    int Id,
    string OrderCode,
    string CustomerName,
    string? CustomerPhone,
    decimal TotalPaidAmount,
    DateTime DeliveryTime);
