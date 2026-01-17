using MediatR;
using Application.Sellers.Dtos;

namespace Application.Sellers.Queries;

public record GetAllSellersQuery() : IRequest<List<SellerDto>>;
