namespace Application.Catalog.Dtos;

public record CatalogListResultDto(
    List<CatalogProductDto> Products,
    int TotalCount,
    int Page,
    int PageSize
);

public record CatalogProductDto(
    Guid Id,
    string VtexProductId,
    string Name,
    string Description,
    decimal Price,
    string Brand,
    string Category,
    List<string> Images,
    string Link,
    string? SKU = null,
    int? Stock = null,
    List<string>? Features = null,
    Dictionary<string, object>? Attributes = null
)
{
    // For backward compatibility - single image URL
    public string? ImageUrl => Images?.FirstOrDefault();
    
    // Multiple image URLs
    public List<string> ImageUrls => Images ?? new List<string>();
}
