namespace FlowerShop.Application.Dtos;

public record OrderItemRequest(int? ProductId, string ProductName, int Quantity, decimal UnitPrice);

public record CreateOrderRequest(
    string? OrderSource,
    string CustomerName,
    string? CustomerPhone,
    string? CustomerAddress,
    DateTime? DeliveryTime,
    string? Note,
    decimal DepositAmount,
    string? DepositPaymentMethod,
    List<OrderItemRequest> Items,
    string? DeliveryType = null,
    List<OrderMaterialRequest>? Materials = null,
    bool NoMaterials = false);

public record UpdateOrderRequest(
    string? OrderSource,
    string CustomerName,
    string? CustomerPhone,
    string? CustomerAddress,
    DateTime? DeliveryTime,
    string? Note,
    decimal DepositAmount,
    string? DepositPaymentMethod,
    decimal? CompletionPaymentAmount,
    string? CompletionPaymentMethod,
    string Status,
    List<OrderItemRequest> Items,
    string? DeliveryType = null,
    List<OrderMaterialRequest>? Materials = null,
    bool NoMaterials = false);

public record UpdateOrderStatusRequest(
    string Status,
    decimal? CompletionPaymentAmount,
    string? CompletionPaymentMethod,
    List<OrderMaterialRequest>? Materials = null,
    bool NoMaterials = false);

public record CreateOrderCompletionPaymentAdjustmentRequest(decimal RequestedCompletionPaymentAmount, string Reason);

public record PublicOrderSubmissionResponse(int Id, string OrderCode, string Status);
