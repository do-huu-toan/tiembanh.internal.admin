using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface ICashTransactionRepository
{
    Task<IReadOnlyList<CashTransaction>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        IReadOnlyList<int>? tagIds,
        CancellationToken cancellationToken = default);
    Task<CashTransactionPage> GetPageAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? type,
        IReadOnlyList<int>? tagIds,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CashTransaction?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CashTransaction?> GetWithTagAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CashTransactionTagTotal>> GetTagTotalsAsync(
        string type,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);
    Task AddAsync(CashTransaction transaction, CancellationToken cancellationToken = default);
    Task UpdateAsync(CashTransaction transaction, CancellationToken cancellationToken = default);
    Task DeleteAsync(CashTransaction transaction, CancellationToken cancellationToken = default);
}
