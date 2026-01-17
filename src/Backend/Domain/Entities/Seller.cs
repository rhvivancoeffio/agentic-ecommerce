namespace Domain.Entities;

public class Seller
{
    public Guid Id { get; set; }
    public string ShopKey { get; set; } = string.Empty; // VTEX shop key (e.g., "vtexstore")
    public string Name { get; set; } = string.Empty;
    public SellerProvider Provider { get; set; } = SellerProvider.Vtex;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public enum SellerProvider
{
    Vtex = 0
}
