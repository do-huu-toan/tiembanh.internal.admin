using FlowerShop.Application.Contracts;
using FlowerShop.Infrastructure.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace FlowerShop.Infrastructure.Tests;

public sealed class ImageProcessingServiceTests : IDisposable
{
    private readonly string _root;
    private readonly ImageProcessingService _service;

    public ImageProcessingServiceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), $"flowershop-image-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_root);
        _service = new ImageProcessingService(
            new TestWebHostEnvironment(_root),
            NullLogger<ImageProcessingService>.Instance);
    }

    [Fact]
    public async Task ProcessUploadAsync_ConvertsImageToWebp()
    {
        var file = await CreateUploadedFileAsync("source.png", 1200, 900);

        var result = await _service.ProcessUploadAsync(file, "products");

        Assert.EndsWith(".webp", result.ImageUrl);
        Assert.EndsWith("_thumb.webp", result.ThumbnailUrl);
        Assert.True(File.Exists(ToPhysicalPath(result.ImageUrl)));
        Assert.True(File.Exists(ToPhysicalPath(result.ThumbnailUrl)));
    }

    [Fact]
    public async Task GenerateThumbnailAsync_CreatesThumbnailForExistingImage()
    {
        var file = await CreateUploadedFileAsync("source.jpg", 800, 600);
        var result = await _service.ProcessUploadAsync(file, "orders");
        File.Delete(ToPhysicalPath(result.ThumbnailUrl));

        var thumbnailUrl = await _service.GenerateThumbnailAsync(result.ImageUrl);

        Assert.EndsWith("_thumb.webp", thumbnailUrl);
        Assert.True(File.Exists(ToPhysicalPath(thumbnailUrl)));
        using var thumbnail = await Image.LoadAsync(ToPhysicalPath(thumbnailUrl));
        Assert.True(thumbnail.Width <= 300);
        Assert.True(thumbnail.Height <= 300);
    }

    [Fact]
    public async Task GenerateThumbnailAsync_ThrowsForMissingFile()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            _service.GenerateThumbnailAsync("/uploads/products/missing.webp"));
    }

    [Fact]
    public async Task ProcessUploadAsync_ThrowsForCorruptFile()
    {
        var file = new UploadedFile(
            "broken.jpg",
            16,
            () => new MemoryStream("not-an-image"u8.ToArray()));

        await Assert.ThrowsAsync<UnknownImageFormatException>(() =>
            _service.ProcessUploadAsync(file, "products"));
    }

    [Theory]
    [InlineData("../outside.jpg")]
    [InlineData("/not-uploads/file.jpg")]
    public async Task GenerateThumbnailAsync_ThrowsForInvalidPath(string imageUrl)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GenerateThumbnailAsync(imageUrl));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private async Task<UploadedFile> CreateUploadedFileAsync(string fileName, int width, int height)
    {
        await using var stream = new MemoryStream();
        using (var image = new Image<Rgba32>(width, height, Color.HotPink))
        {
            await image.SaveAsPngAsync(stream);
        }

        var bytes = stream.ToArray();
        return new UploadedFile(fileName, bytes.Length, () => new MemoryStream(bytes));
    }

    private string ToPhysicalPath(string url)
    {
        return Path.Combine(_root, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
    }

    private sealed class TestWebHostEnvironment(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "FlowerShop.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
