using MediatR;
using Application.Common.Interfaces;

namespace Application.Sellers.Queries;

public class GetAvailableBrandsQueryHandler : IRequestHandler<GetAvailableBrandsQuery, GetAvailableBrandsResult>
{
    private readonly IVtexCatalogService _vtexCatalogService;

    public GetAvailableBrandsQueryHandler(IVtexCatalogService vtexCatalogService)
    {
        _vtexCatalogService = vtexCatalogService;
    }

    public async Task<GetAvailableBrandsResult> Handle(GetAvailableBrandsQuery request, CancellationToken cancellationToken)
    {
        var brands = await _vtexCatalogService.GetBrandsAsync(request.ShopKey, cancellationToken);
        
        return new GetAvailableBrandsResult(brands.ToList());
    }
}
