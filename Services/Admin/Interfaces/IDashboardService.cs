using PeShop.Dtos.Responses;

namespace PeShop.Services.Admin.Interfaces;

/// <summary>
/// Interface for Dashboard service providing overall statistics and metrics for admin dashboard
/// </summary>
public interface IDashboardService
{
    /// <summary>
    /// Gets all dashboard data aggregated into a single response (from Redis cache if available)
    /// </summary>
    Task<DashboardOverallResponse> GetOverallAsync();

    /// <summary>
    /// Gets all dashboard data directly from database (bypasses cache, used by cache job)
    /// </summary>
    Task<DashboardOverallResponse> GetOverallFromDatabaseAsync();

    /// <summary>
    /// Gets summary statistics including total revenue, orders, users, shops, products and growth rates
    /// </summary>
    Task<SummaryStatisticsDto> GetSummaryStatisticsAsync();

    /// <summary>
    /// Gets monthly revenue data for the last 12 months
    /// </summary>
    Task<List<MonthlyRevenueDto>> GetMonthlyRevenueAsync();

    /// <summary>
    /// Gets order distribution grouped by status
    /// </summary>
    Task<List<OrderStatusDistributionDto>> GetOrderStatusDistributionAsync();

    /// <summary>
    /// Gets top selling products by quantity sold
    /// </summary>
    /// <param name="count">Number of products to return (default: 5)</param>
    Task<List<TopProductDto>> GetTopProductsAsync(int count = 5);

    /// <summary>
    /// Gets top performing shops by revenue
    /// </summary>
    /// <param name="count">Number of shops to return (default: 5)</param>
    Task<List<TopShopDto>> GetTopShopsAsync(int count = 5);

    /// <summary>
    /// Gets most recent orders
    /// </summary>
    /// <param name="count">Number of orders to return (default: 10)</param>
    Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 10);
}
