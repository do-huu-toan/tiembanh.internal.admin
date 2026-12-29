using FlowerShop.Application.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace FlowerShop.Infrastructure.Storage;

public sealed class LocalFileStorage(
    IWebHostEnvironment environment,
    ILogger<LocalFileStorage> logger) : IFileStorage
{
    public async Task<string> SaveAsync(
        UploadedFile file,
        string folder,
        CancellationToken cancellationToken = default)
    {
        var webRoot = environment.WebRootPath ??
                      Path.Combine(environment.ContentRootPath, "wwwroot");
        var root = Path.Combine(webRoot, "uploads", folder);
        Directory.CreateDirectory(root);

        var extension = Path.GetExtension(file.FileName);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(root, fileName);

        await using var source = file.OpenReadStream();
        await using var destination = File.Create(path);
        await source.CopyToAsync(destination, cancellationToken);

        logger.LogInformation(
            "Saved uploaded file Folder={Folder} OriginalFileName={OriginalFileName} StoredFileName={StoredFileName} FileSize={FileSize} Path={Path}",
            folder,
            file.FileName,
            fileName,
            file.Length,
            path);

        return $"/uploads/{folder}/{fileName}";
    }
}
