namespace FlowerShop.Application.Contracts;

public enum ApplicationResultStatus
{
    Success,
    NotFound,
    ValidationError
}

public sealed record ApplicationResult<T>(
    ApplicationResultStatus Status,
    T? Value = default,
    string? ErrorMessage = null)
{
    public bool IsSuccess => Status == ApplicationResultStatus.Success;

    public static ApplicationResult<T> Success(T value) =>
        new(ApplicationResultStatus.Success, value);

    public static ApplicationResult<T> NotFound() =>
        new(ApplicationResultStatus.NotFound);

    public static ApplicationResult<T> ValidationError(string errorMessage) =>
        new(ApplicationResultStatus.ValidationError, default, errorMessage);
}
