namespace FlowerShop.Application.Contracts;

public sealed record UploadedFile(
    string FileName,
    long Length,
    Func<Stream> OpenReadStream);

public sealed record ProcessedImageResult(string ImageUrl, string ThumbnailUrl);

public interface IFileStorage
{
    Task<string> SaveAsync(
        UploadedFile file,
        string folder,
        CancellationToken cancellationToken = default);
}

public interface IImageProcessingService
{
    Task<ProcessedImageResult> ProcessUploadAsync(
        UploadedFile file,
        string folder,
        CancellationToken cancellationToken = default);

    Task<string> GenerateThumbnailAsync(
        string imageUrl,
        CancellationToken cancellationToken = default);

    Task DeleteImagesAsync(
        string? imageUrl,
        string? thumbnailUrl,
        CancellationToken cancellationToken = default);
}
