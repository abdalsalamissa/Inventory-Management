namespace InventoryManagement.Application.Security;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string Token, DateTime ExpiresAtUtc, int UserId, string Email, string FullName, IReadOnlyList<string> Roles);

public enum LoginFailure
{
    InvalidCredentials,
    AccountDisabled,
    LockedOut
}

public record LoginResult(LoginResponse? Response, LoginFailure? Failure)
{
    public bool IsSuccess => Response is not null;
    public static LoginResult Success(LoginResponse response) => new(response, null);
    public static LoginResult Fail(LoginFailure failure) => new(null, failure);
}