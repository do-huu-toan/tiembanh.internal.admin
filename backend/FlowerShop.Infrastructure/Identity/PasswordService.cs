using FlowerShop.Application.Contracts;
using FlowerShop.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace FlowerShop.Infrastructure.Identity;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> hasher = new();

    public string HashPassword(User user, string password)
    {
        return hasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string passwordHash, string password)
    {
        return hasher.VerifyHashedPassword(user, passwordHash, password) !=
               PasswordVerificationResult.Failed;
    }
}
