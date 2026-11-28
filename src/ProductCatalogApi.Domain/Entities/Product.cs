namespace ProductCatalogApi.Domain.Entities;

/// <summary>
/// Represents a product managed by an authenticated user.
/// Kept persistence-agnostic in the Domain layer; the foreign key to
/// ApplicationUser is configured in Infrastructure via EF Core Fluent API.
/// </summary>
public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Foreign key referencing ApplicationUser.Id (ASP.NET Core Identity user).
    /// </summary>
    public string UserId { get; set; } = string.Empty;
}
