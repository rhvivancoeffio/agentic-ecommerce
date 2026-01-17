using Domain.Entities;

namespace Application.ProductRequests.Dtos;

public record ProductRequestDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string ProductImage,
    decimal SuggestedPrice,
    decimal? AdminAcceptedPrice,
    ProductRequestStatus Status,
    string? AdminComment,
    DateTime CreatedAt
);
