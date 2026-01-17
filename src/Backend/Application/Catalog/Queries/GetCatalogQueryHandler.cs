using MediatR;
using Application.Catalog.Dtos;
using Application.Common.Interfaces;

namespace Application.Catalog.Queries;

public class GetCatalogQueryHandler : IRequestHandler<GetCatalogQuery, CatalogResultDto>
{
    private readonly IVtexCatalogService _vtexCatalogService;

    public GetCatalogQueryHandler(IVtexCatalogService vtexCatalogService)
    {
        _vtexCatalogService = vtexCatalogService;
    }

    public async Task<CatalogResultDto> Handle(GetCatalogQuery request, CancellationToken cancellationToken)
    {
        // Use default shopKey for backward compatibility (can be configured)
        var defaultShopKey = "mercury"; // Default seller
        var products = await _vtexCatalogService.SearchProductsAsync(
            defaultShopKey,
            null, // category
            request.SearchTerm,
            request.Page,
            request.PageSize,
            cancellationToken);

        var productDtos = products.Select(p => new ProductDto(
            p.Id,
            p.VtexProductId,
            p.Name,
            p.Description,
            p.Price,
            p.Brand,
            p.Category,
            p.Images,
            p.Link
        )).ToList();

        return new CatalogResultDto(
            productDtos,
            products.Count,
            request.Page,
            request.PageSize
        );
    }
}
