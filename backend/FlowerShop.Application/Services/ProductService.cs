using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class ProductService(
    IProductRepository productRepository,
    IImageProcessingService imageProcessingService) : IProductService
{
    private const int MaxPageSize = 100;

    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(
        string? keyword,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var products = await productRepository.GetAllAsync(
            keyword, includeInactive, cancellationToken);
        return products.Select(MapProduct).ToList();
    }

    public async Task<PagedResponse<ProductResponse>> GetPageAsync(
        string? keyword,
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var result = await productRepository.GetPageAsync(
            keyword,
            includeInactive,
            normalizedPage,
            normalizedPageSize,
            cancellationToken);

        return new PagedResponse<ProductResponse>(
            result.Items.Select(MapProduct).ToList(),
            result.Total,
            normalizedPage,
            normalizedPageSize);
    }

    public async Task<ApplicationResult<ProductResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, false, cancellationToken);
        return product is null
            ? ApplicationResult<ProductResponse>.NotFound()
            : ApplicationResult<ProductResponse>.Success(MapProduct(product));
    }

    public async Task<ApplicationResult<ProductResponse>> CreateAsync(
        ProductUpsertRequest request,
        IReadOnlyList<UploadedFile> images,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateProduct(request);
        if (validationError is not null)
        {
            return ApplicationResult<ProductResponse>.ValidationError(validationError);
        }

        var now = DateTime.UtcNow;
        var product = new Product
        {
            Name = request.Name.Trim(),
            Price = request.Price,
            Description = request.Description?.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
            IsActive = true
        };

        await productRepository.AddAsync(product, cancellationToken);
        if (images.Count > 0)
        {
            await AddImagesAsync(product, images, cancellationToken);
            await productRepository.SaveChangesAsync(cancellationToken);
        }

        return ApplicationResult<ProductResponse>.Success(MapProduct(product));
    }

    public async Task<ApplicationResult<ProductResponse>> UpdateAsync(
        int id,
        ProductUpsertRequest request,
        IReadOnlyList<UploadedFile> images,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateProduct(request);
        if (validationError is not null)
        {
            return ApplicationResult<ProductResponse>.ValidationError(validationError);
        }

        var product = await productRepository.GetByIdAsync(id, true, cancellationToken);
        if (product is null)
        {
            return ApplicationResult<ProductResponse>.NotFound();
        }

        product.Name = request.Name.Trim();
        product.Price = request.Price;
        product.Description = request.Description?.Trim();
        product.UpdatedAt = DateTime.UtcNow;

        if (images.Count > 0)
        {
            await AddImagesAsync(product, images, cancellationToken);
        }

        await productRepository.SaveChangesAsync(cancellationToken);
        return ApplicationResult<ProductResponse>.Success(MapProduct(product));
    }

    public async Task<ApplicationResult<ProductResponse>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, true, cancellationToken);
        if (product is null)
        {
            return ApplicationResult<ProductResponse>.NotFound();
        }

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await productRepository.SaveChangesAsync(cancellationToken);
        return ApplicationResult<ProductResponse>.Success(MapProduct(product));
    }

    public async Task<ApplicationResult<string>> DeleteImageAsync(
        int productId,
        int imageId,
        CancellationToken cancellationToken = default)
    {
        var image = await productRepository.GetImageAsync(productId, imageId, cancellationToken);
        if (image is null)
        {
            return ApplicationResult<string>.NotFound();
        }

        await productRepository.DeleteImageAsync(image, cancellationToken);
        var product = await productRepository.GetByIdAsync(productId, true, cancellationToken);
        if (product is not null)
        {
            var primary = product.Images
                .Where(x => !string.IsNullOrWhiteSpace(x.ImageUrl))
                .OrderBy(x => x.SortOrder)
                .FirstOrDefault();
            product.ImageUrl = primary?.ImageUrl;
            product.ThumbnailUrl = primary?.ThumbnailUrl;
            product.UpdatedAt = DateTime.UtcNow;
            await productRepository.SaveChangesAsync(cancellationToken);
        }

        return ApplicationResult<string>.Success(image.ImageUrl);
    }

    private async Task AddImagesAsync(
        Product product,
        IReadOnlyList<UploadedFile> images,
        CancellationToken cancellationToken)
    {
        var sortOrder = product.Images.Count;
        foreach (var image in images.Where(x => x.Length > 0))
        {
            var processed = await imageProcessingService.ProcessUploadAsync(
                image,
                "products",
                cancellationToken);
            product.Images.Add(new ProductImage
            {
                ImageUrl = processed.ImageUrl,
                ThumbnailUrl = processed.ThumbnailUrl,
                SortOrder = sortOrder++,
                CreatedAt = DateTime.UtcNow
            });
        }

        var primary = product.Images
            .Where(x => !string.IsNullOrWhiteSpace(x.ImageUrl))
            .OrderBy(x => x.SortOrder)
            .FirstOrDefault();
        product.ImageUrl = primary?.ImageUrl;
        product.ThumbnailUrl = primary?.ThumbnailUrl;
    }

    private static string? ValidateProduct(ProductUpsertRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return "Tên sản phẩm là bắt buộc.";
        }

        return request.Price <= 0
            ? "Giá bán phải lớn hơn 0."
            : null;
    }

    private static ProductResponse MapProduct(Product product)
    {
        var images = product.Images
            .Where(x => !string.IsNullOrWhiteSpace(x.ImageUrl))
            .OrderBy(x => x.SortOrder)
            .Select(x => new ProductImageResponse(x.Id, x.ImageUrl, x.ThumbnailUrl, x.SortOrder))
            .ToList();
        var primary = images.FirstOrDefault();

        return new ProductResponse(
            product.Id,
            product.Name,
            product.Price,
            product.Description,
            primary?.ImageUrl ?? product.ImageUrl,
            primary?.ThumbnailUrl ?? product.ThumbnailUrl,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt,
            images);
    }
}
