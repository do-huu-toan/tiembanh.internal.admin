using FlowerShop.Application.Contracts;

namespace FlowerShop.Infrastructure.Persistence;

public sealed class DatabaseInitializer(AppDbContext dbContext) : IDatabaseInitializer
{
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        return DbBootstrapper.InitializeAsync(dbContext);
    }
}
