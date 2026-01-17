using Microsoft.EntityFrameworkCore;
using Domain.Repositories;
using Domain.Entities;

namespace Infrastructure.Persistence.Repositories;

public class SellerRepository : ISellerRepository
{
    private readonly ApplicationDbContext _context;

    public SellerRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Seller>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Sellers
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Seller?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Sellers
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<Seller?> GetByShopKeyAsync(string shopKey, CancellationToken cancellationToken = default)
    {
        return await _context.Sellers
            .FirstOrDefaultAsync(s => EF.Functions.ILike(s.ShopKey, shopKey), cancellationToken);
    }

    public async Task AddAsync(Seller seller, CancellationToken cancellationToken = default)
    {
        await _context.Sellers.AddAsync(seller, cancellationToken);
    }

    public async Task UpdateAsync(Seller seller, CancellationToken cancellationToken = default)
    {
        _context.Sellers.Update(seller);
        await Task.CompletedTask;
    }

    public async Task DeleteAsync(Seller seller, CancellationToken cancellationToken = default)
    {
        _context.Sellers.Remove(seller);
        await Task.CompletedTask;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
