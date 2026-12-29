namespace FlowerShop.Application.Dtos;

public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, string Username, string? FullName, string Role, IReadOnlyList<string> Permissions);

public record CurrentUserResponse(string Username, string? FullName, string Role, IReadOnlyList<string> Permissions);

public record UserCreateRequest(string Username, string Password, string? FullName, string Role, List<string> Permissions);

public record UserUpdateRequest(string? FullName, string Role, List<string> Permissions, bool IsActive, string? NewPassword);

public record UserResponse(int Id, string Username, string? FullName, string Role, IReadOnlyList<string> Permissions, bool IsActive, DateTime CreatedAt);
