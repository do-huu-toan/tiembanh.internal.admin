using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public sealed record AttendanceQuery(
    string? Keyword,
    int? EmployeeId,
    DateTime? FromDate,
    DateTime? ToDate,
    int Page,
    int PageSize,
    string? SortBy,
    string? SortDirection);

public sealed record AttendancePage(
    IReadOnlyList<Attendance> Items,
    int Total);

public sealed record ProductPage(
    IReadOnlyList<Product> Items,
    int Total);

public sealed record CashTransactionPage(
    IReadOnlyList<CashTransaction> Items,
    int Total);

public sealed record CashTransactionTagTotal(
    int? TagId,
    string? Name,
    string? Color,
    decimal Amount,
    int Count);

public sealed record OrderPage(
    IReadOnlyList<Order> Items,
    int Total);

public sealed record OrderQuery(
    string? Keyword,
    string? Status,
    DateTime? CreatedDate,
    DateTime? DeliveryDate,
    DateTime? CreatedFrom,
    DateTime? CreatedTo,
    DateTime? DeliveryFrom,
    DateTime? DeliveryTo,
    DateTime? UpdatedFrom,
    DateTime? UpdatedTo,
    string? DeliveryType = null);

public sealed record OrderPeriodMetrics(
    int TotalOrders,
    int PendingApprovalOrders,
    int CreatedOrders,
    int ProcessingOrders,
    int DeliveredOrders,
    int CompletedOrders,
    int CancelledOrders);

public sealed record RevenueDataPoint(DateTime Date, decimal Revenue);
