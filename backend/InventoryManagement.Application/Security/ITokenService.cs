
namespace InventoryManagement.Application.Security;

public record TokenResult(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    TokenResult CreateToken(int userId, string email, string fullName, IEnumerable<string> roles);
}
