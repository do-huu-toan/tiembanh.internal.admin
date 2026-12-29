using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class CashTransactionService(
    ICashTransactionRepository cashTransactionRepository) : ICashTransactionService
{
    private const int MaxPageSize = 100;

    public Task<IReadOnlyList<CashTransaction>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        CancellationToken cancellationToken = default)
    {
        return cashTransactionRepository.GetAllAsync(fromDate, toDate, type, cancellationToken);
    }

    public async Task<PagedResponse<CashTransaction>> GetPageAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var result = await cashTransactionRepository.GetPageAsync(
            fromDate,
            toDate,
            type,
            normalizedPage,
            normalizedPageSize,
            cancellationToken);

        return new PagedResponse<CashTransaction>(
            result.Items,
            result.Total,
            normalizedPage,
            normalizedPageSize);
    }

    public async Task<CashTransaction> CreateAsync(
        CashTransactionUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var transaction = new CashTransaction
        {
            Type = request.Type,
            Category = request.Category.Trim(),
            Amount = request.Amount,
            Description = request.Description?.Trim(),
            TransactionDate = request.TransactionDate,
            CreatedAt = DateTime.UtcNow
        };

        await cashTransactionRepository.AddAsync(transaction, cancellationToken);
        return transaction;
    }

    public async Task<ApplicationResult<CashTransaction>> UpdateAsync(
        int id,
        CashTransactionUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var transaction = await cashTransactionRepository.GetByIdAsync(id, cancellationToken);
        if (transaction is null)
        {
            return ApplicationResult<CashTransaction>.NotFound();
        }

        transaction.Type = request.Type;
        transaction.Category = request.Category.Trim();
        transaction.Amount = request.Amount;
        transaction.Description = request.Description?.Trim();
        transaction.TransactionDate = request.TransactionDate;

        await cashTransactionRepository.UpdateAsync(transaction, cancellationToken);
        return ApplicationResult<CashTransaction>.Success(transaction);
    }

    public async Task<ApplicationResult<bool>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var transaction = await cashTransactionRepository.GetByIdAsync(id, cancellationToken);
        if (transaction is null)
        {
            return ApplicationResult<bool>.NotFound();
        }

        await cashTransactionRepository.DeleteAsync(transaction, cancellationToken);
        return ApplicationResult<bool>.Success(true);
    }
}
