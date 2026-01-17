using Domain.Entities;

namespace Domain.Repositories;

public interface ISellerRepository
{
    Task<IEnumerable<Seller>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Seller?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Seller?> GetByShopKeyAsync(string shopKey, CancellationToken cancellationToken = default);
    Task AddAsync(Seller seller, CancellationToken cancellationToken = default);
    Task UpdateAsync(Seller seller, CancellationToken cancellationToken = default);
    Task DeleteAsync(Seller seller, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
