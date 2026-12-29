namespace FlowerShop.Application.Contracts;

public interface IOrderCodeService
{
    Task<string> GenerateAsync(CancellationToken cancellationToken = default);
}
