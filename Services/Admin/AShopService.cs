using Microsoft.EntityFrameworkCore;
using PeShop.Data.Contexts;
using PeShop.Dtos.Requests;
using PeShop.Dtos.Responses;
using PeShop.Dtos.Shared;
using PeShop.Extensions;
using PeShop.Models.Enums;
using PeShop.Services.Admin.Interfaces;
using PeShop.Exceptions;
using Models.Enums;

namespace PeShop.Services.Admin;

public class AShopService : IAShopService
{
    private readonly PeShopDbContext _context;

    public AShopService(PeShopDbContext context)
    {
        _context = context;
    }

    public async Task<PaginationResponse<AShopResponse>> GetShopsAsync(AGetShopRequest request)
    {

        if (request.Page < 1) request.Page = 1;
        if (request.PageSize < 1) request.PageSize = 20;
        if (request.PageSize > 100) request.PageSize = 100;

        var query = _context.Shops
            .Include(s => s.User)
            .AsQueryable();

        if (request.DateFrom.HasValue)
        {
            query = query.Where(s => s.CreatedAt >= request.DateFrom.Value);
        }

        if (request.DateTo.HasValue)
        {
            var dateToEnd = request.DateTo.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(s => s.CreatedAt <= dateToEnd);
        }

        var totalCount = await query.CountAsync();

        var skip = (request.Page - 1) * request.PageSize;
        var shops = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip(skip)
            .Take(request.PageSize)
            .AsNoTracking()
            .ToListAsync();

        var shopIds = shops.Select(s => s.Id).Where(id => !string.IsNullOrEmpty(id)).ToList();

        var revenues = await _context.Payouts
            .Where(p => p.ShopId != null && shopIds.Contains(p.ShopId) && p.Status == PayoutStatus.Completed)
            .GroupBy(p => p.ShopId!)
            .Select(g => new { ShopId = g.Key, Revenue = g.Sum(p => p.GrossAmount ?? 0) })
            .ToDictionaryAsync(x => x.ShopId, x => x.Revenue);

        var ratings = await _context.Reviews
            .Where(r => r.ShopId != null && shopIds.Contains(r.ShopId) && r.Rating.HasValue)
            .GroupBy(r => r.ShopId!)
            .Select(g => new { ShopId = g.Key, Rating = g.Average(r => r.Rating!.Value) })
            .ToDictionaryAsync(x => x.ShopId, x => x.Rating);

        var shopResponses = shops.Select(s => new AShopResponse
        {
            Id = s.Id,
            ShopName = s.Name ?? string.Empty,
            OwnerName = s.User?.Name ?? string.Empty,
            OwnerPhone = s.User?.Phone ?? string.Empty,
            Rating = ratings.GetValueOrDefault(s.Id, 0),
            ProductCount = (int)(s.PrdCount ?? 0),
            Revenue = revenues.GetValueOrDefault(s.Id, 0),
            Status = (int)s.Status,
            StatusName = s.Status.ToVietnameseString(),
            CreatedAt = s.CreatedAt
        }).ToList();

        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        return new PaginationResponse<AShopResponse>
        {
            Data = shopResponses,
            CurrentPage = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = request.Page < totalPages,
            HasPreviousPage = request.Page > 1,
            NextPage = request.Page < totalPages ? request.Page + 1 : request.Page,
            PreviousPage = request.Page > 1 ? request.Page - 1 : request.Page
        };
    }

    public async Task<AShopDetailResponse?> GetShopDetailAsync(string shopId)
    {
        var shop = await _context.Shops
            .Include(s => s.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == shopId);

        if (shop == null)
        {
            return null;
        }

        // Tính rating trung bình từ reviews
        var ratingResult = await _context.Reviews
            .Where(r => r.ShopId == shopId && r.Rating.HasValue)
            .Select(r => r.Rating!.Value)
            .ToListAsync();
        
        var rating = ratingResult.Any() ? ratingResult.Average() : 0.0;

        // Đếm số sản phẩm
        var productCount = await _context.Products
            .CountAsync(p => p.ShopId == shopId);

        // Đếm số đơn hàng
        var orderCount = await _context.Orders
            .CountAsync(o => o.ShopId == shopId);

        // Tính tổng doanh thu từ payouts (status = Completed)
        var totalRevenue = await _context.Payouts
            .Where(p => p.ShopId == shopId && p.Status == PayoutStatus.Completed)
            .SumAsync(p => p.GrossAmount ?? 0);

        return new AShopDetailResponse
        {
            Id = shop.Id,
            ShopName = shop.Name ?? string.Empty,
            Description = shop.Description ?? string.Empty,
            OwnerName = shop.User?.Name ?? string.Empty,
            OwnerPhone = shop.User?.Phone ?? string.Empty,
            OwnerEmail = shop.User?.Email ?? string.Empty,
            OwnerAddress = shop.FullNewAddress ?? shop.FullOldAddress ?? string.Empty,
            Rating = rating,
            ProductCount = productCount,
            OrderCount = orderCount,
            TotalRevenue = totalRevenue,
            Status = (int)shop.Status,
            StatusName = shop.Status.ToVietnameseString(),
            CreatedAt = shop.CreatedAt
        };
    }

