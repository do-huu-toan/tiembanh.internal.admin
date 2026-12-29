using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface ICashTransactionTagRepository
{
    Task<IReadOnlyList<CashTransactionTag>> GetAllAsync(string? type, CancellationToken cancellationToken = default);
    Task<CashTransactionTag?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> TryAddAsync(CashTransactionTag tag, CancellationToken cancellationToken = default);
    Task<bool> TryUpdateAsync(CashTransactionTag tag, string name, string nameKey, string color, CancellationToken cancellationToken = default);
    Task<bool> TryDeleteAsync(CashTransactionTag tag, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
