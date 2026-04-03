using Microsoft.EntityFrameworkCore;
using Models.Enums;
using PeShop.Constants;
using PeShop.Data.Contexts;
using PeShop.Data.Repositories;
using PeShop.Data.Repositories.Interfaces;
using PeShop.Dtos.Responses;
using PeShop.Interfaces;
using PeShop.Models.Entities;
using PeShop.Models.Enums;
using PeShop.Services.Admin.Interfaces;

namespace PeShop.Services.Admin;

/// <summary>
/// Service for providing dashboard statistics and metrics for admin dashboard
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IUserRepository _userRepository;
    private readonly IShopRepository _shopRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPayoutRepository _payoutRepository;
    private readonly PeShopDbContext _dbContext;
    private readonly IRedisUtil _redisUtil;

    public DashboardService(
        IOrderRepository orderRepository,
        IUserRepository userRepository,
        IShopRepository shopRepository,
        IProductRepository productRepository,
        IPayoutRepository payoutRepository,
        PeShopDbContext dbContext,
        IRedisUtil redisUtil)
    {
        _orderRepository = orderRepository;
        _userRepository = userRepository;
        _shopRepository = shopRepository;
        _productRepository = productRepository;
        _payoutRepository = payoutRepository;
        _dbContext = dbContext;
        _redisUtil = redisUtil;
    }

    /// <inheritdoc />
    public async Task<DashboardOverallResponse> GetOverallAsync()
    {
        // Try to get from Redis cache first
        var cachedData = await _redisUtil.GetAsync<DashboardOverallResponse>(KeyConstants.DashboardOverall);
        if (cachedData != null)
        {
            return cachedData;
        }

        // If not in cache, get from database
        return await GetOverallFromDatabaseAsync();
    }

    /// <summary>
    /// Gets dashboard data directly from database (used by cache job)
    /// </summary>
    public async Task<DashboardOverallResponse> GetOverallFromDatabaseAsync()
    {
        // Execute service methods sequentially to avoid DbContext concurrency issues
        // DbContext is not thread-safe, so we cannot use Task.WhenAll with shared context
        var summary = await GetSummaryStatisticsAsync();
        var monthlyRevenue = await GetMonthlyRevenueAsync();
        var orderStatus = await GetOrderStatusDistributionAsync();
        var topProducts = await GetTopProductsAsync();
        var topShops = await GetTopShopsAsync();
        var recentOrders = await GetRecentOrdersAsync();

        return new DashboardOverallResponse
        {
            Summary = summary,
            MonthlyRevenue = monthlyRevenue,
            OrderStatusDistribution = orderStatus,
            TopProducts = topProducts,
            TopShops = topShops,
            RecentOrders = recentOrders
        };
    }


    /// <inheritdoc />
    public async Task<SummaryStatisticsDto> GetSummaryStatisticsAsync()
    {
        var now = DateTime.UtcNow;
        var currentMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var previousMonthStart = currentMonthStart.AddMonths(-1);
        var previousMonthEnd = currentMonthStart.AddTicks(-1);

        // Get completed orders (Delivered status)
        var completedOrders = await _dbContext.Orders
            .Where(o => o.StatusOrder == OrderStatus.Delivered)
            .ToListAsync();

        var currentMonthCompletedOrders = completedOrders
            .Where(o => o.CreatedAt >= currentMonthStart)
            .ToList();

        var previousMonthCompletedOrders = completedOrders
            .Where(o => o.CreatedAt >= previousMonthStart && o.CreatedAt <= previousMonthEnd)
            .ToList();

        // Calculate total revenue from completed orders
        var totalRevenue = completedOrders.Sum(o => o.FinalPrice ?? 0);
        var currentMonthRevenue = currentMonthCompletedOrders.Sum(o => o.FinalPrice ?? 0);
        var previousMonthRevenue = previousMonthCompletedOrders.Sum(o => o.FinalPrice ?? 0);

        // Calculate total order count
        var allOrders = await _dbContext.Orders.ToListAsync();
        var totalOrders = allOrders.Count;
        var currentMonthOrders = allOrders.Count(o => o.CreatedAt >= currentMonthStart);
        var previousMonthOrders = allOrders.Count(o => o.CreatedAt >= previousMonthStart && o.CreatedAt <= previousMonthEnd);

        // Calculate total user count (excluding system users with Admin role)
        var totalUsers = await _dbContext.Users
            .Where(u => !u.Roles.Any(r => r.Name == RoleConstants.Admin))
            .CountAsync();

        var currentMonthUsers = await _dbContext.Users
            .Where(u => !u.Roles.Any(r => r.Name == RoleConstants.Admin))
            .Where(u => u.CreatedAt >= currentMonthStart)
            .CountAsync();

        var previousMonthUsers = await _dbContext.Users
            .Where(u => !u.Roles.Any(r => r.Name == RoleConstants.Admin))
            .Where(u => u.CreatedAt >= previousMonthStart && u.CreatedAt <= previousMonthEnd)
            .CountAsync();

        // Calculate total shop count
        var totalShops = await _dbContext.Shops.CountAsync();
        var currentMonthShops = await _dbContext.Shops
            .Where(s => s.CreatedAt >= currentMonthStart)
            .CountAsync();
        var previousMonthShops = await _dbContext.Shops
            .Where(s => s.CreatedAt >= previousMonthStart && s.CreatedAt <= previousMonthEnd)
            .CountAsync();

        // Calculate total active product count
        var totalProducts = await _dbContext.Products
            .Where(p => p.Status == ProductStatus.Active)
            .CountAsync();

        var currentMonthProducts = await _dbContext.Products
            .Where(p => p.Status == ProductStatus.Active)
            .Where(p => p.CreatedAt >= currentMonthStart)
            .CountAsync();

        var previousMonthProducts = await _dbContext.Products
            .Where(p => p.Status == ProductStatus.Active)
            .Where(p => p.CreatedAt >= previousMonthStart && p.CreatedAt <= previousMonthEnd)
            .CountAsync();

        // Calculate average order value from completed orders
        var averageOrderValue = completedOrders.Count > 0
            ? completedOrders.Average(o => o.FinalPrice ?? 0)
            : 0;

        var currentMonthAvgOrderValue = currentMonthCompletedOrders.Count > 0
            ? currentMonthCompletedOrders.Average(o => o.FinalPrice ?? 0)
            : 0;

        var previousMonthAvgOrderValue = previousMonthCompletedOrders.Count > 0
            ? previousMonthCompletedOrders.Average(o => o.FinalPrice ?? 0)
            : 0;

        return new SummaryStatisticsDto
        {
            TotalRevenue = totalRevenue,
            RevenueGrowthRate = CalculateGrowthRate(currentMonthRevenue, previousMonthRevenue),
            TotalOrders = totalOrders,
            OrderGrowthRate = CalculateGrowthRate(currentMonthOrders, previousMonthOrders),
            TotalUsers = totalUsers,
            UserGrowthRate = CalculateGrowthRate(currentMonthUsers, previousMonthUsers),
            TotalShops = totalShops,
            ShopGrowthRate = CalculateGrowthRate(currentMonthShops, previousMonthShops),
            TotalProducts = totalProducts,
            ProductGrowthRate = CalculateGrowthRate(currentMonthProducts, previousMonthProducts),
            AverageOrderValue = averageOrderValue,
            AverageOrderValueGrowthRate = CalculateGrowthRate(currentMonthAvgOrderValue, previousMonthAvgOrderValue)
        };
    }

    /// <summary>
    /// Calculates growth rate percentage between current and previous period values.
    /// Formula: ((current - previous) / previous) * 100
    /// Returns 100 when previous is 0 and current > 0
    /// Returns 0 when both are 0
    /// </summary>
    public static decimal CalculateGrowthRate(decimal current, decimal previous)
    {
        if (previous == 0)
        {
            return current > 0 ? 100m : 0m;
        }
        return ((current - previous) / previous) * 100m;
    }

    /// <summary>
    /// Calculates growth rate percentage for integer values
    /// </summary>
    public static decimal CalculateGrowthRate(int current, int previous)
    {
        return CalculateGrowthRate((decimal)current, (decimal)previous);
    }

    /// <inheritdoc />
    public async Task<List<MonthlyRevenueDto>> GetMonthlyRevenueAsync()
    {
        var now = DateTime.UtcNow;
        // Start from 11 months ago to include current month (total 12 months)
        var startDate = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);

        // Get completed orders (Delivered status) for the last 12 months
        var completedOrders = await _dbContext.Orders
            .Where(o => o.StatusOrder == OrderStatus.Delivered)
            .Where(o => o.CreatedAt >= startDate)
            .Select(o => new { o.CreatedAt, o.FinalPrice })
            .ToListAsync();

        // Generate all 12 months (including months with no orders)
        var result = new List<MonthlyRevenueDto>();
        for (int i = 0; i < 12; i++)
        {
            var monthDate = startDate.AddMonths(i);
            var monthStart = new DateTime(monthDate.Year, monthDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthEnd = monthStart.AddMonths(1);

            var monthRevenue = completedOrders
                .Where(o => o.CreatedAt >= monthStart && o.CreatedAt < monthEnd)
                .Sum(o => o.FinalPrice ?? 0);

            result.Add(new MonthlyRevenueDto
            {
                Month = $"T{monthDate.Month}",
                Year = monthDate.Year,
                Revenue = monthRevenue
            });
        }

        return result;
    }

    /// <summary>
    /// Calculates monthly revenue from a list of orders for the last 12 months.
    /// This is a pure function used for property-based testing.
    /// </summary>
    /// <param name="orders">List of orders to calculate revenue from</param>
    /// <param name="referenceDate">Reference date to calculate 12 months from</param>
    /// <returns>List of monthly revenue DTOs</returns>
    public static List<MonthlyRevenueDto> CalculateMonthlyRevenue(IEnumerable<Order> orders, DateTime referenceDate)
    {
        var startDate = new DateTime(referenceDate.Year, referenceDate.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);

        // Filter to only delivered orders within the 12-month range
        var completedOrders = orders
            .Where(o => o.StatusOrder == OrderStatus.Delivered)
            .Where(o => o.CreatedAt >= startDate)
            .ToList();

        var result = new List<MonthlyRevenueDto>();
        for (int i = 0; i < 12; i++)
        {
            var monthDate = startDate.AddMonths(i);
            var monthStart = new DateTime(monthDate.Year, monthDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthEnd = monthStart.AddMonths(1);

            var monthRevenue = completedOrders
                .Where(o => o.CreatedAt >= monthStart && o.CreatedAt < monthEnd)
                .Sum(o => o.FinalPrice ?? 0);

            result.Add(new MonthlyRevenueDto
            {
                Month = $"T{monthDate.Month}",
                Year = monthDate.Year,
                Revenue = monthRevenue
            });
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<List<OrderStatusDistributionDto>> GetOrderStatusDistributionAsync()
    {
        var orders = await _dbContext.Orders.ToListAsync();
        return CalculateOrderStatusDistribution(orders);
    }

    /// <summary>
    /// Calculates order status distribution from a list of orders.
    /// This is a pure function used for property-based testing.
    /// </summary>
    /// <param name="orders">List of orders to calculate distribution from</param>
    /// <returns>List of order status distribution DTOs</returns>
    public static List<OrderStatusDistributionDto> CalculateOrderStatusDistribution(IEnumerable<Order> orders)
    {
        var orderList = orders.ToList();
        var totalOrders = orderList.Count;

        if (totalOrders == 0)
        {
            // Return all statuses with zero count when no orders exist
            return Enum.GetValues<OrderStatus>()
                .Select(status => new OrderStatusDistributionDto
                {
                    Status = (int)status,
                    StatusName = GetOrderStatusName(status),
                    Count = 0,
                    Percentage = 0m
                })
                .ToList();
        }

        // Group orders by status and calculate count and percentage
        // Filter out orders with null status and group by non-null status
        var statusGroups = orderList
            .Where(o => o.StatusOrder.HasValue)
            .GroupBy(o => o.StatusOrder!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        // Count orders with null status
        var nullStatusCount = orderList.Count(o => !o.StatusOrder.HasValue);

        // Include all statuses (even those with 0 orders)
        var result = Enum.GetValues<OrderStatus>()
            .Select(status =>
            {
                var count = statusGroups.GetValueOrDefault(status, 0);
                var percentage = totalOrders > 0 
                    ? Math.Round((decimal)count / totalOrders * 100, 2) 
                    : 0m;

                return new OrderStatusDistributionDto
                {
                    Status = (int)status,
                    StatusName = GetOrderStatusName(status),
                    Count = count,
                    Percentage = percentage
                };
            })
            .ToList();

        return result;
    }

    /// <summary>
    /// Gets the Vietnamese display name for an order status
    /// </summary>
    /// <param name="status">The order status</param>
    /// <returns>Vietnamese status name</returns>
    public static string GetOrderStatusName(OrderStatus status)
    {
        return status switch
        {
            OrderStatus.Pending => "Chờ xử lý",
            OrderStatus.Confirmed => "Đã xác nhận",
            OrderStatus.Rejected => "Từ chối",
            OrderStatus.PickedUp => "Đã lấy hàng",
            OrderStatus.Shipping => "Đang giao hàng",
            OrderStatus.Delivered => "Đã giao hàng",
            OrderStatus.Cancelled => "Đã hủy",
            _ => status.ToString()
        };
    }

    /// <inheritdoc />
    public async Task<List<TopProductDto>> GetTopProductsAsync(int count = 5)
    {
        var now = DateTime.UtcNow;
        var currentMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var previousMonthStart = currentMonthStart.AddMonths(-1);
        var previousMonthEnd = currentMonthStart.AddTicks(-1);

        // Get order details with product info from delivered orders
        var orderDetails = await _dbContext.OrderDetails
            .Include(od => od.Order)
            .Include(od => od.Product)
            .ThenInclude(p => p!.ImageProducts)
            .Where(od => od.Order != null && od.Order.StatusOrder == OrderStatus.Delivered)
            .Where(od => od.Product != null)
            .ToListAsync();

        // Group by product and calculate metrics
        var productStats = orderDetails
            .GroupBy(od => od.ProductId)
            .Select(g =>
            {
                var product = g.First().Product!;
                var totalQuantity = g.Sum(od => (int)(od.Quantity ?? 0));
                var totalRevenue = g.Sum(od => (od.OriginalPrice ?? 0) * (od.Quantity ?? 0));

                // Calculate current month stats
                var currentMonthDetails = g.Where(od => od.Order!.CreatedAt >= currentMonthStart);
                var currentMonthQuantity = currentMonthDetails.Sum(od => (int)(od.Quantity ?? 0));

                // Calculate previous month stats
                var previousMonthDetails = g.Where(od => 
                    od.Order!.CreatedAt >= previousMonthStart && 
                    od.Order!.CreatedAt <= previousMonthEnd);
                var previousMonthQuantity = previousMonthDetails.Sum(od => (int)(od.Quantity ?? 0));

                var growthRate = CalculateGrowthRate(currentMonthQuantity, previousMonthQuantity);

                return new TopProductDto
                {
                    Id = product.Id,
                    Name = product.Name ?? string.Empty,
                    ImageUrl = product.ImgMain ?? product.ImageProducts.FirstOrDefault()?.Url,
                    QuantitySold = totalQuantity,
                    TotalRevenue = totalRevenue,
                    GrowthRate = growthRate
                };
            })
            .OrderByDescending(p => p.QuantitySold)
            .Take(count)
            .ToList();

        return productStats;
    }

    /// <summary>
    /// Calculates top products from order details.
    /// This is a pure function used for property-based testing.
    /// </summary>
    /// <param name="orderDetails">List of order details with associated orders and products</param>
    /// <param name="count">Number of top products to return</param>
    /// <returns>List of top product DTOs ordered by quantity sold descending</returns>
    public static List<TopProductDto> CalculateTopProducts(IEnumerable<OrderDetail> orderDetails, int count = 5)
    {
        // Filter to only delivered orders with valid products
        var validOrderDetails = orderDetails
            .Where(od => od.Order != null && od.Order.StatusOrder == OrderStatus.Delivered)
            .Where(od => od.Product != null)
            .ToList();

        // Group by product and calculate metrics
        var productStats = validOrderDetails
            .GroupBy(od => od.ProductId)
            .Select(g =>
            {
                var product = g.First().Product!;
                var totalQuantity = g.Sum(od => (int)(od.Quantity ?? 0));
                var totalRevenue = g.Sum(od => (od.OriginalPrice ?? 0) * (od.Quantity ?? 0));

                return new TopProductDto
                {
                    Id = product.Id,
                    Name = product.Name ?? string.Empty,
                    ImageUrl = product.ImgMain,
                    QuantitySold = totalQuantity,
                    TotalRevenue = totalRevenue,
                    GrowthRate = 0 // Growth rate not calculated in pure function for simplicity
                };
            })
            .OrderByDescending(p => p.QuantitySold)
            .Take(count)
            .ToList();

        return productStats;
    }

    /// <inheritdoc />
    public async Task<List<TopShopDto>> GetTopShopsAsync(int count = 5)
    {
        // Get completed payouts with shop info
        var completedPayouts = await _dbContext.Payouts
            .Include(p => p.Shop)
            .Where(p => p.Status == PayoutStatus.Completed)
            .Where(p => p.Shop != null)
            .ToListAsync();

        // Get order counts per shop
        var orderCounts = await _dbContext.Orders
            .Where(o => o.ShopId != null)
            .GroupBy(o => o.ShopId)
            .Select(g => new { ShopId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ShopId!, x => x.Count);

        // Get average ratings per shop from reviews
        var shopRatings = await _dbContext.Reviews
            .Where(r => r.ShopId != null && r.Rating.HasValue)
            .GroupBy(r => r.ShopId)
            .Select(g => new { ShopId = g.Key, AvgRating = g.Average(r => r.Rating!.Value) })
            .ToDictionaryAsync(x => x.ShopId!, x => (float)x.AvgRating);

        // Group payouts by shop and calculate total revenue
        var shopStats = completedPayouts
            .GroupBy(p => p.ShopId)
            .Select(g =>
            {
                var shop = g.First().Shop!;
                var totalRevenue = g.Sum(p => p.NetAmount ?? 0);
                var totalOrders = orderCounts.GetValueOrDefault(shop.Id, 0);
                var avgRating = shopRatings.GetValueOrDefault(shop.Id, 0f);

                return new TopShopDto
                {
                    Id = shop.Id,
                    Name = shop.Name ?? string.Empty,
                    LogoUrl = shop.LogoUrl,
                    TotalOrders = totalOrders,
                    AverageRating = avgRating,
                    TotalRevenue = totalRevenue
                };
            })
            .OrderByDescending(s => s.TotalRevenue)
            .Take(count)
            .ToList();

        return shopStats;
    }

    /// <summary>
    /// Calculates top shops from payouts data.
    /// This is a pure function used for property-based testing.
    /// </summary>
    /// <param name="payouts">List of payouts with associated shops</param>
    /// <param name="orders">List of orders for calculating order counts</param>
    /// <param name="reviews">List of reviews for calculating average ratings</param>
    /// <param name="count">Number of top shops to return</param>
    /// <returns>List of top shop DTOs ordered by revenue descending</returns>
    public static List<TopShopDto> CalculateTopShops(
        IEnumerable<Payout> payouts, 
        IEnumerable<Order> orders, 
        IEnumerable<Review> reviews, 
        int count = 5)
    {
        // Filter to only completed payouts with valid shops
        var completedPayouts = payouts
            .Where(p => p.Status == PayoutStatus.Completed)
            .Where(p => p.Shop != null)
            .ToList();

        // Calculate order counts per shop
        var orderCounts = orders
            .Where(o => o.ShopId != null)
            .GroupBy(o => o.ShopId)
            .ToDictionary(g => g.Key!, g => g.Count());

        // Calculate average ratings per shop
        var shopRatings = reviews
            .Where(r => r.ShopId != null && r.Rating.HasValue)
            .GroupBy(r => r.ShopId)
            .ToDictionary(g => g.Key!, g => (float)g.Average(r => r.Rating!.Value));

        // Group payouts by shop and calculate total revenue
        var shopStats = completedPayouts
            .GroupBy(p => p.ShopId)
            .Select(g =>
            {
                var shop = g.First().Shop!;
                var totalRevenue = g.Sum(p => p.NetAmount ?? 0);
                var totalOrders = orderCounts.GetValueOrDefault(shop.Id, 0);
                var avgRating = shopRatings.GetValueOrDefault(shop.Id, 0f);

                return new TopShopDto
                {
                    Id = shop.Id,
                    Name = shop.Name ?? string.Empty,
                    LogoUrl = shop.LogoUrl,
                    TotalOrders = totalOrders,
                    AverageRating = avgRating,
                    TotalRevenue = totalRevenue
                };
            })
            .OrderByDescending(s => s.TotalRevenue)
            .Take(count)
            .ToList();

        return shopStats;
    }

    /// <inheritdoc />
    public async Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 10)
    {
        var now = DateTime.UtcNow;

        // Query most recent orders with user info
        var recentOrders = await _dbContext.Orders
            .Include(o => o.User)
            .OrderByDescending(o => o.CreatedAt)
            .Take(count)
            .ToListAsync();

        return recentOrders.Select(o => new RecentOrderDto
        {
            Id = o.Id,
            OrderCode = o.OrderCode ?? string.Empty,
            CustomerName = o.User?.Name ?? o.RecipientName ?? "Khách hàng",
            Status = (int)(o.StatusOrder ?? OrderStatus.Pending),
            StatusName = GetOrderStatusName(o.StatusOrder ?? OrderStatus.Pending),
            TotalAmount = o.FinalPrice ?? 0,
            TimeElapsed = CalculateTimeElapsed(o.CreatedAt, now),
            CreatedAt = o.CreatedAt ?? DateTime.MinValue
        }).ToList();
    }

    /// <summary>
    /// Calculates recent orders from a list of orders.
    /// This is a pure function used for property-based testing.
    /// </summary>
    /// <param name="orders">List of orders to get recent orders from</param>
    /// <param name="count">Number of recent orders to return</param>
    /// <param name="referenceTime">Reference time for calculating time elapsed</param>
    /// <returns>List of recent order DTOs ordered by CreatedAt descending</returns>
    public static List<RecentOrderDto> CalculateRecentOrders(IEnumerable<Order> orders, int count = 10, DateTime? referenceTime = null)
    {
        var now = referenceTime ?? DateTime.UtcNow;

        return orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(count)
            .Select(o => new RecentOrderDto
            {
                Id = o.Id,
                OrderCode = o.OrderCode ?? string.Empty,
                CustomerName = o.User?.Name ?? o.RecipientName ?? "Khách hàng",
                Status = (int)(o.StatusOrder ?? OrderStatus.Pending),
                StatusName = GetOrderStatusName(o.StatusOrder ?? OrderStatus.Pending),
                TotalAmount = o.FinalPrice ?? 0,
                TimeElapsed = CalculateTimeElapsed(o.CreatedAt, now),
                CreatedAt = o.CreatedAt ?? DateTime.MinValue
            })
            .ToList();
    }

    /// <summary>
    /// Calculates the time elapsed string in Vietnamese format.
    /// </summary>
    /// <param name="createdAt">The creation time</param>
    /// <param name="now">The current time</param>
    /// <returns>Time elapsed string (e.g., "5 phút trước", "1 giờ trước")</returns>
    public static string CalculateTimeElapsed(DateTime? createdAt, DateTime now)
    {
        if (!createdAt.HasValue)
        {
            return "Không xác định";
        }

        var elapsed = now - createdAt.Value;

        if (elapsed.TotalMinutes < 1)
        {
            return "Vừa xong";
        }
        else if (elapsed.TotalMinutes < 60)
        {
            var minutes = (int)elapsed.TotalMinutes;
            return $"{minutes} phút trước";
        }
        else if (elapsed.TotalHours < 24)
        {
            var hours = (int)elapsed.TotalHours;
            return $"{hours} giờ trước";
        }
        else if (elapsed.TotalDays < 30)
        {
            var days = (int)elapsed.TotalDays;
            return $"{days} ngày trước";
        }
        else if (elapsed.TotalDays < 365)
        {
            var months = (int)(elapsed.TotalDays / 30);
            return $"{months} tháng trước";
        }
        else
        {
            var years = (int)(elapsed.TotalDays / 365);
            return $"{years} năm trước";
        }
    }
}
