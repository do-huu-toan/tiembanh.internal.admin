namespace FlowerShop.Application.Dtos;

public record MaterialUpsertRequest(
    string? Code,
    string Name,
    string? Category,
    string Unit,
    decimal MinStock,
    bool IsActive = true);

public record MaterialResponse(
    int Id,
    string Code,
    string Name,
    string? Category,
    string Unit,
    decimal MinStock,
    bool IsActive,
    decimal OnHand,
    decimal Reserved,
    decimal Available);

public record ProductMaterialRequest(int MaterialId, decimal Quantity);
public record ProductMaterialResponse(int MaterialId, string MaterialName, string Unit, decimal Quantity);
public record OrderMaterialRequest(int MaterialId, decimal Quantity);
public record OrderMaterialResponse(int MaterialId, string MaterialName, string Unit, decimal Quantity, bool IsReserved);

public record InventoryReceiptLineRequest(
    int MaterialId,
    decimal InputQuantity,
    string InputUnit,
    decimal ConversionFactor);

public record InventoryReceiptRequest(
    string? Note,
    List<InventoryReceiptLineRequest> Lines,
    Guid RequestId);

public record InventoryCountRequest(int MaterialId, decimal CountedQuantity, string Reason, Guid RequestId);
public record InventoryReturnLineRequest(int MaterialId, decimal Quantity);
public record InventoryReturnRequest(string OrderCode, string Reason, List<InventoryReturnLineRequest> Lines, Guid RequestId);

public record InventoryDocumentLineResponse(
    int MaterialId,
    string MaterialName,
    string Unit,
    decimal QuantityDelta,
    decimal? InputQuantity,
    string? InputUnit,
    decimal? ConversionFactor);

public record InventoryDocumentResponse(
    int Id,
    string Type,
    string? OrderCode,
    string? Note,
    DateTime OccurredAt,
    string CreatedBy,
    IReadOnlyList<InventoryDocumentLineResponse> Lines);

public record InventorySettingsResponse(bool Enabled);
public record MaterialReservationResponse(int OrderId, string OrderCode, DateTime? DeliveryTime, decimal Quantity);
