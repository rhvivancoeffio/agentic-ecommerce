using MediatR;
using Domain.Repositories;

namespace Application.ProductRequests.Commands;

public class UpdateProductRequestCommandHandler : IRequestHandler<UpdateProductRequestCommand>
{
    private readonly IProductRequestRepository _repository;

    public UpdateProductRequestCommandHandler(IProductRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task Handle(UpdateProductRequestCommand request, CancellationToken cancellationToken)
    {
        var productRequest = await _repository.GetByIdAsync(request.RequestId, cancellationToken);
        
        if (productRequest == null)
            throw new InvalidOperationException($"Product request with id {request.RequestId} not found");

        productRequest.SuggestedPrice = request.SuggestedPrice;
        productRequest.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(productRequest, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
    }
}
