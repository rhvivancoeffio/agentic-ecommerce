using Domain.Entities;

namespace Application.Sellers.Dtos;

public record SellerDto(
    Guid Id,
    string ShopKey,
    string Name,
    SellerProvider Provider,
    bool IsActive
);
