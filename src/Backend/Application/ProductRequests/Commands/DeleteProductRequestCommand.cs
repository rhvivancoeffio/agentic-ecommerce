using MediatR;

namespace Application.ProductRequests.Commands;

public record DeleteProductRequestCommand(Guid RequestId) : IRequest;
