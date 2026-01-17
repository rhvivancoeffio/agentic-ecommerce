using MediatR;
using Application.Sellers.Dtos;
using Domain.Repositories;

namespace Application.Sellers.Queries;

public class GetSellerByShopKeyQueryHandler : IRequestHandler<GetSellerByShopKeyQuery, SellerDto?>
{
    private readonly ISellerRepository _sellerRepository;

    public GetSellerByShopKeyQueryHandler(ISellerRepository sellerRepository)
    {
        _sellerRepository = sellerRepository;
    }

    public async Task<SellerDto?> Handle(GetSellerByShopKeyQuery request, CancellationToken cancellationToken)
    {
        var seller = await _sellerRepository.GetByShopKeyAsync(request.ShopKey, cancellationToken);
        
        if (seller == null)
            return null;

        return new SellerDto(
            seller.Id,
            seller.ShopKey,
            seller.Name,
            seller.Provider,
            seller.IsActive
        );
    }
}
