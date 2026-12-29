using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class CustomerRepository(AppDbContext dbContext) : ICustomerRepository
{
    public async Task<IReadOnlyList<Customer>> SearchAsync(
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Customers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x =>
                x.Phone.Contains(keyword) ||
                x.FullName.Contains(keyword) ||
                (x.Address != null && x.Address.Contains(keyword)));
        }

        return await query
            .OrderByDescending(x => x.UpdatedAt)
            .Take(30)
            .ToListAsync(cancellationToken);
    }

    public Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return dbContext.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<Customer?> GetByPhoneAsync(
        string phone,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Customers.FirstOrDefaultAsync(
            x => x.Phone == phone,
            cancellationToken);
    }

    public void Add(Customer customer)
    {
        dbContext.Customers.Add(customer);
    }

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
