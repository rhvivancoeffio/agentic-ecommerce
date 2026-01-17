using MediatR;
using Application.ProductRequests.Dtos;
using Domain.Repositories;

namespace Application.ProductRequests.Queries;

public class GetUserRequestsQueryHandler : IRequestHandler<GetUserRequestsQuery, List<ProductRequestDto>>
{
    private readonly IProductRequestRepository _repository;

    public GetUserRequestsQueryHandler(IProductRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<ProductRequestDto>> Handle(GetUserRequestsQuery request, CancellationToken cancellationToken)
    {
        var requests = await _repository.GetByUserEmailAsync(request.UserEmail, cancellationToken);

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
