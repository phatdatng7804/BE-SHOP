namespace PeShop.Dtos.Requests;

public class AGetShopRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public DateTime? DateFrom { get; set; } = null; // Filter shops theo ngày tạo (CreatedAt) từ ngày
    public DateTime? DateTo { get; set; } = null; // Filter shops theo ngày tạo (CreatedAt) đến ngày
}

