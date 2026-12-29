using FlowerShop.Application.Common;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Application.Services;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FlowerShop.Infrastructure.Tests;

public class CashTransactionTagTests
{
    [Fact]
    public async Task MonthlySummaryKeepsOneDenominatorForExpenseTags()
    {
        var transactions = new FakeCashRepository
        {
            Totals =
            [
                new CashTransactionTagTotal(1, "Lương", "#D97757", 12_000_000m, 2),
                new CashTransactionTagTotal(2, "Tiền nhà", "#8B5CF6", 18_000_000m, 1)
            ]
        };
        var service = new CashTransactionService(transactions, new FakeTagRepository());

        var result = await service.GetTagSummaryAsync(2026, 11, "EXPENSE");

        Assert.True(result.IsSuccess);
        Assert.Equal(30_000_000m, result.Value!.TotalAmount);
        Assert.Equal(3, result.Value.TransactionCount);
        Assert.Equal(60m, result.Value.Items[0].Percentage);
        Assert.Equal(40m, result.Value.Items[1].Percentage);
        Assert.Equal(new DateTime(2026, 11, 1), transactions.SummaryFrom);
        Assert.Equal(new DateTime(2026, 12, 1), transactions.SummaryTo);
    }

    [Fact]
    public async Task TransactionRejectsTagFromOtherType()
    {
        var transactions = new FakeCashRepository();
        var tags = new FakeTagRepository
        {
            Existing = new CashTransactionTag { Id = 2, Type = "INCOME", Name = "Khác" }
        };
        var service = new CashTransactionService(transactions, tags);

        var result = await service.CreateAsync(new CashTransactionUpsertRequest(
            "EXPENSE", "Thuê mặt bằng", 100_000m, null, DateTime.UtcNow, 2));

        Assert.False(result.IsSuccess);
        Assert.Contains("Tag", result.ErrorMessage);
        Assert.False(transactions.AddCalled);
    }

    [Fact]
    public async Task CategoryWithoutTagRemainsUntagged()
    {
        var transactions = new FakeCashRepository();
        var service = new CashTransactionService(transactions, new FakeTagRepository());

        var result = await service.CreateAsync(new CashTransactionUpsertRequest(
            "EXPENSE", "  Lương  ", 500_000m, null, DateTime.UtcNow));

        Assert.True(result.IsSuccess);
        Assert.Equal("Lương", result.Value!.Category);
        Assert.Null(result.Value.TagId);
    }

    [Fact]
    public async Task CategoryAndTagStayIndependent()
    {
        var transactions = new FakeCashRepository();
        var tags = new FakeTagRepository
        {
            Existing = new CashTransactionTag { Id = 2, Type = "EXPENSE", Name = "Tiền nhà" }
        };
        var service = new CashTransactionService(transactions, tags);

        var result = await service.CreateAsync(new CashTransactionUpsertRequest(
            "EXPENSE", "Thuê cửa hàng tháng 11", 18_000_000m, null, DateTime.UtcNow, 2));

        Assert.True(result.IsSuccess);
        Assert.Equal("Thuê cửa hàng tháng 11", result.Value!.Category);
        Assert.Equal(2, result.Value.TagId);
    }

    [Fact]
    public async Task LegacyUpdateKeepsTagWhileExplicitClearRemovesIt()
    {
        var transactions = new FakeCashRepository
        {
            Existing = new CashTransaction { Id = 7, Type = "EXPENSE", Category = "Cũ", TagId = 2 }
        };
        var service = new CashTransactionService(transactions, new FakeTagRepository());
        var request = new CashTransactionUpsertRequest("EXPENSE", "Mới", 500_000m, null, DateTime.UtcNow);

        var legacyResult = await service.UpdateAsync(7, request);
        Assert.True(legacyResult.IsSuccess);
        Assert.Equal(2, legacyResult.Value!.TagId);

        var clearResult = await service.UpdateAsync(7, request with { UpdateTag = true });
        Assert.True(clearResult.IsSuccess);
        Assert.Null(clearResult.Value!.TagId);
    }

