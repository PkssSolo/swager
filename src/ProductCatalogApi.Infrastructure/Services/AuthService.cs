using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProductCatalogApi.Application.DTOs.Auth;
using ProductCatalogApi.Application.Interfaces;
using ProductCatalogApi.Domain.Entities;
using ProductCatalogApi.Domain.Exceptions;
using ProductCatalogApi.Infrastructure.Identity;
using ProductCatalogApi.Infrastructure.Persistence;

namespace ProductCatalogApi.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly ApplicationDbContext _dbContext;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ITokenService tokenService,
        ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _dbContext = dbContext;
    }

    public async Task<RegisterResponseDto> RegisterAsync(
        RegisterDto dto,
        CancellationToken cancellationToken = default)
    {
        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser is not null)
        {
            throw new BadRequestException("An account with this email address already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors.Select(e => e.Description);
            throw new BadRequestException("User registration failed.", errors);
        }

        // Assign the default non-privileged User role.
        await _userManager.AddToRoleAsync(user, Roles.User);

        return new RegisterResponseDto
        {
            Message = "User registered successfully.",
            UserId = user.Id,
            Email = user.Email!
        };
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginDto dto,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user is null)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        // Enforces lockout policy after repeated failed attempts.
        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            dto.Password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            throw new UnauthorizedException(
                "Account is temporarily locked due to multiple failed login attempts. Please try again later.");
        }

        if (!signInResult.Succeeded)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        return await IssueTokenPairAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(
        RefreshTokenRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == dto.RefreshToken, cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            throw new UnauthorizedException("Invalid or expired refresh token.");
        }

        var user = await _userManager.FindByIdAsync(storedToken.UserId);
        if (user is null)
        {
            throw new UnauthorizedException("User associated with this token no longer exists.");
        }

        // Rotate refresh token: revoke the used token before issuing a replacement.
        storedToken.RevokedAt = DateTime.UtcNow;

        return await IssueTokenPairAsync(user, cancellationToken);
    }

    public async Task RevokeRefreshTokenAsync(
        string refreshToken,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(
                rt => rt.Token == refreshToken && rt.UserId == userId,
                cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            throw new NotFoundException("Active refresh token not found.");
        }

        storedToken.RevokedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<AuthResponseDto> IssueTokenPairAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(
            user.Id,
            user.Email!,
            user.FullName,
            roles);

        var (refreshTokenValue, refreshExpiresAt) = _tokenService.GenerateRefreshToken();

        var refreshTokenEntity = new RefreshToken
        {
            Token = refreshTokenValue,
            ExpiresAt = refreshExpiresAt,
            CreatedAt = DateTime.UtcNow,
            UserId = user.Id
        };

        await _dbContext.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            RefreshToken = refreshTokenValue,
            RefreshTokenExpiresAt = refreshExpiresAt,
            UserId = user.Id,
            Email = user.Email!,
            FullName = user.FullName,
            Roles = roles.ToList().AsReadOnly()
        };
    }
}
