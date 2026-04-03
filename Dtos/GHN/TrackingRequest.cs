using System.Text.Json.Serialization;

namespace PeShop.Dtos.GHN;


public class GHNTrackingRequest
{
    [JsonPropertyName("order_code")]
    public string OrderCode { get; set; } = string.Empty;
}
