using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProductCatalogApi.Infrastructure.Identity;
using ProductCatalogApi.Infrastructure.Settings;

namespace ProductCatalogApi.Infrastructure.Persistence;

/// <summary>
/// Applies pending EF Core migrations and seeds default roles and the initial Admin user.
/// Safe to execute on every application startup (idempotent).
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        try
        {
            var dbContext = services.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.MigrateAsync();
            logger.LogInformation("Database migrations applied successfully.");

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var adminSettings = services.GetRequiredService<IOptions<AdminSeedSettings>>().Value;

            // 1. Seed Roles
            string[] defaultRoles = new[] { Roles.Admin, Roles.User };
            foreach (var roleName in defaultRoles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                    if (!roleResult.Succeeded)
                    {
                        var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                        logger.LogError("Failed to create role {Role}: {Errors}", roleName, errors);
                    }
                    else
                    {
                        logger.LogInformation("Seeded role: {Role}", roleName);
                    }
                }
            }

            // 2. Seed Default Admin Account
            if (string.IsNullOrWhiteSpace(adminSettings.Email) || string.IsNullOrWhiteSpace(adminSettings.Password))
            {
                logger.LogWarning(
                    "AdminSeed:Email or AdminSeed:Password is not configured. Skipping Admin user seeding.");
                return;
            }

            var existingAdmin = await userManager.FindByEmailAsync(adminSettings.Email);
            if (existingAdmin is null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = adminSettings.Email,
                    Email = adminSettings.Email,
                    FullName = adminSettings.FullName,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(adminUser, adminSettings.Password);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    logger.LogError("Failed to seed Admin user: {Errors}", errors);
                    return;
                }

                await userManager.AddToRolesAsync(adminUser, new[] { Roles.Admin, Roles.User });
                logger.LogInformation("Seeded default Admin account: {Email}", adminSettings.Email);
            }
            else if (!await userManager.IsInRoleAsync(existingAdmin, Roles.Admin))
            {
                await userManager.AddToRoleAsync(existingAdmin, Roles.Admin);
                logger.LogInformation("Assigned Admin role to existing user: {Email}", adminSettings.Email);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while migrating or seeding the database.");
            throw;
        }
    }
}
