namespace PeShop.Dtos.Responses;

/// <summary>
/// Response DTO for the overall dashboard data
/// </summary>
public class DashboardOverallResponse
{
    public SummaryStatisticsDto Summary { get; set; } = null!;
    public List<MonthlyRevenueDto> MonthlyRevenue { get; set; } = new();
    public List<OrderStatusDistributionDto> OrderStatusDistribution { get; set; } = new();
    public List<TopProductDto> TopProducts { get; set; } = new();
    public List<TopShopDto> TopShops { get; set; } = new();
    public List<RecentOrderDto> RecentOrders { get; set; } = new();
}

public class SummaryStatisticsDto
{
    public decimal TotalRevenue { get; set; }
    public decimal RevenueGrowthRate { get; set; }

    public int TotalOrders { get; set; }
    public decimal OrderGrowthRate { get; set; }

    public int TotalUsers { get; set; }
    public decimal UserGrowthRate { get; set; }

    public int TotalShops { get; set; }
    public decimal ShopGrowthRate { get; set; }

    public int TotalProducts { get; set; }
    public decimal ProductGrowthRate { get; set; }

    public decimal AverageOrderValue { get; set; }
    public decimal AverageOrderValueGrowthRate { get; set; }
}

public class MonthlyRevenueDto
{
    public string Month { get; set; } = null!; // Format: "T1", "T2", ... "T12"
    public int Year { get; set; }
    public decimal Revenue { get; set; }
}


public class OrderStatusDistributionDto
{
    public int Status { get; set; }
    public string StatusName { get; set; } = null!;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

public class TopProductDto
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? ImageUrl { get; set; }
    public int QuantitySold { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal GrowthRate { get; set; }
}

public class TopShopDto
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? LogoUrl { get; set; }
    public int TotalOrders { get; set; }
    public float AverageRating { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class RecentOrderDto
{
    public string Id { get; set; } = null!;
    public string OrderCode { get; set; } = null!;
    public string CustomerName { get; set; } = null!;
    public int Status { get; set; }
    public string StatusName { get; set; } = null!;
    public decimal TotalAmount { get; set; }
    public string TimeElapsed { get; set; } = null!; // "5 phút trước", "1 giờ trước"
    public DateTime CreatedAt { get; set; }
}
