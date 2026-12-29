using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IPasswordService passwordService) : IUserService
{
    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await userRepository.GetAllAsync(cancellationToken);
        return users.Select(Map).ToList();
    }

    public async Task<ApplicationResult<UserResponse>> CreateAsync(
        UserCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return ApplicationResult<UserResponse>.ValidationError(
                "Tên đăng nhập và mật khẩu là bắt buộc.");
        }

        var username = request.Username.Trim();
        if (await userRepository.ExistsByUsernameAsync(username, cancellationToken))
        {
            return ApplicationResult<UserResponse>.ValidationError(
                "Tên đăng nhập đã tồn tại.");
        }

        var user = new User
        {
            Username = username,
            FullName = request.FullName?.Trim(),
            Role = string.IsNullOrWhiteSpace(request.Role) ? "Staff" : request.Role,
            ScreenPermissions = string.Join(',', request.Permissions.Distinct()),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = passwordService.HashPassword(user, request.Password);
        await userRepository.AddAsync(user, cancellationToken);
        return ApplicationResult<UserResponse>.Success(Map(user));
    }

    public async Task<ApplicationResult<UserResponse>> UpdateAsync(
        int id,
        UserUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return ApplicationResult<UserResponse>.NotFound();
        }

        user.FullName = request.FullName?.Trim();
        user.Role = string.IsNullOrWhiteSpace(request.Role) ? "Staff" : request.Role;
        user.ScreenPermissions = string.Join(',', request.Permissions.Distinct());
        user.IsActive = request.IsActive;

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            user.PasswordHash = passwordService.HashPassword(user, request.NewPassword);
        }

        await userRepository.UpdateAsync(user, cancellationToken);
        return ApplicationResult<UserResponse>.Success(Map(user));
    }

    public async Task<ApplicationResult<bool>> DeleteAsync(
        int id,
        string? currentUsername,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return ApplicationResult<bool>.NotFound();
        }

        if (string.Equals(user.Username, currentUsername, StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationResult<bool>.ValidationError(
                "Không thể xóa tài khoản đang đăng nhập.");
        }

        await userRepository.DeleteAsync(user, cancellationToken);
        return ApplicationResult<bool>.Success(true);
    }

    private static UserResponse Map(User user)
    {
        return new UserResponse(
            user.Id,
            user.Username,
            user.FullName,
            user.Role,
            user.ScreenPermissions.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            user.IsActive,
            user.CreatedAt);
    }
}
