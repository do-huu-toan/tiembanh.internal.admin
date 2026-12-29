namespace FlowerShop.Application.Repositories;

public interface IImageMigrationRepository
{
    Task<int> CountPendingAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImageMigrationItem>> GetPendingBatchAsync(
        int batchSize,
        CancellationToken cancellationToken = default);

    Task UpdateThumbnailAsync(
        ImageOwnerType ownerType,
        int id,
        string thumbnailUrl,
        CancellationToken cancellationToken = default);
}

public sealed record ImageMigrationItem(
    ImageOwnerType OwnerType,
    int Id,
    string ImageUrl,
    string? ThumbnailUrl);

public enum ImageOwnerType
{
    Product,
    ProductImage,
    OrderImage
}
