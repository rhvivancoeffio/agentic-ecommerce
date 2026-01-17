using MediatR;
using Application.ProductRequests.Dtos;

namespace Application.ProductRequests.Queries;

public record GetUserRequestsQuery(string UserEmail) : IRequest<List<ProductRequestDto>>;
