namespace ProductCatalogApi.Domain.Common;

/// <summary>
/// Query parameters for paginated endpoints (e.g., ?pageNumber=1&pageSize=10).
/// Automatically clamps values to safe bounds to prevent unbounded database reads.
/// </summary>
public class PaginationParams
{
    private const int MaxPageSize = 100;
    private int _pageNumber = 1;
    private int _pageSize = 10;

    public int PageNumber
    {
        get => _pageNumber;
        set => _pageNumber = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value switch
        {
            < 1 => 10,
            > MaxPageSize => MaxPageSize,
            _ => value
        };
    }
}
