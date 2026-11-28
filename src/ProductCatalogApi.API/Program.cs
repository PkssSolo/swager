using System.Reflection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi.Models;
using ProductCatalogApi.API.Filters;
using ProductCatalogApi.API.Middleware;
using ProductCatalogApi.Application;
using ProductCatalogApi.Infrastructure;
using ProductCatalogApi.Infrastructure.Persistence;

try
{
    var builder = WebApplication.CreateBuilder(args);

    // 1. Clean Architecture Layer Registration
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // 2. Controllers + Automatic FluentValidation Action Filter
    builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ValidationActionFilter>();
    });

    // 3. Reverse Proxy Header Support (required for IIS/MonsterASP and Render TLS termination)
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    });

    // 4. CORS Configuration (permissive in Development, allow-list in Production)
    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? Array.Empty<string>();

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DevelopmentCors", policy =>
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .WithExposedHeaders("X-Pagination"));

        options.AddPolicy("ProductionCors", policy =>
        {
            if (allowedOrigins.Length > 0)
            {
                policy.WithOrigins(allowedOrigins)
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .WithExposedHeaders("X-Pagination");
            }
            else
            {
                // Deny cross-origin requests by default if no production origins are explicitly configured.
                policy.SetIsOriginAllowed(_ => false);
            }
        });
    });

    // 5. Health Checks
    builder.Services.AddHealthChecks();

    // 6. Swagger / OpenAPI Configuration with JWT Bearer Authorize Button
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Product Catalog API",
            Version = "v1",
            Description = "ASP.NET Core 6 Web API with Clean Architecture, ASP.NET Core Identity, " +
                          "JWT Authentication, Refresh Token Rotation, RBAC, and EF Core SQL Server."
        });

        // NOTE: Using SecuritySchemeType.Http with Scheme = "bearer" enables Swagger UI to
        // automatically prepend the "Bearer " prefix so users paste ONLY the raw JWT token.
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Description = "Paste ONLY your JWT access token below (Swagger automatically adds 'Bearer ').",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    var app = builder.Build();
    app.Logger.LogInformation("Starting ProductCatalogApi...");

    // 7. Apply EF Core Migrations & Seed Roles/Admin User on Startup (skip during 'dotnet ef' design-time commands)
    var isEfDesignTime = string.Equals(
        Assembly.GetEntryAssembly()?.GetName().Name,
        "ef",
        StringComparison.OrdinalIgnoreCase);

    var autoMigrate = builder.Configuration.GetValue("Database:AutoMigrate", true);
    if (autoMigrate && !isEfDesignTime)
    {
        await DbInitializer.InitializeAsync(app.Services);
    }

    // 8. HTTP Request Pipeline (middleware order is critical)
    app.UseForwardedHeaders();
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    // Enable Swagger UI in ALL environments (Development and Production) as required.
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Product Catalog API v1");
        options.RoutePrefix = "swagger";
        options.DisplayRequestDuration();
        options.EnablePersistAuthorization();
    });

    app.UseCors(app.Environment.IsDevelopment() ? "DevelopmentCors" : "ProductionCors");
    app.UseMiddleware<AuthRateLimitMiddleware>();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    // Redirect root URL directly to Swagger UI for convenient live verification.
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

    app.Run();
}
catch (Exception ex) when (ex.GetType().Name != "StopTheHostException")
{
    Console.Error.WriteLine($"ProductCatalogApi terminated unexpectedly: {ex}");
    throw;
}
