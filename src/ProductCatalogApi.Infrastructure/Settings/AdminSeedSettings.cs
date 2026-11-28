namespace ProductCatalogApi.Infrastructure.Settings;

/// <summary>
/// Configuration values used to seed the initial Administrator account on startup.
/// Provide via user-secrets in Development and environment variables in Production.
/// </summary>
public class AdminSeedSettings
{
    public const string SectionName = "AdminSeed";

    public string FullName { get; set; } = "System Administrator";

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
