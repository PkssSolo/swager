using ProductCatalogApi.Application.DTOs.Auth;

namespace ProductCatalogApi.Application.Interfaces;

public interface IAuthService
{
    Task<RegisterResponseDto> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto dto, CancellationToken cancellationToken = default);

    Task RevokeRefreshTokenAsync(string refreshToken, string userId, CancellationToken cancellationToken = default);
}
