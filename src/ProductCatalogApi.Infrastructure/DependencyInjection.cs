using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using ProductCatalogApi.Application.Interfaces;
using ProductCatalogApi.Domain.Interfaces;
using ProductCatalogApi.Infrastructure.Identity;
using ProductCatalogApi.Infrastructure.Persistence;
using ProductCatalogApi.Infrastructure.Repositories;
using ProductCatalogApi.Infrastructure.Services;
using ProductCatalogApi.Infrastructure.Settings;

namespace ProductCatalogApi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. Strongly-typed settings
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<AdminSeedSettings>(configuration.GetSection(AdminSeedSettings.SectionName));

        // 2. Entity Framework Core with SQL Server (with transient-fault resiliency for cloud DBs)
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is not configured. Set it via user-secrets (dev) or environment variables (prod).");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            }));

        // 3. ASP.NET Core Identity with strong password policy & account lockout
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            // Password policy
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;
            options.Password.RequiredUniqueChars = 4;

            // Lockout policy (brute-force protection)
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;

            // User & SignIn policy
            options.User.RequireUniqueEmail = true;

            // Disabled here for academic/API testing simplicity.
            // To enable in production: set RequireConfirmedEmail = true, implement an email sender
            // (e.g., SendGrid/SMTP), generate tokens via UserManager.GenerateEmailConfirmationTokenAsync,
            // and expose a GET /api/auth/confirm-email endpoint calling UserManager.ConfirmEmailAsync.
            options.SignIn.RequireConfirmedEmail = false;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        // 4. JWT Bearer Authentication (MUST be configured AFTER AddIdentity so JWT overrides cookie defaults)
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
            ?? throw new InvalidOperationException("JwtSettings section is missing from configuration.");

        if (string.IsNullOrWhiteSpace(jwtSettings.Secret) ||
            Encoding.UTF8.GetByteCount(jwtSettings.Secret) < 32)
        {
            throw new InvalidOperationException(
                "JwtSettings:Secret must be at least 32 UTF-8 bytes (256 bits). " +
                "Configure it with 'dotnet user-secrets' in Development or 'JwtSettings__Secret' in Production.");
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret));

        // Preserve standard RFC 7519 claim names ("sub", "email", "role", "jti", "iat").
        JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            foreach (var handler in options.SecurityTokenValidators.OfType<JwtSecurityTokenHandler>())
            {
                handler.MapInboundClaims = false;
            }

            options.SaveToken = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,
                ClockSkew = TimeSpan.Zero, // Enforce exact token expiration with no 5-minute grace window
                NameClaimType = JwtRegisteredClaimNames.Sub,
                RoleClaimType = "role"
            };
        });

        // 5. Repositories & Infrastructure Services
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
