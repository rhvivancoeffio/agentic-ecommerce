using MediatR;

namespace Application.Sellers.Queries;

public record GetAvailableBrandsQuery(string ShopKey) : IRequest<GetAvailableBrandsResult>;

public record GetAvailableBrandsResult(List<string> Brands);
