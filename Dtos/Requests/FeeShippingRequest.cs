using PeShop.Models.Entities;
using System.ComponentModel.DataAnnotations;
namespace PeShop.Dtos.Requests;

public class FeeShippingRequest
{
    public string ShopId { get; set; }
    // public string ProductId { get; set; }
   
    public List<ProductRequest> Product { get; set; }
}

public class ListFeeShippingRequest{
    
     public string UserOldFullAddress { get; set; }
    public string UserOldProviceId { get; set; }
    public string UserOldWardId { get; set; }
    [Required(ErrorMessage = "OrderId là bắt buộc")]
    public string OrderId { get; set; } = string.Empty;
    
    public List<FeeShippingRequest> ListFeeShipping { get; set; }
}

public class ProductRequest{
   [Required(ErrorMessage = "ProductId là bắt buộc")]
    public string ProductId { get; set; } = string.Empty;
    
    public int? VariantId { get; set; } // null thì lấy giá product
    public string? Note { get; set; }
    [Required(ErrorMessage = "Số lượng là bắt buộc")]
    [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0")]
    public uint Quantity { get; set; }
}

// V2 - GHN only request
public class FeeShippingV2Request
{
    [Required(ErrorMessage = "OrderId là bắt buộc")]
    public string OrderId { get; set; } = string.Empty;
}

public class ApplyFeeShippingV2Request
{
    [Required(ErrorMessage = "OrderId là bắt buộc")]
    public string OrderId { get; set; } = string.Empty;
}