    [Fact]
    public async Task RenamingTagChangesItsLabelWithoutChangingItsType()
    {
        var tags = new FakeTagRepository
        {
            Existing = new CashTransactionTag { Id = 2, Type = "EXPENSE", Name = "Mặt bằng", NameKey = "mặt bằng", Color = "#8B5CF6" }
        };
        var service = new CashTransactionTagService(tags);

        var result = await service.UpdateAsync(2, new CashTransactionTagUpdateRequest("  Tiền nhà  ", "#aabbcc"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Tiền nhà", tags.Existing.Name);
        Assert.Equal("tiền nhà", tags.Existing.NameKey);
        Assert.Equal("#AABBCC", tags.Existing.Color);
        Assert.Equal("EXPENSE", tags.Existing.Type);
    }

    [Fact]
    public async Task UnusedTagIsHardDeleted()
    {
        var tag = new CashTransactionTag { Id = 2, Type = "EXPENSE", Name = "Lương" };
        var tags = new FakeTagRepository { Existing = tag };
        var service = new CashTransactionTagService(tags);

        var result = await service.DeleteAsync(2);

        Assert.True(result.IsSuccess);
        Assert.True(tags.DeleteCalled);
        Assert.Null(tags.Existing);
        Assert.Empty(await service.GetAllAsync("EXPENSE"));
    }

    [Fact]
    public void TagForeignKeyUsesSetNullOnDelete()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=model_validation")
            .Options;
        using var dbContext = new AppDbContext(options);
        var foreignKey = dbContext.Model.FindEntityType(typeof(CashTransaction))!
            .GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(CashTransactionTag));

        Assert.Equal(DeleteBehavior.SetNull, foreignKey.DeleteBehavior);
        Assert.False(foreignKey.IsRequired);
        Assert.Equal(nameof(CashTransaction.TagId), foreignKey.Properties.Single().Name);
    }

    [Fact]
    public async Task DeleteConstraintFailureReturnsValidationError()
    {
        var tag = new CashTransactionTag { Id = 2, Type = "EXPENSE", Name = "Lương" };
        var tags = new FakeTagRepository { Existing = tag, DeleteSucceeds = false };
        var service = new CashTransactionTagService(tags);

        var result = await service.DeleteAsync(2);

        Assert.False(result.IsSuccess);
        Assert.Contains("ràng buộc dữ liệu", result.ErrorMessage);
        Assert.Same(tag, tags.Existing);
        Assert.Single(await service.GetAllAsync("EXPENSE"));
    }

    [Fact]
    public async Task PreviouslySoftDeletedTagCannotBeAssignedToNewTransaction()
    {
        var tag = new CashTransactionTag { Id = 2, Type = "EXPENSE", Name = "Lương", IsDeleted = true };
        var tags = new FakeTagRepository { Existing = tag };

        var transactions = new FakeCashRepository();
        var transactionService = new CashTransactionService(transactions, tags);
        var createResult = await transactionService.CreateAsync(new CashTransactionUpsertRequest(
            "EXPENSE", "Chi phí", 100m, null, DateTime.UtcNow, 2));
        Assert.False(createResult.IsSuccess);
        transactions.Existing = new CashTransaction { Id = 7, Type = "EXPENSE", Category = "Chi phí", TagId = 2 };
        var updateResult = await transactionService.UpdateAsync(7, new CashTransactionUpsertRequest(
            "EXPENSE", "Chi phí mới", 100m, null, DateTime.UtcNow, 2));
        Assert.True(updateResult.IsSuccess);
        Assert.Equal(2, updateResult.Value!.TagId);
    }

