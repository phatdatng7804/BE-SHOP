namespace PeShop.Dtos.Requests;

public class AUpdateShopInfoRequest
{
    /// <summary>
    /// Tên shop
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Mô tả shop
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// URL logo shop
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Địa chỉ đầy đủ mới
    /// </summary>
    public string? FullNewAddress { get; set; }

    /// <summary>
    /// Số nhà, tên đường
    /// </summary>
    public string? StreetLine { get; set; }

    /// <summary>
    /// ID tỉnh/thành phố mới
    /// </summary>
    public string? NewProviceId { get; set; }

    /// <summary>
    /// ID phường/xã mới
    /// </summary>
    public string? NewWardId { get; set; }
}
