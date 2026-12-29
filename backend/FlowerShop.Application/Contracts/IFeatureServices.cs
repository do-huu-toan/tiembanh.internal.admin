using FlowerShop.Application.Dtos;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Contracts;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<CurrentUserResponse?> GetCurrentUserAsync(string username, CancellationToken cancellationToken = default);
    Task<bool> IsActiveUserAsync(int userId, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApplicationResult<UserResponse>> CreateAsync(
        UserCreateRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<UserResponse>> UpdateAsync(
        int id,
        UserUpdateRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<bool>> DeleteAsync(
        int id,
        string? currentUsername,
        CancellationToken cancellationToken = default);
}

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerResponse>> GetAllAsync(
        string? keyword,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<CustomerResponse>> CreateAsync(
        CustomerUpsertRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<CustomerResponse>> UpdateAsync(
        int id,
        CustomerUpsertRequest request,
        CancellationToken cancellationToken = default);
}

public interface ICashTransactionService
{
    Task<IReadOnlyList<CashTransaction>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        IReadOnlyList<int>? tagIds,
        CancellationToken cancellationToken = default);
    Task<PagedResponse<CashTransaction>> GetPageAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        IReadOnlyList<int>? tagIds,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<CashTransaction>> CreateAsync(
        CashTransactionUpsertRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<CashTransaction>> UpdateAsync(
        int id,
        CashTransactionUpsertRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<ApplicationResult<CashTransactionTagSummaryResponse>> GetTagSummaryAsync(
        int? year,
        int? month,
        string? type,
        CancellationToken cancellationToken = default);
}

public interface ICashTransactionTagService
{
    Task<IReadOnlyList<CashTransactionTagResponse>> GetAllAsync(
        string? type,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<CashTransactionTagResponse>> CreateAsync(
        CashTransactionTagCreateRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<CashTransactionTagResponse>> UpdateColorAsync(
        int id,
        CashTransactionTagColorRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<CashTransactionTagResponse>> UpdateAsync(
        int id,
        CashTransactionTagUpdateRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IAttendanceService
{
    Task<AttendanceListResponse> GetAllAsync(
        string? keyword,
        int? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize,
        string? sortBy,
        string? sortDirection,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<IReadOnlyList<AttendanceMonthlyReportResponse>>> GetMonthlyReportAsync(
        int month,
        int year,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<AttendanceResponse>> CreateAsync(
        AttendanceUpsertRequest request,
        bool isStaff,
        int? currentUserId,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<AttendanceResponse>> UpdateAsync(
        int id,
        AttendanceUpdateRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(
        bool canViewFinance,
        int? year,
        int? month,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RevenueChartResponse>> GetRevenueChartAsync(
        int? year,
        int? month,
        CancellationToken cancellationToken = default);
    Task<DashboardReportFile> ExportMonthlyReportAsync(
        bool canViewFinance,
        int? year,
        int? month,
        CancellationToken cancellationToken = default);
}

public interface IDashboardReportExporter
{
    Task<DashboardReportFile> ExportMonthlyReportAsync(
        DashboardMonthResponse month,
        IReadOnlyList<RevenueChartResponse> revenueChart,
        IReadOnlyList<DashboardCompletedOrderReportRow> completedOrders,
        IReadOnlyList<DashboardCashTransactionReportRow> cashTransactions,
        CancellationToken cancellationToken = default);
}

public interface IProductService
{
    Task<IReadOnlyList<ProductResponse>> GetAllAsync(
        string? keyword,
        bool includeInactive,
        CancellationToken cancellationToken = default);
    Task<PagedResponse<ProductResponse>> GetPageAsync(
        string? keyword,
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<ProductResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<ProductResponse>> CreateAsync(
        ProductUpsertRequest request,
        IReadOnlyList<UploadedFile> images,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<ProductResponse>> UpdateAsync(
        int id,
        ProductUpsertRequest request,
        IReadOnlyList<UploadedFile> images,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<ProductResponse>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<string>> DeleteImageAsync(
        int productId,
        int imageId,
        CancellationToken cancellationToken = default);
}

public interface IPushSubscriptionService
{
    Task<ApplicationResult<bool>> SaveAsync(
        int userId,
        string? userAgent,
        SavePushSubscriptionRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<bool>> DeleteAsync(
        int userId,
        DeletePushSubscriptionRequest request,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<WebPushDeliveryResult>> SendTestAsync(
        int userId,
        TestPushNotificationRequest? request,
        CancellationToken cancellationToken = default);
}

public interface IImageMigrationService
{
    Task<ImageMigrationResult> MigrateMissingThumbnailsAsync(
        int batchSize = 100,
        CancellationToken cancellationToken = default);
}

public sealed record ImageMigrationResult(
    int Total,
    int Processed,
    int Success,
    int Failed,
    int Skipped);

public interface IOrderService
{
    Task<IReadOnlyList<OrderListResponse>> GetAllAsync(
        OrderListQuery query,
        CancellationToken cancellationToken = default);
    Task<PagedResponse<OrderListResponse>> GetPageAsync(
        OrderListQuery query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<OrderDetailResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<PublicOrderSubmissionResponse>> CreatePublicRequestAsync(
        PublicOrderRequestData request,
        CancellationToken cancellationToken = default);
    Task<OrderImportPreviewResult> PreviewImportAsync(
        OrderImportFile file,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<ImportOrdersResponse>> ImportAsync(
        ImportOrdersRequest request,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>> CreateAdjustmentAsync(
        int orderId,
        CreateOrderCompletionPaymentAdjustmentRequest request,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<OrderDetailResponse>> ApproveAdjustmentAsync(
        int orderId,
        int requestId,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<OrderDetailResponse>> RejectAdjustmentAsync(
        int orderId,
        int requestId,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<OrderDetailResponse>> CreateAsync(
        CreateOrderRequest request,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<OrderDetailResponse>> UpdateAsync(
        int id,
        UpdateOrderRequest request,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<OrderStatusUpdateServiceResult>> UpdateStatusAsync(
        int id,
        UpdateOrderStatusRequest request,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<string>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<IReadOnlyList<OrderImageResponse>>> UploadImagesAsync(
        int id,
        IReadOnlyList<UploadedFile> files,
        string imageType,
        string actor,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<string>> DeleteImageAsync(
        int id,
        int imageId,
        string actor,
        CancellationToken cancellationToken = default);
}
