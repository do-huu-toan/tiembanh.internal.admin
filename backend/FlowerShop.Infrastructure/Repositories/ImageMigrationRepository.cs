using FlowerShop.Application.Repositories;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class ImageMigrationRepository(AppDbContext dbContext) : IImageMigrationRepository
{
    public async Task<int> CountPendingAsync(CancellationToken cancellationToken = default)
    {
        var products = await dbContext.Products
            .AsNoTracking()
            .CountAsync(
                x => x.ImageUrl != null && x.ImageUrl != "" && x.ThumbnailUrl == null,
                cancellationToken);
        var productImages = await dbContext.ProductImages
            .AsNoTracking()
            .CountAsync(
                x => x.ImageUrl != null && x.ImageUrl != "" && x.ThumbnailUrl == null,
                cancellationToken);
        var orderImages = await dbContext.OrderImages
            .AsNoTracking()
            .CountAsync(
                x => x.ImageUrl != null && x.ImageUrl != "" && x.ThumbnailUrl == null,
                cancellationToken);

        return products + productImages + orderImages;
    }

    public async Task<IReadOnlyList<ImageMigrationItem>> GetPendingBatchAsync(
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        var items = new List<ImageMigrationItem>(batchSize);

        var products = await dbContext.Products
            .AsNoTracking()
            .Where(x => x.ImageUrl != null && x.ImageUrl != "" && x.ThumbnailUrl == null)
            .OrderBy(x => x.Id)
            .Take(batchSize)
            .Select(x => new ImageMigrationItem(
                ImageOwnerType.Product,
                x.Id,
                x.ImageUrl!,
                x.ThumbnailUrl))
            .ToListAsync(cancellationToken);
        items.AddRange(products);

        if (items.Count < batchSize)
        {
            var productImages = await dbContext.ProductImages
                .AsNoTracking()
                .Where(x => x.ImageUrl != null && x.ImageUrl != "" && x.ThumbnailUrl == null)
                .OrderBy(x => x.Id)
                .Take(batchSize - items.Count)
                .Select(x => new ImageMigrationItem(
                    ImageOwnerType.ProductImage,
                    x.Id,
                    x.ImageUrl,
                    x.ThumbnailUrl))
                .ToListAsync(cancellationToken);
            items.AddRange(productImages);
        }

        if (items.Count < batchSize)
        {
            var orderImages = await dbContext.OrderImages
                .AsNoTracking()
                .Where(x => x.ImageUrl != null && x.ImageUrl != "" && x.ThumbnailUrl == null)
                .OrderBy(x => x.Id)
                .Take(batchSize - items.Count)
                .Select(x => new ImageMigrationItem(
                    ImageOwnerType.OrderImage,
                    x.Id,
                    x.ImageUrl,
                    x.ThumbnailUrl))
                .ToListAsync(cancellationToken);
            items.AddRange(orderImages);
        }

        return items;
    }

    public async Task UpdateThumbnailAsync(
        ImageOwnerType ownerType,
        int id,
        string thumbnailUrl,
        CancellationToken cancellationToken = default)
    {
        switch (ownerType)
        {
            case ImageOwnerType.Product:
                await dbContext.Products
                    .Where(x => x.Id == id && x.ThumbnailUrl == null)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(x => x.ThumbnailUrl, thumbnailUrl),
                        cancellationToken);
                break;
            case ImageOwnerType.ProductImage:
                await dbContext.ProductImages
                    .Where(x => x.Id == id && x.ThumbnailUrl == null)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(x => x.ThumbnailUrl, thumbnailUrl),
                        cancellationToken);
                break;
            case ImageOwnerType.OrderImage:
                await dbContext.OrderImages
                    .Where(x => x.Id == id && x.ThumbnailUrl == null)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(x => x.ThumbnailUrl, thumbnailUrl),
                        cancellationToken);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(ownerType), ownerType, null);
        }
    }
}
