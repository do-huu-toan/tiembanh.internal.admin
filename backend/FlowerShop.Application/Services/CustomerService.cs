using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class CustomerService(ICustomerRepository customerRepository) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerResponse>> GetAllAsync(
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        var customers = await customerRepository.SearchAsync(keyword, cancellationToken);
        return customers.Select(Map).ToList();
    }

    public async Task<ApplicationResult<CustomerResponse>> CreateAsync(
        CustomerUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = Validate(request);
        if (validationError is not null)
        {
            return ApplicationResult<CustomerResponse>.ValidationError(validationError);
        }

        var now = DateTime.UtcNow;
        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Phone = request.Phone.Trim(),
            Address = request.Address?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        await customerRepository.AddAsync(customer, cancellationToken);
        return ApplicationResult<CustomerResponse>.Success(Map(customer));
    }

    public async Task<ApplicationResult<CustomerResponse>> UpdateAsync(
        int id,
        CustomerUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            return ApplicationResult<CustomerResponse>.NotFound();
        }

        customer.FullName = request.FullName.Trim();
        customer.Phone = request.Phone.Trim();
        customer.Address = request.Address?.Trim();
        customer.UpdatedAt = DateTime.UtcNow;
        await customerRepository.UpdateAsync(customer, cancellationToken);

        return ApplicationResult<CustomerResponse>.Success(Map(customer));
    }

    private static string? Validate(CustomerUpsertRequest request)
    {
        return string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Phone)
            ? "Tên khách hàng và số điện thoại là bắt buộc."
            : null;
    }

    private static CustomerResponse Map(Customer customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Phone,
            customer.Address,
            customer.CreatedAt,
            customer.UpdatedAt);
    }
}
