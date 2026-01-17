using MediatR;
using Application.Common.Interfaces;

namespace Application.Sellers.Queries;

public class GetAvailableCategoriesQueryHandler : IRequestHandler<GetAvailableCategoriesQuery, GetAvailableCategoriesResult>
{
    private readonly IVtexCatalogService _vtexCatalogService;

    public GetAvailableCategoriesQueryHandler(IVtexCatalogService vtexCatalogService)
    {
        _vtexCatalogService = vtexCatalogService;
    }

    public async Task<GetAvailableCategoriesResult> Handle(GetAvailableCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await _vtexCatalogService.GetCategoriesAsync(request.ShopKey, cancellationToken);
        
        return new GetAvailableCategoriesResult(categories.ToList());
    }
}
