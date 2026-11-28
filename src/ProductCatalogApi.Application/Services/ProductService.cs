using AutoMapper;
using ProductCatalogApi.Application.DTOs.Products;
using ProductCatalogApi.Application.Interfaces;
using ProductCatalogApi.Domain.Common;
using ProductCatalogApi.Domain.Entities;
using ProductCatalogApi.Domain.Exceptions;
using ProductCatalogApi.Domain.Interfaces;

namespace ProductCatalogApi.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IMapper _mapper;

    public ProductService(IProductRepository productRepository, IMapper mapper)
    {
        _productRepository = productRepository;
        _mapper = mapper;
    }

    public async Task<PagedResult<ProductReadDto>> GetAllAsync(
        PaginationParams paginationParams,
        CancellationToken cancellationToken = default)
    {
        var pagedProducts = await _productRepository.GetPagedAsync(paginationParams, cancellationToken);

        return new PagedResult<ProductReadDto>
        {
            Items = _mapper.Map<IReadOnlyList<ProductReadDto>>(pagedProducts.Items),
            PageNumber = pagedProducts.PageNumber,
            PageSize = pagedProducts.PageSize,
            TotalCount = pagedProducts.TotalCount
        };
    }

    public async Task<ProductReadDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        return _mapper.Map<ProductReadDto>(product);
    }

    public async Task<ProductReadDto> CreateAsync(
        ProductCreateDto dto,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var product = _mapper.Map<Product>(dto);
        product.UserId = userId;
        product.CreatedAt = DateTime.UtcNow;

        var created = await _productRepository.AddAsync(product, cancellationToken);
        return _mapper.Map<ProductReadDto>(created);
    }

    public async Task<ProductReadDto> UpdateAsync(
        int id,
        ProductUpdateDto dto,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        // Enforce resource-level ownership: only the creator or an Admin can modify this product.
        if (!isAdmin && !string.Equals(product.UserId, currentUserId, StringComparison.Ordinal))
        {
            throw new ForbiddenException("You do not have permission to update this product.");
        }

        _mapper.Map(dto, product);
        product.UpdatedAt = DateTime.UtcNow;

        await _productRepository.UpdateAsync(product, cancellationToken);
        return _mapper.Map<ProductReadDto>(product);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        await _productRepository.DeleteAsync(product, cancellationToken);
    }
}
