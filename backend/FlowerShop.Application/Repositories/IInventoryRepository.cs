using FlowerShop.Domain.Entities;
using FlowerShop.Application.Dtos;

namespace FlowerShop.Application.Repositories;

public interface IInventoryRepository
{
    Task<IReadOnlyList<Material>> GetMaterialsAsync(string? keyword, bool includeInactive, CancellationToken cancellationToken = default);
    Task<Material?> GetMaterialAsync(int id, CancellationToken cancellationToken = default);
    Task<Material?> GetMaterialReadOnlyAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> MaterialCodeExistsAsync(string code, int? exceptId, CancellationToken cancellationToken = default);
    Task<bool> HasMaterialHistoryAsync(int materialId, CancellationToken cancellationToken = default);
    void AddMaterial(Material material);
    Task<bool> ProductExistsAsync(int productId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductMaterial>> GetRecipeAsync(int productId, CancellationToken cancellationToken = default);
    Task ReplaceRecipeAsync(int productId, IReadOnlyList<ProductMaterial> lines, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryDocument>> GetDocumentsAsync(int? materialId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
    Task<InventoryDocument?> GetDocumentAsync(int id, CancellationToken cancellationToken = default);
    Task<InventoryDocument?> GetDocumentBySourceKeyAsync(string sourceKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderMaterial>> GetOrderMaterialsAsync(int orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderMaterial>> GetMaterialReservationsAsync(int materialId, CancellationToken cancellationToken = default);
    Task<string?> SetReservationAsync(Order order, IReadOnlyList<OrderMaterialRequest> lines, CancellationToken cancellationToken = default);
    Task ReleaseReservationAsync(Order order, CancellationToken cancellationToken = default);
    Task<string?> CompleteOrderAsync(Order order, IReadOnlyList<OrderMaterialRequest>? actualLines, string actor, CancellationToken cancellationToken = default);
    Task<string?> PostDocumentAsync(InventoryDocument document, CancellationToken cancellationToken = default);
    Task<string?> PostOrderReturnAsync(InventoryDocument document, CancellationToken cancellationToken = default);
    Task<InventoryDocument> PostCountAsync(int materialId, decimal countedQuantity, string reason, string actor, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
