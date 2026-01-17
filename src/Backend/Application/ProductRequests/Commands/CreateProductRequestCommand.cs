using MediatR;

namespace Application.ProductRequests.Commands;

public record CreateProductRequestCommand(
    Guid ProductId,
    string VtexProductId,
    string ProductName,
    string ProductImage,
    decimal ProductPrice,
    string UserEmail,
    string UserName,
    string SessionId, // ChatGPT widgetSessionId
    decimal SuggestedPrice
) : IRequest<Guid>;
