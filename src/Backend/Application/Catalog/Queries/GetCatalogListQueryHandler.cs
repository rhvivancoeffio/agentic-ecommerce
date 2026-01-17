using MediatR;
using Application.Catalog.Dtos;
using Application.Common.Interfaces;

namespace Application.Catalog.Queries;

public class GetCatalogListQueryHandler : IRequestHandler<GetCatalogListQuery, CatalogListResultDto>
{
    private readonly IVtexCatalogService _vtexCatalogService;

    public GetCatalogListQueryHandler(IVtexCatalogService vtexCatalogService)
    {
        _vtexCatalogService = vtexCatalogService;
    }

    public async Task<CatalogListResultDto> Handle(GetCatalogListQuery request, CancellationToken cancellationToken)
    {
        var products = await _vtexCatalogService.SearchProductsAsync(
            request.ShopKey,
            request.Category,
            request.SearchTerm,
            request.Page,
            request.PageSize,
            cancellationToken);

        var productDtos = products.Select(p => new CatalogProductDto(
            p.Id,
            p.VtexProductId,
            p.Name,
            p.Description,
            p.Price,
            p.Brand,
            p.Category,
            p.Images,
            p.Link,
            p.SKU ?? string.Empty,
            p.Stock,
            p.Features,
            p.Attributes
        )).ToList();

        return new CatalogListResultDto(
            productDtos,
            products.Count,
            request.Page,
            request.PageSize
        );
    }
}
