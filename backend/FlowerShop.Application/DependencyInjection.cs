using FlowerShop.Application.Contracts;
using FlowerShop.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FlowerShop.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ICashTransactionService, CashTransactionService>();
        services.AddScoped<ICashTransactionTagService, CashTransactionTagService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IGreetingCardService, GreetingCardService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IPushSubscriptionService, PushSubscriptionService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IImageMigrationService, ImageMigrationService>();
        services.AddScoped<IOrderCodeService, OrderCodeService>();

        return services;
    }
}
