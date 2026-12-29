using FlowerShop.Application.Common;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class CashTransactionService(
    ICashTransactionRepository cashTransactionRepository,
    ICashTransactionTagRepository tagRepository) : ICashTransactionService
{
    private const int MaxPageSize = 100;

    public Task<IReadOnlyList<CashTransaction>> GetAllAsync(
        DateTime? fromDate, DateTime? toDate, string? type, IReadOnlyList<int>? tagIds,
        CancellationToken cancellationToken = default) =>
        cashTransactionRepository.GetAllAsync(fromDate, toDate, type, tagIds, cancellationToken);

    public async Task<PagedResponse<CashTransaction>> GetPageAsync(
        DateTime? fromDate, DateTime? toDate, string? type, IReadOnlyList<int>? tagIds,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var result = await cashTransactionRepository.GetPageAsync(
            fromDate, toDate, type, tagIds, normalizedPage, normalizedPageSize, cancellationToken);
        return new PagedResponse<CashTransaction>(result.Items, result.Total, normalizedPage, normalizedPageSize);
    }

    public async Task<ApplicationResult<CashTransaction>> CreateAsync(
        CashTransactionUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolution = await ResolveTagAsync(request, null, cancellationToken);
        if (resolution.Error is not null)
            return ApplicationResult<CashTransaction>.ValidationError(resolution.Error);

        var transaction = new CashTransaction
        {
            Type = resolution.Type,
            Category = resolution.Category,
            TagId = resolution.Tag?.Id,
            Amount = request.Amount,
            Description = request.Description?.Trim(),
            TransactionDate = request.TransactionDate,
            CreatedAt = DateTime.UtcNow
        };
        await cashTransactionRepository.AddAsync(transaction, cancellationToken);
        var saved = await cashTransactionRepository.GetWithTagAsync(transaction.Id, cancellationToken);
        return ApplicationResult<CashTransaction>.Success(saved!);
    }

    public async Task<ApplicationResult<CashTransaction>> UpdateAsync(
        int id, CashTransactionUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var transaction = await cashTransactionRepository.GetByIdAsync(id, cancellationToken);
        if (transaction is null)
            return ApplicationResult<CashTransaction>.NotFound();

        var resolution = await ResolveTagAsync(request, transaction.TagId, cancellationToken);
        if (resolution.Error is not null)
            return ApplicationResult<CashTransaction>.ValidationError(resolution.Error);

        if (request.UpdateTag || request.TagId.HasValue || transaction.Type != resolution.Type)
            transaction.TagId = resolution.Tag?.Id;
        transaction.Type = resolution.Type;
        transaction.Category = resolution.Category;
        transaction.Amount = request.Amount;
        transaction.Description = request.Description?.Trim();
        transaction.TransactionDate = request.TransactionDate;
        await cashTransactionRepository.UpdateAsync(transaction, cancellationToken);
        var saved = await cashTransactionRepository.GetWithTagAsync(transaction.Id, cancellationToken);
        return ApplicationResult<CashTransaction>.Success(saved!);
    }

    public async Task<ApplicationResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var transaction = await cashTransactionRepository.GetByIdAsync(id, cancellationToken);
        if (transaction is null)
            return ApplicationResult<bool>.NotFound();
        await cashTransactionRepository.DeleteAsync(transaction, cancellationToken);
        return ApplicationResult<bool>.Success(true);
    }

    public async Task<ApplicationResult<CashTransactionTagSummaryResponse>> GetTagSummaryAsync(
        int? year, int? month, string? type, CancellationToken cancellationToken = default)
    {
        var normalizedType = CashTransactionTagRules.NormalizeType(type ?? "EXPENSE");
        if (normalizedType is null)
            return ApplicationResult<CashTransactionTagSummaryResponse>.ValidationError("Loại giao dịch không hợp lệ.");

        var today = BusinessTime.GetVietnamToday();
        var reportYear = year ?? today.Year;
        var reportMonth = month ?? today.Month;
        if (reportYear is < 2 or > 9998 || reportMonth is < 1 or > 12)
            return ApplicationResult<CashTransactionTagSummaryResponse>.ValidationError("Tháng báo cáo không hợp lệ.");

        var start = new DateTime(reportYear, reportMonth, 1);
        var totals = await cashTransactionRepository.GetTagTotalsAsync(
            normalizedType, start, start.AddMonths(1), cancellationToken);
        var totalAmount = totals.Sum(x => x.Amount);
        var items = totals.OrderByDescending(x => x.Amount).ThenBy(x => x.Name)
            .Select(x => new CashTransactionTagSummaryItem(
                x.TagId, x.Name ?? "Chưa gắn tag", x.Color ?? "#9CA3AF",
                x.Amount, x.Count,
                totalAmount > 0 ? Math.Round(x.Amount / totalAmount * 100, 1, MidpointRounding.AwayFromZero) : 0))
            .ToList();
        return ApplicationResult<CashTransactionTagSummaryResponse>.Success(
            new CashTransactionTagSummaryResponse(reportYear, reportMonth, normalizedType,
                totalAmount, totals.Sum(x => x.Count), items));
    }

    private async Task<(CashTransactionTag? Tag, string Type, string Category, string? Error)> ResolveTagAsync(
        CashTransactionUpsertRequest request, int? existingTagId, CancellationToken cancellationToken)
    {
        var type = CashTransactionTagRules.NormalizeType(request.Type);
        if (type is null)
            return (null, string.Empty, string.Empty, "Loại giao dịch không hợp lệ.");
        if (request.Amount <= 0)
            return (null, type, string.Empty, "Số tiền phải lớn hơn 0.");
        if (request.TransactionDate == default)
            return (null, type, string.Empty, "Ngày giao dịch không hợp lệ.");

        var category = request.Category?.Trim();
        if (string.IsNullOrWhiteSpace(category))
            return (null, type, string.Empty, "Danh mục là bắt buộc.");

        if (request.TagId.HasValue)
        {
            var selectedTag = await tagRepository.GetByIdAsync(request.TagId.Value, cancellationToken);
            if (selectedTag is null || selectedTag.Type != type || (selectedTag.IsDeleted && selectedTag.Id != existingTagId))
                return (null, type, category, "Tag không tồn tại hoặc không thuộc loại giao dịch này.");
            return (selectedTag, type, category, null);
        }
        return (null, type, category, null);
    }
}
