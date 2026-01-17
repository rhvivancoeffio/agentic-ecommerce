using MediatR;

namespace Application.ProductRequests.Commands;

public record UpdateProductRequestCommand(
    Guid RequestId,
    decimal SuggestedPrice
) : IRequest;
