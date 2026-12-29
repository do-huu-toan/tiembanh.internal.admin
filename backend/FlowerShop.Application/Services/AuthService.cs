using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;

namespace FlowerShop.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordService passwordService,
    IJwtTokenService jwtTokenService) : IAuthService
{
    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetActiveByUsernameAsync(request.Username.Trim(), cancellationToken);
        if (user is null || !passwordService.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            return null;
        }

        var token = jwtTokenService.CreateToken(user);
        return new LoginResponse(
            token,
            user.Username,
            user.FullName,
            user.Role,
            ParsePermissions(user.ScreenPermissions));
    }

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetActiveByUsernameAsync(username.Trim(), cancellationToken);
        return user is null
            ? null
            : new CurrentUserResponse(
                user.Username,
                user.FullName,
                user.Role,
                ParsePermissions(user.ScreenPermissions));
    }

    public Task<bool> IsActiveUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        return userRepository.IsActiveAsync(userId, cancellationToken);
    }

    private static IReadOnlyList<string> ParsePermissions(string permissions)
    {
        return permissions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct()
            .ToList();
    }
}