    public async Task<StatusResponse> UpdateShopStatusAsync(string shopId, AUpdateShopStatusRequest request)
    {
        var shop = await _context.Shops.FindAsync(shopId);
        if (shop == null)
        {
            throw new NotFoundException("Shop không tồn tại");
        }

        // Validate status: chỉ cho phép active hoặc locked
        if (request.Status != ShopStatus.active && request.Status != ShopStatus.locked)
        {
            throw new BadRequestException("Status chỉ được là active (1) hoặc locked (2)");
        }

        shop.Status = request.Status;
        shop.UpdatedAt = DateTime.UtcNow;

        // Save shop changes first
        var shopSaveResult = await _context.SaveChangesAsync();
        if (shopSaveResult <= 0)
        {
            throw new BadRequestException("Không thể cập nhật trạng thái shop");
        }

        // Update products của shop: Status và IsDeleted
        ProductStatus productStatus;
        bool isDeleted;
        
        if (request.Status == ShopStatus.locked)
        {
            // Cấm shop: khóa products (Status = 2 Deleted, IsDeleted = true)
            productStatus = ProductStatus.Deleted;
            isDeleted = true;
        }
        else
        {
            // Mở lại shop: hoạt động products (Status = 1 Active, IsDeleted = false)
            productStatus = ProductStatus.Active;
            isDeleted = false;
        }

        // Bulk update products của shop (ExecuteUpdateAsync tự động execute SQL, không cần SaveChangesAsync)
        var affectedProducts = await _context.Products
            .Where(p => p.ShopId == shopId)
            .ExecuteUpdateAsync(p => p
                .SetProperty(x => x.Status, productStatus)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));

        var statusText = request.Status == ShopStatus.locked ? "cấm" : "mở lại";
        return new StatusResponse
        {
            Status = true,
            Message = $"Đã {statusText} shop thành công. Đã cập nhật {affectedProducts} sản phẩm."
        };
    }

    public async Task<StatusResponse> UpdateShopInfoAsync(string shopId, AUpdateShopInfoRequest request)
    {
        var shop = await _context.Shops.FindAsync(shopId);
        if (shop == null)
        {
            throw new NotFoundException("Shop không tồn tại");
        }

        // Chỉ update các field được cung cấp (không null hoặc không rỗng)
        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            shop.Name = request.Name;
        }

        if (request.Description != null)
        {
            shop.Description = request.Description;
        }

        if (!string.IsNullOrWhiteSpace(request.LogoUrl))
        {
            shop.LogoUrl = request.LogoUrl;
        }

        if (!string.IsNullOrWhiteSpace(request.FullNewAddress))
        {
            shop.FullNewAddress = request.FullNewAddress;
        }

        if (!string.IsNullOrWhiteSpace(request.StreetLine))
        {
            shop.StreetLine = request.StreetLine;
        }

        if (!string.IsNullOrWhiteSpace(request.NewProviceId))
        {
            shop.NewProviceId = request.NewProviceId;
        }

        if (!string.IsNullOrWhiteSpace(request.NewWardId))
        {
            shop.NewWardId = request.NewWardId;
        }

        shop.UpdatedAt = DateTime.UtcNow;

        var result = await _context.SaveChangesAsync();

        if (result <= 0)
        {
            throw new BadRequestException("Không thể cập nhật thông tin shop");
        }

        return new StatusResponse
        {
            Status = true,
            Message = "Đã cập nhật thông tin shop thành công"
        };
    }
}

