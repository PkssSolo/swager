namespace ProductCatalogApi.Domain.Entities;

/// <summary>
/// Stores issued JWT refresh tokens in SQL Server to support secure token rotation
/// and explicit revocation.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }

    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Foreign key referencing ApplicationUser.Id.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    public bool IsRevoked => RevokedAt is not null;

    public bool IsActive => !IsRevoked && !IsExpired;
}
