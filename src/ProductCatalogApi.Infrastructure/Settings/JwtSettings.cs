namespace ProductCatalogApi.Infrastructure.Settings;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    /// <summary>
    /// Symmetric signing key. Must be at least 32 UTF-8 bytes (256 bits) for HMAC-SHA256.
    /// Store via dotnet user-secrets in Development and environment variables in Production.
    /// </summary>
    public string Secret { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int AccessTokenExpirationMinutes { get; set; } = 30;

    public int RefreshTokenExpirationDays { get; set; } = 7;
}
