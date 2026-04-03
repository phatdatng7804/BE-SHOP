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
public class FlashSaleRepository : IFlashSaleRepository
{
    private readonly PeShopDbContext _context;
    private readonly IRedisUtil _redisUtil;
    public FlashSaleRepository(PeShopDbContext context, IRedisUtil redisUtil)
    {
        _context = context;
        _redisUtil = redisUtil;
    }
    public async Task<List<FlashSaleProduct>> GetFlashSalesAsync(int page, int pageSize, string flashSaleId)
    {
        return await _context.FlashSaleProducts
        .Include(f => f.Product)
        .Include(f => f.FlashSale)
        .Where(f => f.FlashSale != null && f.FlashSale.Id == flashSaleId)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .AsNoTracking()
        .ToListAsync();
    }
    public async Task<List<FlashSale>> GetFlashSalesTodayAsync(DateOnly dateTime)
    {
        var startDate = dateTime.ToDateTime(TimeOnly.MinValue);
        var endDate = dateTime.ToDateTime(TimeOnly.MaxValue);
        return await _context.FlashSales
        .Where(f => f.StartTime <= startDate && f.EndTime >= endDate)
        .AsNoTracking()
        .ToListAsync();
    }
    
    public async Task<Dictionary<string, bool>> HasFlashSalesForProductsAsync(List<string> productIds)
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

        var currentTime = DateTime.Now;

        // Debug: Query tất cả flash sale products không check điều kiện
        var allFlashSaleProducts = await _context.FlashSaleProducts
            .Include(fsp => fsp.Product)
            .Include(fsp => fsp.FlashSale)
            .Where(fsp => fsp.ProductId != null && validProductIds.Contains(fsp.ProductId))
            .AsNoTracking()
            .ToListAsync();

        Console.WriteLine($"[DEBUG] Total flash sale products found: {allFlashSaleProducts.Count}");
        foreach (var fsp in allFlashSaleProducts)
        {
            Console.WriteLine($"[DEBUG] ProductId: {fsp.ProductId}, FlashSaleId: {fsp.FlashSaleId}, Status: {fsp.FlashSale?.Status}, StartTime: {fsp.FlashSale?.StartTime}, EndTime: {fsp.FlashSale?.EndTime}, CurrentTime: {currentTime}");
        }

        var productsWithFlashSales = await _context.FlashSaleProducts
            .Include(fsp => fsp.Product)
            .Include(fsp => fsp.FlashSale)
            .Where(fsp => fsp.ProductId != null 
                        && validProductIds.Contains(fsp.ProductId)
                        && fsp.Product != null && fsp.Product.Status == ProductStatus.Active
                        && fsp.FlashSale != null 
                        && fsp.FlashSale.Status == FlashSaleStatus.Active
                        && fsp.FlashSale.StartTime <= currentTime
                        && fsp.FlashSale.EndTime >= currentTime)
            .Select(fsp => fsp.ProductId!)
            .Distinct()
            .AsNoTracking()
            .ToListAsync();

        Console.WriteLine($"[DEBUG] Products with active flash sales: {productsWithFlashSales.Count}");

        // Tạo dictionary với tất cả productIds, mặc định false
        var result = validProductIds.ToDictionary(id => id, id => false);
        
        // Set true cho các products có flash sale đang active
        foreach (var productId in productsWithFlashSales)
        {
            if (!string.IsNullOrEmpty(productId) && result.ContainsKey(productId))
            {
                result[productId] = true;
            }
        }

