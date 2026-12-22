using InventoryManagement.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace InventoryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IPermissionService _permissionService;

    public AuthController(IAuthService authService, IPermissionService permissionService)
    {
        _authService = authService;
        _permissionService = permissionService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(request, ct);

        if (result.IsSuccess)
        {
            return Ok(result.Response);
        }

        return result.Failure switch
        {
            LoginFailure.InvalidCredentials => Problem(
                detail: "Invalid email or password.",
                statusCode: StatusCodes.Status401Unauthorized),

            LoginFailure.AccountDisabled => Problem(
                detail: "This account has been disabled. Contact the business owner.",
                statusCode: StatusCodes.Status403Forbidden),

            LoginFailure.LockedOut => Problem(
                detail: "Too many failed attempts. Try again in a few minutes.",
                statusCode: StatusCodes.Status429TooManyRequests),

            _ => Problem(
                detail: "An unexpected error occurred.",
                statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> GetMe(CancellationToken ct)
    {
        var subClaim = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrEmpty(subClaim) || !int.TryParse(subClaim, out var userId))
        {
            return Unauthorized();
        }

        var email = User.FindFirst(JwtRegisteredClaimNames.Email)?.Value ?? string.Empty;
        var name = User.FindFirst("name")?.Value ?? string.Empty;
        var roles = User.FindAll("role").Select(c => c.Value).ToList();

        var permissions = await _permissionService.GetPermissionsAsync(userId, ct);

        return Ok(new MeResponse(
            Id: userId,
            Email: email,
            Name: name,
            Roles: roles,
            Permissions: permissions.OrderBy(p => p).ToList()
        ));
    }
}

public record MeResponse(
    int Id,
    string Email,
    string Name,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);