using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Contracts;

public interface IPasswordService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string passwordHash, string password);
}
