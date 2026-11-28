namespace ProductCatalogApi.Application.Interfaces;

/// <summary>
/// Generates signed JWT access tokens and cryptographically secure refresh tokens.
/// Kept decoupled from IdentityUser so Application has no Infrastructure dependency.
/// </summary>
public interface ITokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(
        string userId,
        string email,
        string fullName,
        IEnumerable<string> roles);

    (string Token, DateTime ExpiresAt) GenerateRefreshToken();
}
