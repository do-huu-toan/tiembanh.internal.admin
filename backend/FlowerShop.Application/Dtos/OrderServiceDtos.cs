using FlowerShop.Application.Contracts;

namespace FlowerShop.Application.Dtos;

public sealed record PublicOrderRequestData(
    string? OrderSource,
    string CustomerName,
    string? CustomerPhone,
    DateTime? DeliveryTime,
    string? Note,
    decimal DepositAmount,
    IReadOnlyList<UploadedFile> ReferenceImages);

public sealed record OrderListQuery(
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

public sealed record OrderStatusUpdateServiceResult(
    string OldStatus,
    OrderDetailResponse Order);
