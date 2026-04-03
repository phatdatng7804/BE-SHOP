namespace PeShop.Dtos.Requests;

public class GetFlashSaleRequest
{
    public int Page { get; set; } = 0;
    public int Size { get; set; } = 10;
    public string? Sort { get; set; }
    public string? Filter { get; set; }
}
