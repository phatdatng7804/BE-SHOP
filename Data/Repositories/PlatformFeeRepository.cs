namespace PeShop.Data.Repositories;
using PeShop.Models.Entities;
using PeShop.Data.Repositories.Interfaces;
using PeShop.Data.Contexts;
using Microsoft.EntityFrameworkCore;
public class PlatformFeeRepository : IPlatformFeeRepository
{
    private readonly PeShopDbContext _context;
    public PlatformFeeRepository(PeShopDbContext context)
    {
        _context = context;
    }
    public async Task<decimal> GetPlatformFeeByCategoryIdAsync(string categoryId)
    {
        var fee = await _context.PlatformFees
            .AsNoTracking()
            .Where(p => p.CategoryId == categoryId && p.IsActive == true)
            .Select(p => p.Fee)
            .FirstOrDefaultAsync();
        
        return fee; // uint implicitly converts to decimal
    }

    public async Task<Dictionary<string, decimal>> GetPlatformFeesByCategoryIdsAsync(List<string> categoryIds)
    {
        if (categoryIds == null || !categoryIds.Any())
        {
            return new Dictionary<string, decimal>();
        }

        var fees = await _context.PlatformFees
            .AsNoTracking()
            .Where(p => categoryIds.Contains(p.CategoryId) && p.IsActive == true)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Fee = (decimal)g.Select(p => p.Fee).FirstOrDefault() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Fee);

        return fees;
    }

    public async Task<PlatformFee> CreateAsync(PlatformFee platformFee)
    {
        _context.PlatformFees.Add(platformFee);
        await _context.SaveChangesAsync();
        return platformFee;
    }

    public async Task<PlatformFee?> GetByIdAsync(uint id)
    {
        return await _context.PlatformFees.FindAsync(id);
    }

    public async Task<List<PlatformFee>> GetAllAsync()
    {
        return await _context.PlatformFees
            .OrderByDescending(p => p.IsActive)
            .ThenByDescending(p => p.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<(List<PlatformFee> Data, int TotalCount)> GetAllAsync(int page, int pageSize, string? categoryId)
    {
        var query = _context.PlatformFees.AsQueryable();

        if (!string.IsNullOrWhiteSpace(categoryId))
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        var totalCount = await query.CountAsync();

        var data = await query
            .OrderByDescending(p => p.IsActive)
            .ThenByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync();

        return (data, totalCount);
    }

    public async Task<List<PlatformFee>> GetByCategoryIdAsync(string categoryId)
    {
        return await _context.PlatformFees
            .Where(p => p.CategoryId == categoryId)
            .OrderByDescending(p => p.IsActive)
            .ThenByDescending(p => p.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<(List<PlatformFee> Data, int TotalCount)> GetByCategoryIdAsync(string categoryId, int page, int pageSize)
    {
        var query = _context.PlatformFees
            .Where(p => p.CategoryId == categoryId);

        var totalCount = await query.CountAsync();

        var data = await query
            .OrderByDescending(p => p.IsActive)
            .ThenByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync();

        return (data, totalCount);
    }

    public async Task<PlatformFee> UpdateAsync(PlatformFee platformFee)
    {
        _context.PlatformFees.Update(platformFee);
        await _context.SaveChangesAsync();
        return platformFee;
    }

    public async Task DeactivateOthersByCategoryIdAsync(string categoryId, uint excludeId)
    {
        var others = await _context.PlatformFees
            .Where(p => p.CategoryId == categoryId && p.Id != excludeId && p.IsActive == true)
            .ToListAsync();
        
        foreach (var item in others)
        {
            item.IsActive = false;
            item.UpdatedAt = DateTime.Now;
        }
        
        await _context.SaveChangesAsync();
    }
}   