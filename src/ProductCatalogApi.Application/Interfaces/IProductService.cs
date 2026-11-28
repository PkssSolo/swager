using ProductCatalogApi.Application.DTOs.Products;
using ProductCatalogApi.Domain.Common;

namespace ProductCatalogApi.Application.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductReadDto>> GetAllAsync(PaginationParams paginationParams, CancellationToken cancellationToken = default);

    Task<ProductReadDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ProductReadDto> CreateAsync(ProductCreateDto dto, string userId, CancellationToken cancellationToken = default);

    Task<ProductReadDto> UpdateAsync(int id, ProductUpdateDto dto, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
