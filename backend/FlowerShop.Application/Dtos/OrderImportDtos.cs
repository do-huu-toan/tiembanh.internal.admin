namespace FlowerShop.Application.Dtos;

public record OrderImportPreviewRowResponse(
    int RowNumber,
    string OrderSource,
    string CustomerName,
    string CustomerAddress,
    string ProductName,
    string Status,
    DateTime CreatedAt,
    DateTime? DeliveryTime,
    decimal TotalAmount,
    decimal DepositAmount,
    decimal RemainingAmount,
    decimal CompletionPaymentAmount,
    string DepositPaymentMethod,
    string? CompletionPaymentMethod,
    decimal TotalPaidAmount,
    string? Note,
    string OriginalStatus,
    string? OriginalPaymentMethod);

public record OrderImportPreviewResponse(
    string FileName,
    int TotalRows,
    IReadOnlyList<OrderImportPreviewRowResponse> Rows);

public record ImportOrdersRequest(IReadOnlyList<OrderImportPreviewRowResponse> Rows);

public record ImportOrdersResponse(int ImportedCount);
