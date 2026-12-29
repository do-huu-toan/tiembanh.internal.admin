namespace FlowerShop.Application.Dtos;

public record OrderListResponse(
    int Id,
    string OrderCode,
    string OrderSource,
    string? DeliveryType,
    string CustomerName,
    string? CustomerPhone,
    string? CustomerAddress,
    DateTime? DeliveryTime,
    string Status,
    decimal TotalAmount,
    decimal DepositAmount,
    string DepositPaymentMethod,
    decimal? CompletionPaymentAmount,
    string? CompletionPaymentMethod,
    decimal TotalPaidAmount,
    string? Note,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int ItemCount,
    int ImageCount,
    IReadOnlyList<string> PreviewImageUrls,
    IReadOnlyList<string> PreviewThumbnailUrls,
    bool IsInventoryTracked = false);

public record OrderItemResponse(
    int Id,
    int? ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Amount,
    string? ProductImageUrl,
    string? ProductThumbnailUrl);

public record OrderImageResponse(
    int Id,
    string ImageUrl,
    string? ThumbnailUrl,
    string ImageType,
    DateTime CreatedAt);

public record OrderLogResponse(
    int Id,
    string Action,
    string? OldValue,
    string? NewValue,
    DateTime CreatedAt,
    string CreatedBy);

public record OrderCompletionPaymentAdjustmentRequestResponse(
    int Id,
    decimal OriginalCompletionPaymentAmount,
    decimal RequestedCompletionPaymentAmount,
    string Reason,
    string Status,
    DateTime CreatedAt,
    string CreatedBy,
    DateTime? ReviewedAt,
    string? ReviewedBy);

public record OrderDetailResponse(
    int Id,
    string OrderCode,
    string OrderSource,
    string? DeliveryType,
    string CustomerName,
    string? CustomerPhone,
    string? CustomerAddress,
    DateTime? DeliveryTime,
    string Status,
    decimal TotalAmount,
    decimal DepositAmount,
    string DepositPaymentMethod,
    decimal? CompletionPaymentAmount,
    string? CompletionPaymentMethod,
    decimal TotalPaidAmount,
    string? Note,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<OrderItemResponse> Items,
    IReadOnlyList<OrderImageResponse> Images,
    IReadOnlyList<OrderLogResponse> Logs,
    IReadOnlyList<OrderCompletionPaymentAdjustmentRequestResponse> CompletionPaymentAdjustmentRequests,
    bool IsInventoryTracked = false,
    IReadOnlyList<OrderMaterialResponse>? Materials = null);
