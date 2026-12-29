namespace FlowerShop.Application.Dtos;

public record ProductImageResponse(int Id, string ImageUrl, string? ThumbnailUrl, int SortOrder);

public record ProductResponse(
    int Id,
    string Name,
    decimal Price,
    string? Description,
    string? PrimaryImageUrl,
    string? PrimaryThumbnailUrl,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<ProductImageResponse> Images);
