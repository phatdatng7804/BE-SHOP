namespace PeShop.Dtos.Requests;

public class AGetPlatformFeeRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? CategoryId { get; set; }
}

