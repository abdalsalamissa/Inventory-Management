using InventoryManagement.Application.Security;
using Microsoft.AspNetCore.Identity;

namespace InventoryManagement.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public AuthService(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return LoginResult.Fail(LoginFailure.InvalidCredentials);
        }

        // Check lockout before the password check. This is an accepted trade-off:
        // it reveals that the account exists and is locked, but users who forget
        // their password need to know to wait rather than keep guessing.
        if (await _userManager.IsLockedOutAsync(user))
        {
            return LoginResult.Fail(LoginFailure.LockedOut);
        }

        // Password check before the "disabled" check. A stranger who doesn't know
        // the password only sees InvalidCredentials, never AccountDisabled, so they
        // learn nothing about whether the account is disabled.
        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            return LoginResult.Fail(LoginFailure.InvalidCredentials);
        }

        // From here on, the caller has proved they know the password.
        if (!user.IsActive)
        {
            return LoginResult.Fail(LoginFailure.AccountDisabled);
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var tokenResult = _tokenService.CreateToken(user.Id, user.Email!, user.FullName, roles);

        var response = new LoginResponse(
            tokenResult.Token,
            tokenResult.ExpiresAtUtc,
            user.Id,
            user.Email!,
            user.FullName,
            roles.ToList());

        return LoginResult.Success(response);
    }
}