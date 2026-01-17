using Domain.Entities;

namespace Application.Common.Interfaces;

public interface IVtexCatalogService
{
    Task<List<Product>> SearchProductsAsync(string shopKey, string? category, string? searchTerm, int page, int pageSize, CancellationToken cancellationToken);
    Task<Product?> GetProductByIdAsync(string vtexProductId, CancellationToken cancellationToken);
    Task<IEnumerable<string>> GetCategoriesAsync(string shopKey, CancellationToken cancellationToken);
    Task<IEnumerable<string>> GetBrandsAsync(string shopKey, CancellationToken cancellationToken);
}
