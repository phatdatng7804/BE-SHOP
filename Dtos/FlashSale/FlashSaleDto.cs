using System.Text.Json.Serialization;

namespace PeShop.Dtos.FlashSale;

public class FlashSaleDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    [JsonPropertyName("startTime")]
    public DateTime StartTime { get; set; }
    
    [JsonPropertyName("endTime")]
    public DateTime EndTime { get; set; }
    
    [JsonPropertyName("status")]
    public int Status { get; set; }
    
    [JsonPropertyName("productCount")]
    public int ProductCount { get; set; }
    
    [JsonPropertyName("soldQuantity")]
    public int SoldQuantity { get; set; }
}

public class FlashSaleListResponse
{
    [JsonPropertyName("info")]
    public FlashSalePageInfo? Info { get; set; }
    
    [JsonPropertyName("response")]
    public List<FlashSaleDto>? Response { get; set; }
}

public class FlashSalePageInfo
{
    [JsonPropertyName("page")]
    public int Page { get; set; }
    
    [JsonPropertyName("size")]
    public int Size { get; set; }
    
    [JsonPropertyName("pages")]
    public int Pages { get; set; }
    
    [JsonPropertyName("total")]
    public int Total { get; set; }
}

public class FlashSaleDetailDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    [JsonPropertyName("products")]
    public List<FlashSaleProductItemDto>? Products { get; set; }
}

public class FlashSaleProductItemDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("imgMain")]
    public string ImgMain { get; set; } = string.Empty;
    
    [JsonPropertyName("soldQuantity")]
    public int SoldQuantity { get; set; }
}

public class JavaApiResponse<T>
{
    [JsonPropertyName("error")]
    public object? Error { get; set; }
    
    [JsonPropertyName("content")]
    public T? Content { get; set; }
}
