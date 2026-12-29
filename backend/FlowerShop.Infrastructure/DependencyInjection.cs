using FlowerShop.Application.Contracts;
using FlowerShop.Infrastructure.Exports;
using FlowerShop.Infrastructure.Identity;
using FlowerShop.Infrastructure.Imports;
using FlowerShop.Infrastructure.Jobs;
using FlowerShop.Infrastructure.Notifications;
using FlowerShop.Infrastructure.Persistence;
using FlowerShop.Infrastructure.Repositories;
using FlowerShop.Infrastructure.Storage;
using FlowerShop.Application.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FlowerShop.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure()));

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IOrderImportService, OrderImportService>();
        services.AddScoped<IDashboardReportExporter, DashboardReportExporter>();
        services.AddScoped<IWebPushService, WebPushService>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IImageProcessingService, ImageProcessingService>();
        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();
        services.AddScoped<IInventoryTransactionRunner, InventoryTransactionRunner>();
        services.AddSingleton(new InventorySettings(configuration.GetValue<bool>("Inventory:Enabled")));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<ICashTransactionTagRepository, CashTransactionTagRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<IGreetingCardRepository, GreetingCardRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IImageMigrationRepository, ImageMigrationRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
        services.AddScoped<ImageMigrationJob>();

        return services;
    }
}
