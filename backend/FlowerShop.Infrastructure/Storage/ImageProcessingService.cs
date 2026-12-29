using FlowerShop.Application.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace FlowerShop.Infrastructure.Storage;

public sealed class ImageProcessingService(
    IWebHostEnvironment environment,
    ILogger<ImageProcessingService> logger) : IImageProcessingService
{
    private const int OriginalMaxPixels = 1920;
    private const int ThumbnailMaxPixels = 300;
    private const int OriginalQuality = 80;
    private const int ThumbnailQuality = 75;

    public async Task<ProcessedImageResult> ProcessUploadAsync(
        UploadedFile file,
        string folder,
        CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0)
        {
            throw new InvalidDataException("Uploaded image is empty.");
        }

        var root = GetUploadFolder(folder);
        var fileStem = Guid.NewGuid().ToString("N");
        var originalPath = Path.Combine(root.PhysicalPath, $"{fileStem}.webp");
        var thumbnailPath = Path.Combine(root.PhysicalPath, $"{fileStem}_thumb.webp");

        try
        {
            await using var stream = file.OpenReadStream();
            using var sourceImage = await Image.LoadAsync(stream, cancellationToken);

            using var original = sourceImage.Clone(context => ResizeToFit(context, OriginalMaxPixels));
            await original.SaveAsWebpAsync(
                originalPath,
                new WebpEncoder { Quality = OriginalQuality },
                cancellationToken);

            using var thumbnail = sourceImage.Clone(context => ResizeToFit(context, ThumbnailMaxPixels));
            await thumbnail.SaveAsWebpAsync(
                thumbnailPath,
                new WebpEncoder { Quality = ThumbnailQuality },
                cancellationToken);

            var result = new ProcessedImageResult(
                $"{root.UrlPrefix}/{Path.GetFileName(originalPath)}",
                $"{root.UrlPrefix}/{Path.GetFileName(thumbnailPath)}");

            logger.LogInformation(
                "Processed image upload Folder={Folder} OriginalFileName={OriginalFileName} ImageUrl={ImageUrl} ThumbnailUrl={ThumbnailUrl} FileSize={FileSize}",
                folder,
                file.FileName,
                result.ImageUrl,
                result.ThumbnailUrl,
                file.Length);

            return result;
        }
        catch (Exception exception)
        {
            DeleteIfExists(originalPath);
            DeleteIfExists(thumbnailPath);
            logger.LogError(
                exception,
                "Failed to process image upload Folder={Folder} OriginalFileName={OriginalFileName} FileSize={FileSize}",
                folder,
                file.FileName,
                file.Length);
            throw;
        }
    }

    public async Task<string> GenerateThumbnailAsync(
        string imageUrl,
        CancellationToken cancellationToken = default)
    {
        var imagePath = ResolveUploadUrl(imageUrl);
        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException("Image file was not found.", imagePath);
        }

        var directory = Path.GetDirectoryName(imagePath)
            ?? throw new InvalidOperationException("Image path has no directory.");
        var fileName = Path.GetFileNameWithoutExtension(imagePath);
        var thumbnailFileName = fileName.EndsWith("_thumb", StringComparison.OrdinalIgnoreCase)
            ? $"{fileName}.webp"
            : $"{fileName}_thumb.webp";
        var thumbnailPath = Path.Combine(directory, thumbnailFileName);

        if (File.Exists(thumbnailPath))
        {
            return ToUploadUrl(thumbnailPath);
        }

        try
        {
            using var sourceImage = await Image.LoadAsync(imagePath, cancellationToken);
            // Keep one resize path for legacy and new uploads so dimensions stay consistent.
            using var thumbnail = sourceImage.Clone(context => ResizeToFit(context, ThumbnailMaxPixels));
            await thumbnail.SaveAsWebpAsync(
                thumbnailPath,
                new WebpEncoder { Quality = ThumbnailQuality },
                cancellationToken);

            var thumbnailUrl = ToUploadUrl(thumbnailPath);
            logger.LogInformation(
                "Generated image thumbnail ImageUrl={ImageUrl} ThumbnailUrl={ThumbnailUrl}",
                imageUrl,
                thumbnailUrl);
            return thumbnailUrl;
        }
        catch (Exception exception)
        {
            DeleteIfExists(thumbnailPath);
            logger.LogError(exception, "Failed to generate image thumbnail ImageUrl={ImageUrl}", imageUrl);
            throw;
        }
    }

    public Task DeleteImagesAsync(
        string? imageUrl,
        string? thumbnailUrl,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DeleteUploadUrlIfExists(imageUrl);
        DeleteUploadUrlIfExists(thumbnailUrl);
        return Task.CompletedTask;
    }

    private static void ResizeToFit(IImageProcessingContext context, int maxPixels)
    {
        // Max mode preserves aspect ratio and only shrinks dimensions beyond the boundary.
        context.Resize(new ResizeOptions
        {
            Mode = ResizeMode.Max,
            Size = new Size(maxPixels, maxPixels)
        });
    }

    private UploadFolder GetUploadFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) ||
            folder.Contains("..", StringComparison.Ordinal) ||
            folder.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException("Upload folder is invalid.", nameof(folder));
        }

        var webRoot = GetWebRoot();
        var physicalPath = Path.Combine(webRoot, "uploads", folder);
        Directory.CreateDirectory(physicalPath);
        return new UploadFolder(physicalPath, $"/uploads/{folder}");
    }

    private string ResolveUploadUrl(string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) ||
            !imageUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Image URL must be an /uploads path.", nameof(imageUrl));
        }

        var relativePath = imageUrl
            .TrimStart('/')
            .Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(GetWebRoot(), relativePath));
        var uploadsRoot = Path.GetFullPath(Path.Combine(GetWebRoot(), "uploads"));
        if (!fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Image URL escapes the uploads directory.", nameof(imageUrl));
        }

        return fullPath;
    }

    private string ToUploadUrl(string physicalPath)
    {
        var uploadsRoot = Path.GetFullPath(Path.Combine(GetWebRoot(), "uploads"));
        var fullPath = Path.GetFullPath(physicalPath);
        if (!fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Path is outside uploads directory.", nameof(physicalPath));
        }

        var relativePath = Path.GetRelativePath(GetWebRoot(), fullPath)
            .Replace(Path.DirectorySeparatorChar, '/');
        return $"/{relativePath}";
    }

    private string GetWebRoot()
    {
        return environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
    }

    private void DeleteUploadUrlIfExists(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        DeleteIfExists(ResolveUploadUrl(url));
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private sealed record UploadFolder(string PhysicalPath, string UrlPrefix);
}
