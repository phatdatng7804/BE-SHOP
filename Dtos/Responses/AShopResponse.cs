namespace PeShop.Dtos.Responses;

public class AShopResponse
{
    public string Id { get; set; } = string.Empty;

    public string ShopName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerPhone { get; set; } = string.Empty;

    public double Rating { get; set; }

    public int ProductCount { get; set; }

    public decimal Revenue { get; set; }

    public int Status { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public DateTime? CreatedAt { get; set; }
}

