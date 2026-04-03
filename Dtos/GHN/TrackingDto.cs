using System.Text.Json.Serialization;

namespace PeShop.Dtos.GHN;

public class GHNTrackingResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
    
    [JsonPropertyName("data")]
    public GHNTrackingDataResponse Data { get; set; } = new();
}

public class GHNTrackingDataResponse
{
    [JsonPropertyName("order_info")]
    public GHNOrderInfoResponse? OrderInfo { get; set; }
    
    [JsonPropertyName("tracking_logs")]
    public List<GHNTrackingLogDto> TrackingLogs { get; set; } = new();
    
    // [JsonPropertyName("ticket_logs")]
    // public List<object> TicketLogs { get; set; } = new();
    
    // [JsonPropertyName("is_sender")]
    // public bool IsSender { get; set; }
}

public class GHNOrderInfoResponse
{
    [JsonPropertyName("order_code")]
    public string OrderCode { get; set; } = string.Empty;
    
    // [JsonPropertyName("shop_id")]
    // public int ShopId { get; set; }
    
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    
    [JsonPropertyName("status_name")]
    public string StatusName { get; set; } = string.Empty;
    
    [JsonPropertyName("picktime")]
    public DateTime? Picktime { get; set; }
    
    [JsonPropertyName("leadtime")]
    public DateTime? Leadtime { get; set; }
    
    [JsonPropertyName("leadtime_order")]
    public GHNLeadtimeOrderResponse? LeadtimeOrder { get; set; }
    
    [JsonPropertyName("finish_date")]
    public DateTime? FinishDate { get; set; }
    
    // [JsonPropertyName("executor")]
    // public GHNExecutorResponse? Executor { get; set; }
    
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;
    
    [JsonPropertyName("weight")]
    public int Weight { get; set; }
    
    [JsonPropertyName("converted_weight")]
    public int ConvertedWeight { get; set; }
    
    [JsonPropertyName("required_note")]
    public string RequiredNote { get; set; } = string.Empty;
    
    [JsonPropertyName("to_name")]
    public string ToName { get; set; } = string.Empty;
    
    [JsonPropertyName("to_phone")]
    public string ToPhone { get; set; } = string.Empty;
    
    [JsonPropertyName("to_address")]
    public string ToAddress { get; set; } = string.Empty;
    
    // [JsonPropertyName("from_name")]
    // public string FromName { get; set; } = string.Empty;
    
    // [JsonPropertyName("from_phone")]
    // public string FromPhone { get; set; } = string.Empty;
    
    // [JsonPropertyName("from_address")]
    // public string FromAddress { get; set; } = string.Empty;
    
    // [JsonPropertyName("return_name")]
    // public string ReturnName { get; set; } = string.Empty;
    
    // [JsonPropertyName("return_phone")]
    // public string ReturnPhone { get; set; } = string.Empty;
    
    // [JsonPropertyName("return_address")]
    // public string ReturnAddress { get; set; } = string.Empty;
    
    // [JsonPropertyName("main_service_fee")]
    // public int MainServiceFee { get; set; }
    
    [JsonPropertyName("total_fee")]
    public int TotalFee { get; set; }
    
    // [JsonPropertyName("payment_type_id")]
    // public int PaymentTypeId { get; set; }
    
    // [JsonPropertyName("order_version")]
    // public string OrderVersion { get; set; } = string.Empty;
    
    // [JsonPropertyName("is_partial_return")]
    // public bool IsPartialReturn { get; set; }
    
    // [JsonPropertyName("danger_zone_sender")]
    // public bool DangerZoneSender { get; set; }
    
    // [JsonPropertyName("danger_zone_deliver")]
    // public bool DangerZoneDeliver { get; set; }
    
    // [JsonPropertyName("sub")]
    // public int Sub { get; set; }
    
    // [JsonPropertyName("is_sss")]
    // public bool IsSss { get; set; }
    
    [JsonPropertyName("items")]
    public List<GHNOrderItemResponse> Items { get; set; } = new();
}

/// <summary>
/// Leadtime order information
/// </summary>
public class GHNLeadtimeOrderResponse
{
    [JsonPropertyName("from_estimate_date")]
    public DateTime? FromEstimateDate { get; set; }
    
    [JsonPropertyName("to_estimate_date")]
    public DateTime? ToEstimateDate { get; set; }
    
    [JsonPropertyName("picked_date")]
    public DateTime? PickedDate { get; set; }
    
    [JsonPropertyName("delivered_date")]
    public DateTime? DeliveredDate { get; set; }
}

public class GHNOrderItemResponse
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }
    
    [JsonPropertyName("length")]
    public int Length { get; set; }
    
    [JsonPropertyName("width")]
    public int Width { get; set; }
    
    [JsonPropertyName("height")]
    public int Height { get; set; }
    
    [JsonPropertyName("category")]
    public object? Category { get; set; }
    
    [JsonPropertyName("weight")]
    public int Weight { get; set; }
    
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    
    [JsonPropertyName("item_order_code")]
    public string ItemOrderCode { get; set; } = string.Empty;
    
    [JsonPropertyName("current_warehouse_id")]
    public int CurrentWarehouseId { get; set; }
}

public class GHNTrackingLogDto
{
    [JsonPropertyName("order_code")]
    public string OrderCode { get; set; } = string.Empty;
    
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    
    [JsonPropertyName("status_name")]
    public string StatusName { get; set; } = string.Empty;
    
    [JsonPropertyName("location")]
    public GHNTrackingLocationDto? Location { get; set; }
    
    // [JsonPropertyName("executor")]
    // public GHNTrackingExecutorDto? Executor { get; set; }
    
    [JsonPropertyName("action_at")]
    public DateTime? ActionAt { get; set; }
    
    // [JsonPropertyName("sync_data_at")]
    // public DateTime? SyncDataAt { get; set; }
}

public class GHNTrackingLocationDto
{
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;
    
    [JsonPropertyName("ward_code")]
    public string? WardCode { get; set; }
    
    [JsonPropertyName("district_id")]
    public int? DistrictId { get; set; }
    
    [JsonPropertyName("warehouse_id")]
    public int? WarehouseId { get; set; }
}

