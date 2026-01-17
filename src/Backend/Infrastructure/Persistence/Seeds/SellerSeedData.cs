using Domain.Entities;

namespace Infrastructure.Persistence.Seeds;

public static class SellerSeedData
{
    public static List<Seller> GetSellers()
    {
        return new List<Seller>
        {
            new Seller
            {
                Id = Guid.Parse("a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d"),
                Name = "Coolbox",
                Provider = SellerProvider.Vtex,
                ShopKey = "coolbox",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Seller
            {
                Id = Guid.Parse("b2c3d4e5-f6a7-4b5c-9d0e-1f2a3b4c5d6e"),
                Name = "Shopstar",
                Provider = SellerProvider.Vtex,
                ShopKey = "mercury",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Seller
            {
                Id = Guid.Parse("c3d4e5f6-a7b8-4c5d-0e1f-2a3b4c5d6e7f"),
                Name = "Promart",
                Provider = SellerProvider.Vtex,
                ShopKey = "promart",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Seller
            {
                Id = Guid.Parse("d4e5f6a7-b8c9-4d5e-1f2a-3b4c5d6e7f8a"),
                Name = "Plaza Vea",
                Provider = SellerProvider.Vtex,
                ShopKey = "plazavea",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Seller
            {
                Id = Guid.Parse("e5f6a7b8-c9d0-4e5f-2a3b-4c5d6e7f8a9b"),
                Name = "OE",
                Provider = SellerProvider.Vtex,
                ShopKey = "oechsle",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Seller
            {
                Id = Guid.Parse("f6a7b8c9-d0e1-4f5a-3b4c-5d6e7f8a9b0c"),
                Name = "Wong",
                Provider = SellerProvider.Vtex,
                ShopKey = "wong",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Seller
            {
                Id = Guid.Parse("a7b8c9d0-e1f2-4a5b-4c5d-6e7f8a9b0c1d"),
                Name = "Metro",
                Provider = SellerProvider.Vtex,
                ShopKey = "metrope",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        };
    }
}
