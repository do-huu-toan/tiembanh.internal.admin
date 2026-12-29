using FlowerShop.Application.Contracts;
using FlowerShop.Application.Repositories;
using Microsoft.Extensions.Logging;

namespace FlowerShop.Application.Services;

public sealed class ImageMigrationService(
    IImageMigrationRepository imageMigrationRepository,
    IImageProcessingService imageProcessingService,
    ILogger<ImageMigrationService> logger) : IImageMigrationService
{
    private const int DefaultBatchSize = 100;

    public async Task<ImageMigrationResult> MigrateMissingThumbnailsAsync(
        int batchSize = DefaultBatchSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedBatchSize = Math.Clamp(batchSize, 1, 500);
        var total = await imageMigrationRepository.CountPendingAsync(cancellationToken);
        var processed = 0;
        var success = 0;
        var failed = 0;
        var skipped = 0;

        logger.LogInformation(
            "Image thumbnail migration started Total={Total} BatchSize={BatchSize}",
            total,
            normalizedBatchSize);

        while (!cancellationToken.IsCancellationRequested)
        {
            var batch = await imageMigrationRepository.GetPendingBatchAsync(
                normalizedBatchSize,
                cancellationToken);
            if (batch.Count == 0)
            {
                break;
            }

            foreach (var item in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();
                processed++;

                if (!string.IsNullOrWhiteSpace(item.ThumbnailUrl))
                {
                    skipped++;
                    continue;
                }

                try
                {
                    var thumbnailUrl = await imageProcessingService.GenerateThumbnailAsync(
                        item.ImageUrl,
                        cancellationToken);
                    await imageMigrationRepository.UpdateThumbnailAsync(
                        item.OwnerType,
                        item.Id,
                        thumbnailUrl,
                        cancellationToken);
                    success++;
                }
                catch (FileNotFoundException exception)
                {
                    skipped++;
                    logger.LogWarning(
                        exception,
                        "Image migration skipped missing file OwnerType={OwnerType} Id={Id} ImageUrl={ImageUrl}",
                        item.OwnerType,
                        item.Id,
                        item.ImageUrl);
                }
                catch (Exception exception)
                {
                    failed++;
                    logger.LogError(
                        exception,
                        "Image migration failed OwnerType={OwnerType} Id={Id} ImageUrl={ImageUrl}",
                        item.OwnerType,
                        item.Id,
                        item.ImageUrl);
                }
            }

            logger.LogInformation(
                "Image migration progress Total={Total} Processed={Processed} Success={Success} Failed={Failed} Skipped={Skipped}",
                total,
                processed,
                success,
                failed,
                skipped);
        }

        logger.LogInformation(
            "Image thumbnail migration completed Total={Total} Processed={Processed} Success={Success} Failed={Failed} Skipped={Skipped}",
            total,
            processed,
            success,
            failed,
            skipped);

        return new ImageMigrationResult(total, processed, success, failed, skipped);
    }
}
