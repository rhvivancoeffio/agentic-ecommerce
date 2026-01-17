namespace Domain.Entities;

public class ProductRequest
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; } // GUID generado determinísticamente desde VTEX
    public string VtexProductId { get; set; } = string.Empty; // ID del producto en VTEX
    public string ProductName { get; set; } = string.Empty;
    public string ProductImage { get; set; } = string.Empty;
    public decimal ProductPrice { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string SessionId { get; set; } = string.Empty; // ChatGPT widgetSessionId
    public decimal SuggestedPrice { get; set; }
    public decimal? AdminAcceptedPrice { get; set; }
    public ProductRequestStatus Status { get; set; } = ProductRequestStatus.Pending;
    public string? AdminComment { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public enum ProductRequestStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2
}
