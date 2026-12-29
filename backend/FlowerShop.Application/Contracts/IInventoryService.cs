using FlowerShop.Application.Dtos;

namespace FlowerShop.Application.Contracts;

public interface IInventoryService
{
    Task<IReadOnlyList<MaterialResponse>> GetMaterialsAsync(string? keyword, bool includeInactive, CancellationToken cancellationToken = default);
    Task<ApplicationResult<MaterialResponse>> CreateMaterialAsync(MaterialUpsertRequest request, CancellationToken cancellationToken = default);
    Task<ApplicationResult<MaterialResponse>> UpdateMaterialAsync(int id, MaterialUpsertRequest request, CancellationToken cancellationToken = default);
    Task<ApplicationResult<IReadOnlyList<MaterialReservationResponse>>> GetReservationsAsync(int materialId, CancellationToken cancellationToken = default);
    Task<ApplicationResult<IReadOnlyList<ProductMaterialResponse>>> GetRecipeAsync(int productId, CancellationToken cancellationToken = default);
    Task<ApplicationResult<IReadOnlyList<ProductMaterialResponse>>> SetRecipeAsync(int productId, IReadOnlyList<ProductMaterialRequest> request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryDocumentResponse>> GetDocumentsAsync(int? materialId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
    Task<ApplicationResult<InventoryDocumentResponse>> PostReceiptAsync(InventoryReceiptRequest request, string actor, CancellationToken cancellationToken = default);
    Task<ApplicationResult<InventoryDocumentResponse>> PostCountAsync(InventoryCountRequest request, string actor, CancellationToken cancellationToken = default);
    Task<ApplicationResult<InventoryDocumentResponse>> PostReturnAsync(InventoryReturnRequest request, string actor, CancellationToken cancellationToken = default);
}

public sealed record InventorySettings(bool Enabled);

public interface IInventoryTransactionRunner
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);
}
