using ProductCatalogApi.Domain.Common;
using ProductCatalogApi.Domain.Entities;

namespace ProductCatalogApi.Domain.Interfaces;

/// <summary>
/// Persistence abstraction for Product aggregate operations.
/// </summary>
public interface IProductRepository
{
    Task<PagedResult<Product>> GetPagedAsync(PaginationParams paginationParams, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default);

    Task UpdateAsync(Product product, CancellationToken cancellationToken = default);

    Task DeleteAsync(Product product, CancellationToken cancellationToken = default);
}
