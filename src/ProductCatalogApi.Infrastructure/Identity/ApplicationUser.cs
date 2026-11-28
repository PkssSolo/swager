using Microsoft.AspNetCore.Identity;
using ProductCatalogApi.Domain.Entities;

namespace ProductCatalogApi.Infrastructure.Identity;

/// <summary>
/// Extends ASP.NET Core IdentityUser with domain-specific user profile data.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Product> Products { get; set; } = new List<Product>();

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
