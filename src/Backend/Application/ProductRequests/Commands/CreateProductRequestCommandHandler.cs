using MediatR;
using Domain.Repositories;
using Domain.Events;
using Application.Common.Interfaces;

namespace Application.ProductRequests.Commands;

public class CreateProductRequestCommandHandler : IRequestHandler<CreateProductRequestCommand, Guid>
{
    private readonly IProductRequestRepository _repository;
    private readonly IMessagePublisher _messagePublisher;

    public CreateProductRequestCommandHandler(
        IProductRequestRepository repository,
        IMessagePublisher messagePublisher)
    {
        _repository = repository;
        _messagePublisher = messagePublisher;
    }

    public async Task<Guid> Handle(CreateProductRequestCommand request, CancellationToken cancellationToken)
    {
        var productRequest = new Domain.Entities.ProductRequest
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            VtexProductId = request.VtexProductId,
            ProductName = request.ProductName,
            ProductImage = request.ProductImage,
            ProductPrice = request.ProductPrice,
            UserEmail = request.UserEmail,
            UserName = request.UserName,
            SessionId = request.SessionId,
            SuggestedPrice = request.SuggestedPrice,
            Status = Domain.Entities.ProductRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(productRequest, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        // Publish event to RabbitMQ
        var @event = new ProductRequestCreatedEvent(
            productRequest.Id,
            productRequest.ProductId,
            productRequest.UserEmail,
            productRequest.UserName,
            productRequest.SuggestedPrice
        );

        await _messagePublisher.PublishAsync(@event, cancellationToken);

        return productRequest.Id;
    }
}
