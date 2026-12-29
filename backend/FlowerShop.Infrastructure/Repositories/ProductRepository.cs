using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class ProductRepository(AppDbContext dbContext) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(
        string? keyword,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        return await BuildListQuery(keyword, includeInactive)
            .OrderByDescending(x => x.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductPage> GetPageAsync(
        string? keyword,
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = BuildListQuery(keyword, includeInactive);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new ProductPage(rows, total);
    }

    private IQueryable<Product> BuildListQuery(string? keyword, bool includeInactive)
    {
        var query = dbContext.Products
            .AsNoTracking()
            .Include(x => x.Images)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalizedKeyword = keyword.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(normalizedKeyword));
        }

        return query;
    }

    public Task<Product?> GetByIdAsync(
        int id,
        bool trackChanges,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Products.Include(x => x.Images);
        return trackChanges
            ? query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            : query.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<ProductImage?> GetImageAsync(
        int productId,
        int imageId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.ProductImages.FirstOrDefaultAsync(
            x => x.ProductId == productId && x.Id == imageId,
            cancellationToken);
    }

    public async Task<Dictionary<int, string>> GetPrimaryImageMapAsync(
        IEnumerable<int?> productIds,
        CancellationToken cancellationToken = default)
    {
        var ids = productIds
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        var images = await dbContext.ProductImages
            .AsNoTracking()
            .Where(x => ids.Contains(x.ProductId) && x.ImageUrl != null && x.ImageUrl != "")
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        return images
            .GroupBy(x => x.ProductId)
            .ToDictionary(x => x.Key, x => x.First().ImageUrl);
    }

    public async Task<Dictionary<int, ProductImagePreview>> GetPrimaryImagePreviewMapAsync(
        IEnumerable<int?> productIds,
        CancellationToken cancellationToken = default)
    {
        var ids = productIds
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        var images = await dbContext.ProductImages
            .AsNoTracking()
            .Where(x => ids.Contains(x.ProductId) && x.ImageUrl != null && x.ImageUrl != "")
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        return images
            .GroupBy(x => x.ProductId)
            .ToDictionary(
                x => x.Key,
                x =>
                {
                    var image = x.First();
                    return new ProductImagePreview(image.ImageUrl, image.ThumbnailUrl);
                });
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteImageAsync(
        ProductImage image,
        CancellationToken cancellationToken = default)
    {
        dbContext.ProductImages.Remove(image);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
