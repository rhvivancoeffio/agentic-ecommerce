namespace Domain.Entities;

public class Product
{
    public Guid Id { get; set; }
    public string VtexProductId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public List<string> Images { get; set; } = new();
    public string Link { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public int? Stock { get; set; }
    public List<string>? Features { get; set; }
    public Dictionary<string, object>? Attributes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
