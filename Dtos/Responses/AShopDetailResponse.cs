namespace PeShop.Dtos.Responses;

public class AShopDetailResponse
{
    public string Id { get; set; } = string.Empty;
    
    public string ShopName { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    public string OwnerName { get; set; } = string.Empty;
    
    public string OwnerPhone { get; set; } = string.Empty;
    
    public string OwnerEmail { get; set; } = string.Empty;
    
    public string OwnerAddress { get; set; } = string.Empty;
    
    public double Rating { get; set; }
    
    public int ProductCount { get; set; }
    
    public int OrderCount { get; set; }
    
    public decimal TotalRevenue { get; set; }
    
    public int Status { get; set; }
    
    public string StatusName { get; set; } = string.Empty;
    
    public DateTime? CreatedAt { get; set; }
}

