using MediatR;
using Application.ProductRequests.Dtos;
using Domain.Repositories;

namespace Application.ProductRequests.Queries;

public class GetRequestsBySessionIdQueryHandler : IRequestHandler<GetRequestsBySessionIdQuery, List<ProductRequestDto>>
{
    private readonly IProductRequestRepository _repository;

    public GetRequestsBySessionIdQueryHandler(IProductRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<ProductRequestDto>> Handle(GetRequestsBySessionIdQuery request, CancellationToken cancellationToken)
    {
        var requests = await _repository.GetBySessionIdAsync(request.SessionId, cancellationToken);

        return requests.Select(r => new ProductRequestDto(
            r.Id,
            r.ProductId,
            r.ProductName,
            r.ProductImage,
            r.SuggestedPrice,
            r.AdminAcceptedPrice,
            r.Status,
            r.AdminComment,
            r.CreatedAt
        )).ToList();
    }
}
