using MediatR;
using Domain.Repositories;

namespace Application.ProductRequests.Commands;

public class DeleteProductRequestCommandHandler : IRequestHandler<DeleteProductRequestCommand>
{
    private readonly IProductRequestRepository _repository;

    public DeleteProductRequestCommandHandler(IProductRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task Handle(DeleteProductRequestCommand request, CancellationToken cancellationToken)
    {
        var productRequest = await _repository.GetByIdAsync(request.RequestId, cancellationToken);
        
        if (productRequest == null)
            throw new InvalidOperationException($"Product request with id {request.RequestId} not found");

        await _repository.DeleteAsync(productRequest, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
    }
}
