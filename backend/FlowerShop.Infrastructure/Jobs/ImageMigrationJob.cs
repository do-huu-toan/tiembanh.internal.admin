using FlowerShop.Application.Contracts;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace FlowerShop.Infrastructure.Jobs;

public sealed class ImageMigrationJob(
    IImageMigrationService imageMigrationService,
    ILogger<ImageMigrationJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 60 * 60)]
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Hangfire image migration job started");
        try
        {
            var result = await imageMigrationService.MigrateMissingThumbnailsAsync(
                batchSize: 100,
                cancellationToken);
            logger.LogInformation(
                "Hangfire image migration job completed Total={Total} Processed={Processed} Success={Success} Failed={Failed} Skipped={Skipped}",
                result.Total,
                result.Processed,
                result.Success,
                result.Failed,
                result.Skipped);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Hangfire image migration job failed");
            throw;
        }
    }
}
