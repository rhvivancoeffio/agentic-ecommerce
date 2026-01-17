using MediatR;
using Application.ProductRequests.Dtos;

namespace Application.ProductRequests.Queries;

public record GetRequestsBySessionIdQuery(string SessionId) : IRequest<List<ProductRequestDto>>;
