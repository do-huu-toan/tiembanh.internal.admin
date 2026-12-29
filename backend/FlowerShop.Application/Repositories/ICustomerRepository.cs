using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface ICustomerRepository
{
    Task<IReadOnlyList<Customer>> SearchAsync(string? keyword, CancellationToken cancellationToken = default);
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Customer?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default);
    void Add(Customer customer);
    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
    Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