    [Fact]
    public async Task DuplicateRenameIsRejectedWithoutChangingTag()
    {
        var tag = new CashTransactionTag { Id = 3, Type = "EXPENSE", Name = "Điện nước", NameKey = "điện nước", Color = "#112233" };
        var tags = new FakeTagRepository { Existing = tag, UpdateSucceeds = false };
        var service = new CashTransactionTagService(tags);

        var result = await service.UpdateAsync(3, new CashTransactionTagUpdateRequest("Lương", "#AABBCC"));

        Assert.False(result.IsSuccess);
        Assert.Contains("đã tồn tại", result.ErrorMessage);
        Assert.Equal("Điện nước", tag.Name);
        Assert.Equal("#112233", tag.Color);
    }

    [Fact]
    public void VietnamDayStartConvertsToPreviousUtcDay()
    {
        Assert.Equal(
            new DateTime(2026, 10, 31, 17, 0, 0, DateTimeKind.Utc),
            BusinessTime.GetVietnamDayStartUtc(new DateTime(2026, 11, 1)));
    }

    private sealed class FakeTagRepository : ICashTransactionTagRepository
    {
        public CashTransactionTag? Existing { get; set; }
        public bool UpdateSucceeds { get; set; } = true;
        public bool DeleteSucceeds { get; set; } = true;
        public bool DeleteCalled { get; private set; }
        public Task<IReadOnlyList<CashTransactionTag>> GetAllAsync(string? type, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CashTransactionTag>>(
                Existing is { IsDeleted: false } tag && (type is null || tag.Type == type) ? [tag] : []);
        public Task<CashTransactionTag?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Existing?.Id == id ? Existing : null);
        public Task<bool> TryAddAsync(CashTransactionTag tag, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
        public Task<bool> TryUpdateAsync(CashTransactionTag tag, string name, string nameKey, string color, CancellationToken cancellationToken = default)
        {
            if (!UpdateSucceeds) return Task.FromResult(false);
            tag.Name = name;
            tag.NameKey = nameKey;
            tag.Color = color;
            return Task.FromResult(true);
        }
        public Task<bool> TryDeleteAsync(CashTransactionTag tag, CancellationToken cancellationToken = default)
        {
            DeleteCalled = true;
            if (DeleteSucceeds) Existing = null;
            return Task.FromResult(DeleteSucceeds);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeCashRepository : ICashTransactionRepository
    {
        public IReadOnlyList<CashTransactionTagTotal> Totals { get; set; } = [];
        public DateTime SummaryFrom { get; private set; }
        public DateTime SummaryTo { get; private set; }
        public bool AddCalled { get; private set; }
        public CashTransaction? Existing { get; set; }
        private CashTransaction? saved;
        public Task<IReadOnlyList<CashTransaction>> GetAllAsync(DateTime? fromDate, DateTime? toDate, string? type,
            IReadOnlyList<int>? tagIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CashTransaction>>([]);
        public Task<CashTransactionPage> GetPageAsync(DateTime? fromDate, DateTime? toDate, string? type,
            IReadOnlyList<int>? tagIds, int page, int pageSize, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CashTransactionPage([], 0));
        public Task<CashTransaction?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Existing?.Id == id ? Existing : null);
        public Task<CashTransaction?> GetWithTagAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(saved ?? Existing);
        public Task<IReadOnlyList<CashTransactionTagTotal>> GetTagTotalsAsync(string type, DateTime fromDate,
            DateTime toDate, CancellationToken cancellationToken = default)
        {
            SummaryFrom = fromDate;
            SummaryTo = toDate;
            return Task.FromResult(Totals);
        }
        public Task AddAsync(CashTransaction transaction, CancellationToken cancellationToken = default)
        {
            AddCalled = true;
            transaction.Id = 1;
            saved = transaction;
            return Task.CompletedTask;
        }
        public Task UpdateAsync(CashTransaction transaction, CancellationToken cancellationToken = default)
        {
            saved = transaction;
            return Task.CompletedTask;
        }
        public Task DeleteAsync(CashTransaction transaction, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
