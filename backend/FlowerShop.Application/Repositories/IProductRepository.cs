using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(
        string? keyword,
        bool includeInactive,
        CancellationToken cancellationToken = default);
    Task<ProductPage> GetPageAsync(
        string? keyword,
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(int id, bool trackChanges, CancellationToken cancellationToken = default);
    Task<ProductImage?> GetImageAsync(int productId, int imageId, CancellationToken cancellationToken = default);
    Task<Dictionary<int, string>> GetPrimaryImageMapAsync(
        IEnumerable<int?> productIds,
        CancellationToken cancellationToken = default);
    Task<Dictionary<int, ProductImagePreview>> GetPrimaryImagePreviewMapAsync(
        IEnumerable<int?> productIds,
        CancellationToken cancellationToken = default);

    Task AddAsync(Product product, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task DeleteImageAsync(ProductImage image, CancellationToken cancellationToken = default);
}

public sealed record ProductImagePreview(string ImageUrl, string? ThumbnailUrl);
