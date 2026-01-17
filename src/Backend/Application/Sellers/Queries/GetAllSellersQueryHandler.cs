using MediatR;
using Application.Sellers.Dtos;
using Domain.Repositories;

namespace Application.Sellers.Queries;

public class GetAllSellersQueryHandler : IRequestHandler<GetAllSellersQuery, List<SellerDto>>
{
    private readonly ISellerRepository _sellerRepository;

    public GetAllSellersQueryHandler(ISellerRepository sellerRepository)
    {
        _sellerRepository = sellerRepository;
    }

    public async Task<List<SellerDto>> Handle(GetAllSellersQuery request, CancellationToken cancellationToken)
    {
        var sellers = await _sellerRepository.GetAllAsync(cancellationToken);

        return sellers.Select(s => new SellerDto(
            s.Id,
            s.ShopKey,
            s.Name,
            s.Provider,
            s.IsActive
        )).ToList();
    }
}
