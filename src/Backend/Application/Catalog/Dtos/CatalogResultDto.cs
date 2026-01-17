namespace Application.Catalog.Dtos;

public record CatalogResultDto(
    List<ProductDto> Products,
    int TotalCount,
    int Page,
    int PageSize
);

public record ProductDto(
    Guid Id,
    string VtexProductId,
    string Name,
    string Description,
    decimal Price,
    string Brand,
    string Category,
    List<string> Images,
    string Link
);
