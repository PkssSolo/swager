using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ProductCatalogApi.Application.Interfaces;
using ProductCatalogApi.Application.Mappings;
using ProductCatalogApi.Application.Services;

namespace ProductCatalogApi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(MappingProfile).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IProductService, ProductService>();

        return services;
    }
}
