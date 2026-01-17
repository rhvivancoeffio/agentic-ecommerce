using MediatR;

namespace Application.Sellers.Queries;

public record GetAvailableCategoriesQuery(string ShopKey) : IRequest<GetAvailableCategoriesResult>;

public record GetAvailableCategoriesResult(List<string> Categories);
