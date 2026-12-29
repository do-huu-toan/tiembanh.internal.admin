using FlowerShop.Application.Dtos;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Services;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using FlowerShop.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FlowerShop.Infrastructure.Tests;

public sealed class InventoryRepositoryIntegrationTests
{
    [Fact]
    public async Task Reservation_and_completion_update_balances_once()
    {
        var baseConnection = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnection))
        {
            Assert.False(Environment.GetEnvironmentVariable("CI") == "true", "CI must provide TEST_POSTGRES_CONNECTION.");
            return;
        }

        await using var database = await TemporaryDatabase.CreateAsync(baseConnection);
        await using var context = database.CreateContext();
        await DbBootstrapper.InitializeAsync(context);
        await DbBootstrapper.InitializeAsync(context);

        var material = new Material
        {
            Code = "ROSE", Name = "Hoa hồng", Unit = "cành", MinStock = 2,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            Balance = new MaterialBalance { OnHand = 10, Reserved = 0, UpdatedAt = DateTime.UtcNow }
        };
        var order = new Order
        {
            OrderCode = "TEST-ORDER-1", CustomerName = "Test", CustomerAddress = "Test",
            Status = "CREATED", IsInventoryTracked = true,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        context.Materials.Add(material);
        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var repository = new InventoryRepository(context);
        var transaction = new InventoryTransactionRunner(context);
        var reservationError = await transaction.ExecuteAsync(async () =>
        {
            var error = await repository.SetReservationAsync(order, [new OrderMaterialRequest(material.Id, 8)]);
            await repository.SaveChangesAsync();
            return error;
        });
        Assert.Null(reservationError);
        await context.Entry(material.Balance!).ReloadAsync();
        Assert.Equal(10, material.Balance!.OnHand);
        Assert.Equal(8, material.Balance.Reserved);

        var completionError = await transaction.ExecuteAsync(async () =>
        {
            var error = await repository.CompleteOrderAsync(order, null, "tester");
            await repository.SaveChangesAsync();
            return error;
        });
        Assert.Null(completionError);
        await context.Entry(material.Balance).ReloadAsync();
        Assert.Equal(2, material.Balance.OnHand);
        Assert.Equal(0, material.Balance.Reserved);
        Assert.Single(await context.InventoryDocuments.Where(x => x.Type == "ORDER_ISSUE").ToListAsync());

        var duplicateError = await transaction.ExecuteAsync(() => repository.CompleteOrderAsync(order, null, "tester"));
        Assert.NotNull(duplicateError);
        Assert.Single(await context.InventoryDocuments.Where(x => x.Type == "ORDER_ISSUE").ToListAsync());

        var returned = new InventoryDocument
        {
            Type = "RETURN", OrderCodeSnapshot = order.OrderCode, Note = "Trả lại",
            CreatedBy = "tester", CreatedAt = DateTime.UtcNow, OccurredAt = DateTime.UtcNow,
            Lines = [new InventoryDocumentLine { MaterialId = material.Id, QuantityDelta = 5 }]
        };
        Assert.Null(await transaction.ExecuteAsync(async () =>
        {
            var error = await repository.PostOrderReturnAsync(returned);
            if (error is null) await repository.SaveChangesAsync();
            return error;
        }));
        await context.Entry(material.Balance).ReloadAsync();
        Assert.Equal(7, material.Balance.OnHand);

        var excessiveReturn = new InventoryDocument
        {
            Type = "RETURN", OrderCodeSnapshot = order.OrderCode, Note = "Trả quá số lượng",
            CreatedBy = "tester", CreatedAt = DateTime.UtcNow, OccurredAt = DateTime.UtcNow,
            Lines = [new InventoryDocumentLine { MaterialId = material.Id, QuantityDelta = 4 }]
        };
        var returnError = await transaction.ExecuteAsync(() => repository.PostOrderReturnAsync(excessiveReturn));
        Assert.NotNull(returnError);
        Assert.Single(await context.InventoryDocuments.Where(x => x.Type == "RETURN").ToListAsync());
    }

    [Fact]
    public async Task Concurrent_reservations_cannot_exceed_available_stock()
    {
        var baseConnection = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnection))
        {
            Assert.False(Environment.GetEnvironmentVariable("CI") == "true", "CI must provide TEST_POSTGRES_CONNECTION.");
            return;
        }

        await using var database = await TemporaryDatabase.CreateAsync(baseConnection);
        await using (var seed = database.CreateContext())
        {
            await DbBootstrapper.InitializeAsync(seed);
            seed.Materials.Add(new Material
            {
                Code = "ROSE", Name = "Hoa hồng", Unit = "cành", MinStock = 0,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
                Balance = new MaterialBalance { OnHand = 10, Reserved = 0, UpdatedAt = DateTime.UtcNow }
            });
            seed.Orders.AddRange(
                new Order { OrderCode = "TEST-ORDER-1", CustomerName = "A", Status = "CREATED", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new Order { OrderCode = "TEST-ORDER-2", CustomerName = "B", Status = "CREATED", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            await seed.SaveChangesAsync();
        }

        async Task<string?> Reserve(int orderId)
        {
            await using var context = database.CreateContext();
            var repository = new InventoryRepository(context);
            var transaction = new InventoryTransactionRunner(context);
            var order = await context.Orders.SingleAsync(x => x.Id == orderId);
            var materialId = await context.Materials.Select(x => x.Id).SingleAsync();
            return await transaction.ExecuteAsync(async () =>
            {
                var error = await repository.SetReservationAsync(order, [new OrderMaterialRequest(materialId, 8)]);
                if (error is null) await repository.SaveChangesAsync();
                return error;
            });
        }

        int[] ids;
        await using (var read = database.CreateContext())
            ids = await read.Orders.Where(x => x.OrderCode.StartsWith("TEST-ORDER-")).OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync();
        var outcomes = await Task.WhenAll(Reserve(ids[0]), Reserve(ids[1]));
        Assert.Single(outcomes, x => x is null);
        Assert.Single(outcomes, x => x is not null);
        await using var verify = database.CreateContext();
        var balance = await verify.MaterialBalances.SingleAsync();
        Assert.Equal(8, balance.Reserved);
        Assert.Equal(2, balance.OnHand - balance.Reserved);
    }

    [Fact]
    public async Task Physical_count_can_expose_shortage_and_receipt_restores_availability()
    {
        var baseConnection = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnection))
        {
            Assert.False(Environment.GetEnvironmentVariable("CI") == "true", "CI must provide TEST_POSTGRES_CONNECTION.");
            return;
        }

        await using var database = await TemporaryDatabase.CreateAsync(baseConnection);
        await using var context = database.CreateContext();
        await DbBootstrapper.InitializeAsync(context);
        var material = new Material
        {
            Code = "ROSE", Name = "Hoa hồng", Unit = "cành", MinStock = 2,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            Balance = new MaterialBalance { OnHand = 0, Reserved = 0, UpdatedAt = DateTime.UtcNow }
        };
        var firstOrder = new Order
        {
            OrderCode = "TEST-ORDER-1", CustomerName = "A", Status = "CREATED",
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        var secondOrder = new Order
        {
            OrderCode = "TEST-ORDER-2", CustomerName = "B", Status = "CREATED",
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        context.Materials.Add(material);
        context.Orders.AddRange(firstOrder, secondOrder);
        await context.SaveChangesAsync();
        var repository = new InventoryRepository(context);
        var transaction = new InventoryTransactionRunner(context);

        var opening = await transaction.ExecuteAsync(async () =>
        {
            var document = await repository.PostCountAsync(material.Id, 10, "Tồn đầu kỳ", "tester");
            await repository.SaveChangesAsync();
            return document;
        });
        Assert.Equal("OPENING", opening.Type);
        await transaction.ExecuteAsync(async () =>
        {
            Assert.Null(await repository.SetReservationAsync(firstOrder, [new OrderMaterialRequest(material.Id, 8)]));
            await repository.SaveChangesAsync();
            return true;
        });
        var adjustment = await transaction.ExecuteAsync(async () =>
        {
            var document = await repository.PostCountAsync(material.Id, 6, "Hao hụt", "tester");
            await repository.SaveChangesAsync();
            return document;
        });
        Assert.Equal("ADJUSTMENT", adjustment.Type);
        await context.Entry(material.Balance!).ReloadAsync();
        Assert.Equal(-2, material.Balance!.OnHand - material.Balance.Reserved);

        var shortage = await transaction.ExecuteAsync(() =>
            repository.SetReservationAsync(secondOrder, [new OrderMaterialRequest(material.Id, 1)]));
        Assert.NotNull(shortage);

        await transaction.ExecuteAsync(async () =>
        {
            var receipt = new InventoryDocument
            {
                Type = "RECEIPT", CreatedBy = "tester", CreatedAt = DateTime.UtcNow,
                OccurredAt = DateTime.UtcNow,
                Lines = [new InventoryDocumentLine { MaterialId = material.Id, QuantityDelta = 5 }]
            };
            Assert.Null(await repository.PostDocumentAsync(receipt));
            await repository.SaveChangesAsync();
            return true;
        });
        await context.Entry(material.Balance).ReloadAsync();
        Assert.Equal(11, material.Balance.OnHand);
        Assert.Equal(8, material.Balance.Reserved);
    }

    [Fact]
    public async Task Repeating_a_count_request_does_not_post_twice()
    {
        var baseConnection = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnection))
        {
            Assert.False(Environment.GetEnvironmentVariable("CI") == "true", "CI must provide TEST_POSTGRES_CONNECTION.");
            return;
        }

        await using var database = await TemporaryDatabase.CreateAsync(baseConnection);
        await using var context = database.CreateContext();
        await DbBootstrapper.InitializeAsync(context);
        var material = new Material
        {
            Code = "ROSE", Name = "Hoa hồng", Unit = "cành", MinStock = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            Balance = new MaterialBalance { OnHand = 0, Reserved = 0, UpdatedAt = DateTime.UtcNow }
        };
        context.Materials.Add(material);
        await context.SaveChangesAsync();

        var service = new InventoryService(new InventoryRepository(context), new InventoryTransactionRunner(context));
        var request = new InventoryCountRequest(material.Id, 10, "Tồn đầu kỳ", Guid.NewGuid());
        var first = await service.PostCountAsync(request, "tester");
        var repeated = await service.PostCountAsync(request, "tester");
        Assert.True(first.IsSuccess);
        Assert.True(repeated.IsSuccess);
        Assert.Equal(first.Value!.Id, repeated.Value!.Id);
        Assert.Single(await context.InventoryDocuments.ToListAsync());
        await context.Entry(material.Balance!).ReloadAsync();
        Assert.Equal(10, material.Balance!.OnHand);
    }

    [Fact]
    public async Task Admin_order_holds_stock_and_completion_posts_one_issue()
    {
        var baseConnection = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnection))
        {
            Assert.False(Environment.GetEnvironmentVariable("CI") == "true", "CI must provide TEST_POSTGRES_CONNECTION.");
            return;
        }

        await using var database = await TemporaryDatabase.CreateAsync(baseConnection);
        int materialId;
        await using (var seed = database.CreateContext())
        {
            await DbBootstrapper.InitializeAsync(seed);
            var material = new Material
            {
                Code = "ROSE", Name = "Hoa hồng", Unit = "cành", MinStock = 0,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
                Balance = new MaterialBalance { OnHand = 10, Reserved = 0, UpdatedAt = DateTime.UtcNow }
            };
            seed.Materials.Add(material);
            await seed.SaveChangesAsync();
            materialId = material.Id;
        }

        var request = new CreateOrderRequest(
            "WALK_IN", "Khách test", null, "Tại cửa hàng", DateTime.UtcNow,
            null, 0, "CASH", [new OrderItemRequest(null, "Bó hoa", 1, 100000)],
            Materials: [new OrderMaterialRequest(materialId, 8)]);
        int orderId;
        await using (var context = database.CreateContext())
        {
            var service = CreateOrderService(context);
            var created = await service.CreateAsync(request, "tester");
            Assert.True(created.IsSuccess, created.ErrorMessage);
            orderId = created.Value!.Id;
        }
        await using (var context = database.CreateContext())
        {
            var balance = await context.MaterialBalances.SingleAsync();
            Assert.Equal(10, balance.OnHand);
            Assert.Equal(8, balance.Reserved);
            var rejected = await CreateOrderService(context).CreateAsync(request, "tester");
            Assert.Equal(ApplicationResultStatus.ValidationError, rejected.Status);
        }
        await using (var context = database.CreateContext())
        {
            Assert.Single(await context.Orders.Where(x => x.IsInventoryTracked).ToListAsync());
            var completed = await CreateOrderService(context).UpdateStatusAsync(
                orderId, new UpdateOrderStatusRequest("COMPLETED", 100000, "CASH"), "tester");
            Assert.True(completed.IsSuccess, completed.ErrorMessage);
        }
        await using (var context = database.CreateContext())
        {
            var balance = await context.MaterialBalances.SingleAsync();
            Assert.Equal(2, balance.OnHand);
            Assert.Equal(0, balance.Reserved);
            var repeated = await CreateOrderService(context).UpdateStatusAsync(
                orderId, new UpdateOrderStatusRequest("COMPLETED", 100000, "CASH"), "tester");
            Assert.Equal(ApplicationResultStatus.ValidationError, repeated.Status);
            Assert.Single(await context.InventoryDocuments.Where(x => x.Type == "ORDER_ISSUE").ToListAsync());
        }
        await using (var context = database.CreateContext())
        {
            var deleted = await CreateOrderService(context).DeleteAsync(orderId);
            Assert.True(deleted.IsSuccess);
            var issue = await context.InventoryDocuments.SingleAsync(x => x.Type == "ORDER_ISSUE");
            Assert.Null(issue.OrderId);
            Assert.Equal(deleted.Value, issue.OrderCodeSnapshot);
        }
    }

    [Fact]
    public async Task Public_request_holds_only_after_approval_and_cancel_releases_it()
    {
        var baseConnection = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnection))
        {
            Assert.False(Environment.GetEnvironmentVariable("CI") == "true", "CI must provide TEST_POSTGRES_CONNECTION.");
            return;
        }

        await using var database = await TemporaryDatabase.CreateAsync(baseConnection);
        int orderId;
        int materialId;
        await using (var seed = database.CreateContext())
        {
            await DbBootstrapper.InitializeAsync(seed);
            var material = new Material
            {
                Code = "ROSE", Name = "Hoa hồng", Unit = "cành", MinStock = 0,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
                Balance = new MaterialBalance { OnHand = 10, Reserved = 0, UpdatedAt = DateTime.UtcNow }
            };
            var order = new Order
            {
                OrderCode = "PUBLIC-1", CustomerName = "Khách", CustomerAddress = "Xem ghi chú",
                Status = "PENDING_APPROVAL", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
                Items = [new OrderItem { ProductName = "Hoa theo yêu cầu", Quantity = 1, UnitPrice = 0, Amount = 0 }]
            };
            seed.Materials.Add(material);
            seed.Orders.Add(order);
            await seed.SaveChangesAsync();
            orderId = order.Id;
            materialId = material.Id;
        }

        await using (var context = database.CreateContext())
        {
            var withoutPlan = await CreateOrderService(context).UpdateStatusAsync(
                orderId, new UpdateOrderStatusRequest("CREATED", null, null), "tester");
            Assert.Equal(ApplicationResultStatus.ValidationError, withoutPlan.Status);
        }
        await using (var context = database.CreateContext())
        {
            var approved = await CreateOrderService(context).UpdateStatusAsync(
                orderId,
                new UpdateOrderStatusRequest("CREATED", null, null,
                    [new OrderMaterialRequest(materialId, 4)]),
                "tester");
            Assert.True(approved.IsSuccess, approved.ErrorMessage);
            Assert.True(approved.Value!.Order.IsInventoryTracked);
        }
        await using (var context = database.CreateContext())
        {
            var balance = await context.MaterialBalances.SingleAsync();
            Assert.Equal(10, balance.OnHand);
            Assert.Equal(4, balance.Reserved);
            var cancelled = await CreateOrderService(context).UpdateStatusAsync(
                orderId, new UpdateOrderStatusRequest("CANCELLED", null, null), "tester");
            Assert.True(cancelled.IsSuccess, cancelled.ErrorMessage);
        }
        await using (var context = database.CreateContext())
        {
            var balance = await context.MaterialBalances.SingleAsync();
            Assert.Equal(10, balance.OnHand);
            Assert.Equal(0, balance.Reserved);
            Assert.Empty(await context.InventoryDocuments.ToListAsync());
        }
    }

    private static OrderService CreateOrderService(AppDbContext context)
    {
        var orderRepository = new OrderRepository(context, NullLogger<OrderRepository>.Instance);
        var inventoryRepository = new InventoryRepository(context);
        return new OrderService(
            orderRepository,
            new CustomerRepository(context),
            new ProductRepository(context),
            new OrderCodeService(orderRepository),
            new NoopOrderImport(),
            new NoopImages(),
            new NoopWebPush(),
            inventoryRepository,
            new InventoryTransactionRunner(context),
            new InventorySettings(true));
    }

    private sealed class NoopOrderImport : IOrderImportService
    {
        public Task<OrderImportPreviewResult> PreviewAsync(OrderImportFile file) =>
            Task.FromResult(new OrderImportPreviewResult());
    }

    private sealed class NoopImages : IImageProcessingService
    {
        public Task<ProcessedImageResult> ProcessUploadAsync(
            UploadedFile file, string folder, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ProcessedImageResult(string.Empty, string.Empty));
        public Task<string> GenerateThumbnailAsync(string imageUrl, CancellationToken cancellationToken = default) =>
            Task.FromResult(string.Empty);
        public Task DeleteImagesAsync(
            string? imageUrl, string? thumbnailUrl, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class NoopWebPush : IWebPushService
    {
        public Task NotifyNewOrderAsync(int orderId, string orderCode, string customerName, string status) =>
            Task.CompletedTask;
        public Task<WebPushDeliveryResult> SendTestNotificationAsync(int userId, string title, string body, string url) =>
            Task.FromResult(new WebPushDeliveryResult(0, 0, 0, 0, []));
    }

    private sealed class TemporaryDatabase : IAsyncDisposable
    {
        private readonly string _databaseName;
        private readonly string _adminConnection;
        private readonly string _testConnection;

        private TemporaryDatabase(string databaseName, string adminConnection, string testConnection)
        {
            _databaseName = databaseName;
            _adminConnection = adminConnection;
            _testConnection = testConnection;
        }

        public static async Task<TemporaryDatabase> CreateAsync(string baseConnection)
        {
            var name = "flowershop_inventory_" + Guid.NewGuid().ToString("N");
            var admin = new NpgsqlConnectionStringBuilder(baseConnection) { Database = "postgres" }.ConnectionString;
            var test = new NpgsqlConnectionStringBuilder(baseConnection) { Database = name }.ConnectionString;
            await using var connection = new NpgsqlConnection(admin);
            await connection.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
            await create.ExecuteNonQueryAsync();
            return new TemporaryDatabase(name, admin, test);
        }

        public AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_testConnection)
            .Options);

        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();
            await using var connection = new NpgsqlConnection(_adminConnection);
            await connection.OpenAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
