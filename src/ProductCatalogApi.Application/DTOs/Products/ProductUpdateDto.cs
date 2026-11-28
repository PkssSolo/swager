namespace ProductCatalogApi.Application.DTOs.Products;

public class ProductUpdateDto
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }
}
