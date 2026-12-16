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

    public AuthController(IAuthService authService) => _authService = authService;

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
    public IActionResult GetMe()
    {
        var id = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        var email = User.FindFirst(JwtRegisteredClaimNames.Email)?.Value;
        var name = User.FindFirst("name")?.Value;
        var roles = User.FindAll("role").Select(c => c.Value).ToList();

        return Ok(new { id, email, name, roles });
    }
}