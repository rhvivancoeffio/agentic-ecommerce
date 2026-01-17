using Microsoft.EntityFrameworkCore;
using Domain.Repositories;
using Domain.Entities;

namespace Infrastructure.Persistence.Repositories;

public class ProductRequestRepository : IProductRequestRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ProductRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.ProductRequests
            .FirstOrDefaultAsync(pr => pr.Id == id, cancellationToken);
    }

    public async Task<List<ProductRequest>> GetByUserEmailAsync(string userEmail, CancellationToken cancellationToken)
    {
        return await _context.ProductRequests
            .Where(pr => pr.UserEmail == userEmail)
            .OrderByDescending(pr => pr.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProductRequest>> GetBySessionIdAsync(string sessionId, CancellationToken cancellationToken)
    {
        return await _context.ProductRequests
            .Where(pr => pr.SessionId == sessionId)
            .OrderByDescending(pr => pr.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ProductRequest productRequest, CancellationToken cancellationToken)
    {
        await _context.ProductRequests.AddAsync(productRequest, cancellationToken);
    }

    public async Task UpdateAsync(ProductRequest productRequest, CancellationToken cancellationToken)
    {
        _context.ProductRequests.Update(productRequest);
        await Task.CompletedTask;
    }

    public async Task DeleteAsync(ProductRequest productRequest, CancellationToken cancellationToken)
    {
        _context.ProductRequests.Remove(productRequest);
        await Task.CompletedTask;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
