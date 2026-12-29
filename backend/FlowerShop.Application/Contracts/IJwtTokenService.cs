using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Contracts;

public interface IJwtTokenService
{
    string CreateToken(User user);
}
