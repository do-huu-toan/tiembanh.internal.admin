using FlowerShop.Application.Dtos;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Contracts;

public interface IGreetingCardService
{
    Task<PagedResponse<GreetingCardResponse>> GetPageAsync(
        string? keyword,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<ApplicationResult<GreetingCardResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApplicationResult<GreetingCardResponse>> CreateAsync(GreetingCardUpsertRequest request, CancellationToken cancellationToken = default);
    Task<ApplicationResult<GreetingCardResponse>> UpdateAsync(int id, GreetingCardUpsertRequest request, CancellationToken cancellationToken = default);
    Task<ApplicationResult<GreetingCardResponse>> SetActiveAsync(int id, bool active, CancellationToken cancellationToken = default);
    Task<ApplicationResult<GreetingCardResponse>> UploadImageAsync(int id, UploadedFile file, CancellationToken cancellationToken = default);
    Task<ApplicationResult<GreetingCardResponse>> RemoveImageAsync(int id, CancellationToken cancellationToken = default);
    Task<ApplicationResult<PublicGreetingCardResponse>> GetPublicAsync(string token, CancellationToken cancellationToken = default);
}
