using Domain.Entities;

namespace Domain.Repositories;

public interface IProductRequestRepository
{
    Task<ProductRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<List<ProductRequest>> GetByUserEmailAsync(string userEmail, CancellationToken cancellationToken);
    Task<List<ProductRequest>> GetBySessionIdAsync(string sessionId, CancellationToken cancellationToken);
    Task AddAsync(ProductRequest productRequest, CancellationToken cancellationToken);
    Task UpdateAsync(ProductRequest productRequest, CancellationToken cancellationToken);
    Task DeleteAsync(ProductRequest productRequest, CancellationToken cancellationToken);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
