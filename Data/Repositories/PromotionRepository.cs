using PeShop.Data.Repositories.Interfaces;
using PeShop.Models.Entities;
using PeShop.Data.Contexts;
using Microsoft.EntityFrameworkCore;
using Models.Enums;
using PeShop.Models.Enums;
using PeShop.Interfaces;
using PeShop.Constants;
using System.Text.Json;
namespace PeShop.Data.Repositories;

public class PromotionRepository : IPromotionRepository
{
    private readonly PeShopDbContext _context;
    private readonly IRedisUtil _redisUtil;
    public PromotionRepository(PeShopDbContext context, IRedisUtil redisUtil)
    {
        _context = context;
        _redisUtil = redisUtil;
    }
    public async Task<List<Product?>> GetProductInPromotionAsync(string productId, string shopId)
    {
        var products = await _context.PromotionRules
        .Include(p => p.Product)
        .Include(p => p.Promotion)
        .Where(p => p.ProductId == productId
            && p.Promotion!.ShopId == shopId
            && p.Product!.Status == ProductStatus.Active
            && p.Promotion!.Status == PromotionStatus.Active)
        .AsNoTracking()
        .ToListAsync();
        return products.Select(p => p.Product).Where(p => p != null).ToList();
    }
    public async Task<List<Promotion?>> GetPromotionByProductAsync(string productId)
    {
        var promotions = await _context.Promotions
        .Include(p => p.PromotionRules)
            .ThenInclude(r => r.Product)
        .Include(p => p.PromotionGifts)
            .ThenInclude(g => g.Product)
        .Where(p => p.Status == PromotionStatus.Active)
        .Where(p => p.PromotionRules.Any(r => r.ProductId == productId && r.Product != null && r.Product.Status == ProductStatus.Active))
        .AsNoTracking()
        .ToListAsync();
        Console.WriteLine(string.Join(", ", promotions.Select(p => p.Id)));
        return promotions.Cast<Promotion?>().ToList();
    }
    public async Task<bool> HasPromotionAsync(string productId)
    {
        return await _context.PromotionRules
            .Include(r => r.Product)
            .Include(r => r.Promotion)
            .AnyAsync(r => r.ProductId == productId
                        && r.Product != null && r.Product.Status == ProductStatus.Active
                        && r.Promotion != null && r.Promotion.Status == PromotionStatus.Active);
    }
    public async Task<Dictionary<string, bool>> HasPromotionsForProductsAsync(List<string> productIds)
    {
        if (productIds == null || !productIds.Any())
        {
            return new Dictionary<string, bool>();
        }

        // Filter out null/empty productIds
        var validProductIds = productIds.Where(id => !string.IsNullOrEmpty(id)).ToList();
        if (!validProductIds.Any())
        {
            return new Dictionary<string, bool>();
        }

        // Get promotion product IDs từ Redis
        List<string> promotionProductIds = new List<string>();
        try
        {
            var redisKey = KeyConstants.PromotionProductIds;
            var redisValue = await _redisUtil.GetAsync(redisKey);
            
            if (!string.IsNullOrEmpty(redisValue))
            {
                promotionProductIds = JsonSerializer.Deserialize<List<string>>(redisValue) ?? new List<string>();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting promotion_product_ids from Redis: {ex.Message}");
            // Nếu lỗi khi get từ Redis, trả về tất cả false
            return validProductIds.ToDictionary(id => id, id => false);
        }

        // Tạo dictionary với tất cả productIds, mặc định false
        var result = validProductIds.ToDictionary(id => id, id => false);
        // Console.WriteLine($"[DEBUG] Promotion product IDs: {JsonSerializer.Serialize(promotionProductIds)}");
        // Set true cho các products có promotion (nằm trong list từ Redis)
        foreach (var productId in validProductIds)
        {
            if (promotionProductIds.Contains(productId))
            {
                result[productId] = true;
            }
        }

        return result;
    }
    public async Task<List<Promotion?>> GetPromotionsByShopAsync(string shopId)
    {
        var promotions = await _context.Promotions
            .Include(p => p.PromotionRules)
                .ThenInclude(r => r.Product)
            .Include(p => p.PromotionGifts)
                .ThenInclude(g => g.Product)
            .Where(p => p.ShopId == shopId && p.Status == PromotionStatus.Active)
            .Select(p => new {
                Promotion = p,
                // filter out inactive products in rules and gifts
                Rules = p.PromotionRules.Where(r => r.Product != null && r.Product.Status == ProductStatus.Active).ToList(),
                Gifts = p.PromotionGifts.Where(g => g.IsDeleted != true && (g.Product == null || g.Product.Status == ProductStatus.Active)).ToList()
            })
            .AsNoTracking()
            .ToListAsync();

        // Rehydrate promotions with filtered collections to avoid inactive products leaking
        var result = promotions.Select(x => {
            x.Promotion.PromotionRules = x.Rules;
            x.Promotion.PromotionGifts = x.Gifts;
            return x.Promotion;
        }).ToList();
        return result.Cast<Promotion?>().ToList();
    }
    public async Task<Promotion?> GetPromotionByIdAsync(string promotionId)
    {
        return await _context.Promotions.FindAsync(promotionId);
    }
    public async Task<bool> UpdatePromotionAsync(Promotion promotion)
    {
        _context.Promotions.Update(promotion);
        if (await _context.SaveChangesAsync() > 0) return true;
        else return false;
    }
    public async Task<bool> CreatePromotionUsageAsync(PromotionUsage promotionUsage)
    {
        await _context.PromotionUsages.AddAsync(promotionUsage);
        
        // // Tăng used_count trong Promotion nếu có PromotionId
        // if (!string.IsNullOrEmpty(promotionUsage.PromotionId))
        // {
        //     var promotion = await _context.Promotions.FindAsync(promotionUsage.PromotionId);
        //     if (promotion != null)
        //     {
        //         promotion.UsedCount = (promotion.UsedCount ?? 0) + 1;
        //         promotion.UpdatedAt = DateTime.Now;
        //         _context.Promotions.Update(promotion);
        //     }
        // }
        
        if (await _context.SaveChangesAsync() > 0) return true;
        else return false;
    }

    public async Task<bool> CreatePromotionUsageWithoutIncrementAsync(PromotionUsage promotionUsage)
    {
        // Tạo PromotionUsage mà không tăng used_count (đã được tăng trước đó)
        await _context.PromotionUsages.AddAsync(promotionUsage);
        if (await _context.SaveChangesAsync() > 0) return true;
        else return false;
    }
}