        return result;
    }
    
    public async Task<Dictionary<string, uint>> GetFlashSaleDiscountsForProductsAsync(List<string> productIds)
    {
        // Console.WriteLine($"[DEBUG] GetFlashSaleDiscountsForProductsAsync: {JsonSerializer.Serialize(productIds)}");
        if (productIds == null || !productIds.Any())
        {
            return new Dictionary<string, uint>();
        }

        // Filter out null/empty productIds
        var validProductIds = productIds.Where(id => !string.IsNullOrEmpty(id)).ToList();
        // Console.WriteLine($"[DEBUG-FLASH] Valid product IDs count: {validProductIds.Count}");
        if (!validProductIds.Any())
        {
            return new Dictionary<string, uint>();
        }

        // Get flash sale product IDs từ Redis
        List<string> flashSaleProductIds = new List<string>();
        try
        {
            var redisKey = KeyConstants.FlashSaleProductIds;
            // Console.WriteLine($"[DEBUG-FLASH] Reading Redis key: {redisKey}");
            var redisValue = await _redisUtil.GetAsync(redisKey);
            // Console.WriteLine($"[DEBUG-FLASH] Redis value: {redisValue ?? "NULL"}");
            if (!string.IsNullOrEmpty(redisValue))
            {
                flashSaleProductIds = JsonSerializer.Deserialize<List<string>>(redisValue) ?? new List<string>();
                // Console.WriteLine($"[DEBUG-FLASH] Parsed flash sale product IDs count: {flashSaleProductIds.Count}");
            }
            else
            {
                // Console.WriteLine($"[DEBUG-FLASH] Redis value is empty, returning empty dict");
                return new Dictionary<string, uint>();
            }
        }
        catch (Exception ex)
        {
            // Console.WriteLine($"Error getting flash_sale_product_ids from Redis: {ex.Message}");
            // Nếu lỗi khi get từ Redis, trả về empty dictionary
            return new Dictionary<string, uint>();
        }

        // Tạo dictionary với productId và discount
        // Chỉ lấy những product có trong list từ Redis
        var result = new Dictionary<string, uint>();
        // Console.WriteLine($"[DEBUG] Flash sale product IDs: {JsonSerializer.Serialize(flashSaleProductIds)}");
        foreach (var productId in validProductIds)
        {
            if (flashSaleProductIds.Contains(productId))
            {
                // Nếu có trong Redis list, có thể cần query discount từ DB hoặc trả về 0
                // Để đơn giản, trả về 0 (hoặc có thể query discount từ DB nếu cần)
                // result[productId] = 0;
                
                // Hoặc query discount từ DB cho những product có flash sale
                // Tạm thời để trống, sẽ cần query từ DB nếu cần discount value
            }
        }

        // Query discount từ DB cho những product có flash sale (trong Redis list)
        if (flashSaleProductIds.Any() && validProductIds.Any(id => flashSaleProductIds.Contains(id)))
        {
            var productsToQuery = validProductIds.Where(id => flashSaleProductIds.Contains(id)).ToList();
            var currentTime = DateTime.Now;

            var flashSaleDiscounts = await _context.FlashSaleProducts
                .Include(fsp => fsp.Product)
                .Include(fsp => fsp.FlashSale)
                .Where(fsp => fsp.ProductId != null 
                            && productsToQuery.Contains(fsp.ProductId)
                            && fsp.Product != null && fsp.Product.Status == ProductStatus.Active
                            && fsp.FlashSale != null 
                            && fsp.FlashSale.Status == FlashSaleStatus.Active
                            && fsp.FlashSale.StartTime <= currentTime
                            && fsp.FlashSale.EndTime >= currentTime
                            && fsp.PercentDecrease != null)
                .Select(fsp => new { ProductId = fsp.ProductId!, PercentDecrease = fsp.PercentDecrease!.Value })
                .AsNoTracking()
                .ToListAsync();

            // Tạo dictionary với productId và percent_decrease
            foreach (var item in flashSaleDiscounts)
            {
                if (!string.IsNullOrEmpty(item.ProductId) && !result.ContainsKey(item.ProductId))
                {
                    result[item.ProductId] = item.PercentDecrease;
                }
            }
        }

        return result;
    }

    public async Task<FlashSaleProduct?> GetActiveFlashSaleProductAsync(string productId)
    {
        var currentTime = DateTime.Now;
        
        return await _context.FlashSaleProducts
            .Include(fsp => fsp.Product)
            .Include(fsp => fsp.FlashSale)
            .Where(fsp => fsp.ProductId == productId
                        && fsp.Product != null && fsp.Product.Status == ProductStatus.Active
                        && fsp.FlashSale != null 
                        && fsp.FlashSale.Status == FlashSaleStatus.Active
                        && fsp.FlashSale.StartTime <= currentTime
                        && fsp.FlashSale.EndTime >= currentTime)
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    public async Task<Dictionary<string, FlashSaleProduct>> GetFlashSaleProductsByIdsAsync(List<string> flashSaleProductIds)
    {
        if (flashSaleProductIds == null || !flashSaleProductIds.Any())
        {
            return new Dictionary<string, FlashSaleProduct>();
        }

        var flashSaleProducts = await _context.FlashSaleProducts
            .Include(fsp => fsp.Product)
            .Include(fsp => fsp.FlashSale)
            .Where(fsp => fsp.Id != null && flashSaleProductIds.Contains(fsp.Id))
            .AsNoTracking()
            .ToListAsync();

        return flashSaleProducts.ToDictionary(fsp => fsp.Id, fsp => fsp);
    }

    public async Task<Dictionary<string, FlashSaleProduct>> GetActiveFlashSaleProductsAsync(List<string> productIds)
    {
        if (productIds == null || !productIds.Any())
        {
            return new Dictionary<string, FlashSaleProduct>();
        }

        var currentTime = DateTime.Now;

        var flashSaleProducts = await _context.FlashSaleProducts
            .Include(fsp => fsp.Product)
            .Include(fsp => fsp.FlashSale)
            .Where(fsp => fsp.ProductId != null 
                        && productIds.Contains(fsp.ProductId)
                        && fsp.Product != null && fsp.Product.Status == ProductStatus.Active
                        && fsp.FlashSale != null 
                        && fsp.FlashSale.Status == FlashSaleStatus.Active
                        && fsp.FlashSale.StartTime <= currentTime
                        && fsp.FlashSale.EndTime >= currentTime)
            .AsNoTracking()
            .ToListAsync();

        return flashSaleProducts
            .Where(fsp => fsp.ProductId != null)
            .ToDictionary(fsp => fsp.ProductId!, fsp => fsp);
    }

    public async Task<bool> DecreaseFlashSaleQuantityAsync(string flashSaleProductId, uint quantity)
    {
        var rowsAffected = await _context.Database.ExecuteSqlRawAsync(
            @"UPDATE flash_sale_product 
              SET used_quantity = used_quantity + {0}
              WHERE id = {1} 
              AND (quantity - COALESCE(used_quantity, 0)) >= {0}",
            quantity, flashSaleProductId);
        
        return rowsAffected > 0;
    }

    public async Task<int> GetUserFlashSalePurchaseCountAsync(string userId, string flashSaleProductId)
    {
        var count = await _context.OrderDetails
            .Where(od => od.Order != null 
                      && od.Order.UserId == userId
                      && od.FlashSaleProductId == flashSaleProductId
                      && od.Order.StatusPayment != PaymentStatus.Failed
                      && od.Order.StatusPayment != PaymentStatus.Refunded)
            .SumAsync(od => (int?)od.Quantity) ?? 0;
        
        return count;
    }
}