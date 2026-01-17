using MediatR;
using Application.Sellers.Dtos;

namespace Application.Sellers.Queries;

public record GetSellerByShopKeyQuery(string ShopKey) : IRequest<SellerDto?>;
