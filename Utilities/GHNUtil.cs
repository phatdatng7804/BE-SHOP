using PeShop.Interfaces;
using PeShop.Setting;
using PeShop.Dtos.GHN;
using PeShop.Dtos.Requests;
using System.Text.Json;
using PeShop.Exceptions;
namespace PeShop.Utilities;
public class GHNUtil : IGHNUtil
{
    private readonly IApiHelper _apiHelper;
    private readonly AppSetting _appSetting;
    private readonly GHNSetting _ghnSetting;
    public GHNUtil(IApiHelper apiHelper, AppSetting appSetting, GHNSetting ghnSetting)
    {
        _apiHelper = apiHelper;
        _appSetting = appSetting;
        _ghnSetting = ghnSetting;
    }
    public async Task<ProvinceResponse?> GetListProvinceAsync()
    {
        var url = $"{_appSetting.BaseApiGHN}/master-data/province";
        var response = await _apiHelper.GetAsync<ProvinceResponse>(url, new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" } });
        var data = response?.data.Select(x => new ProvinceDto
        {
            ProvinceID = x.ProvinceID,
            ProvinceName = x.ProvinceName,
            Code = x.Code,
            UpdatedSource = x.UpdatedSource
        }).Where(x => x.UpdatedSource != "internal").ToList();
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi lấy danh sách tỉnh/thành phố");
        }
        return new ProvinceResponse
        {
            code = response?.code ?? 0,
            message = response?.message ?? string.Empty,
            data = data ?? new List<ProvinceDto>()
        };
    }
    public async Task<DistrictResponse?> GetListDistrictAsync(int provinceId)
    {
        var url = $"{_appSetting.BaseApiGHN}/master-data/district";
        var response = await _apiHelper.GetRawAsync<DistrictResponse>(url, new { province_id = provinceId }, new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" } });
        var data = response?.data.Select(x => new DistrictDto
        {
            DistrictID = x.DistrictID,
            DistrictName = x.DistrictName,
            ProvinceID = x.ProvinceID,
            SupportType = x.SupportType,
            Type = x.Type,
            Code = x.Code,
            UpdatedSource = x.UpdatedSource
        }).Where(x => x.UpdatedSource != "internal").ToList();
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi lấy danh sách quận/huyện");
        }
        return new DistrictResponse
        {
            code = response?.code ?? 0,
            message = response?.message ?? string.Empty,
            data = data ?? new List<DistrictDto>()
        };
    }
    public async Task<WardResponse?> GetListWardAsync(int districtId)
    {
        var url = $"{_appSetting.BaseApiGHN}/master-data/ward?district_id={districtId}";
        var response = await _apiHelper.GetAsync<WardResponse>(url, new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" } });
        var data = response?.data.Select(x => new WardDto
        {
            WardCode = x.WardCode,
            DistrictID = x.DistrictID,
            WardName = x.WardName,
            UpdatedSource = x.UpdatedSource
        }).Where(x => x.UpdatedSource != "internal").ToList();
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi lấy danh sách xã/phường");
        }
        return new WardResponse
        {
            code = response?.code ?? 0,
            message = response?.message ?? string.Empty,
            data = data ?? new List<WardDto>()
        };
    }
    public async Task<CreateStoreResponse?> CreateStoreAsync(CreateStoreRequest request)
    {
        var url = $"{_appSetting.BaseApiGHN}/v2/shop/register";
        var response = await _apiHelper.GetRawAsync<CreateStoreResponse>(url, request, new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" } });
        Console.WriteLine($"[GHN] CreateStore response: code={response?.code}");
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi tạo cửa hàng");
        }
        return response;
    }
    public async Task<GetServiceResponse?> GetServiceAsync(GetServiceRequest request)
    {
        // Console.WriteLine("1");
        var url = $"{_appSetting.BaseApiGHN}/v2/shipping-order/available-services";
        var response = await _apiHelper.PostAsync<GetServiceResponse>(url, request, new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" } });
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi lấy danh sách dịch vụ");
        }
        return response;
    }
    public async Task<ShippingResponse?> CalculateFeeShippingAsync(ShippingRequest request)
    {
        // Validate weight (GHN yêu cầu >= 50g)
        if (request.weight <= 0)
        {
            throw new BadRequestException($"Cân nặng không hợp lệ: {request.weight}g. Cân nặng phải > 0.");
        }
        
        // Nếu weight < 50g, set thành 50g (minimum)
        if (request.weight < 50)
        {
            request.weight = 50;
        }
        
        if (request.weight > 30000)
        {
            throw new BadRequestException($"Cân nặng quá lớn: {request.weight}g. Cân nặng tối đa là 30kg (30000g).");
        }
        
        // Validate dimensions
        if (request.length <= 0) request.length = 20;
        if (request.width <= 0) request.width = 20;
        if (request.height <= 0) request.height = 10;
        
        // Lấy service_id từ available-services API nếu chưa có
        if (request.service_id == 0)
        {
            var serviceDto = new GetServiceRequest
            {
                shop_id = request.shop_id,
                from_district = request.from_district_id,
                to_district = request.to_district_id
            };
            Console.WriteLine(JsonSerializer.Serialize(serviceDto));
            var serviceResponse = await GetServiceAsync(serviceDto);
            Console.WriteLine(JsonSerializer.Serialize(serviceResponse));
            // Ưu tiên "Hàng nhẹ" (service_type_id = 2), nếu không có thì lấy service đầu tiên
            var service = serviceResponse?.data?.FirstOrDefault(x => x.service_type_id == 2 || x.short_name == "Hàng nhẹ");
                        //   ?? serviceResponse?.data?.FirstOrDefault();
            Console.WriteLine(JsonSerializer.Serialize(service));
            if (service == null)
            {
                throw new BadRequestException("Không tìm thấy dịch vụ vận chuyển cho route này");
            }
            
            request.service_id = service.service_id;
        }
        
        var url = $"{_appSetting.BaseApiGHN}/v2/shipping-order/fee";
        var header = new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" }, { "ShopId", $"{request.shop_id}" } };
        Console.WriteLine($"[GHN CalculateFee] Request: {JsonSerializer.Serialize(request)}");
        var response = await _apiHelper.PostAsync<ShippingResponse>(url, request, header);
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi tính phí vận chuyển");
        }
        return response;
    }

    public async Task<GHNOrderResponse?> CreateOrderAsync(GHNCreateOrderRequest request)
    {
        var url = $"{_appSetting.BaseApiGHN}/v2/shipping-order/create";
        var header = new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" }, { "ShopId", $"{request.ShopId}" } };
        var response = await _apiHelper.PostAsync<GHNOrderResponse>(url, request, header);
        Console.WriteLine($"[GHN] CreateOrder response: code={response?.code}, order_code={response?.data?.order_code}");
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi tạo đơn hàng");
        }
        return response;
    }
    public async Task<CancelOrderResponse?> CancelOrderAsync(string orderCode)
    {
        var url = $"{_appSetting.BaseApiGHN}/v2/switch-status/cancel";
        var response = await _apiHelper.PostAsync<CancelOrderResponse>(url, new { order_codes = new List<string> { orderCode } }, new Dictionary<string, string> { { "Token", $"{_appSetting.TokenGHN}" } });
        if (response?.code != 200)
        {
            throw new BadRequestException(response?.message ?? "Lỗi khi hủy đơn hàng");
        }
        return response;
    }

    public async Task<SwitchOrderStatusResponse?> SwitchOrderStatusAsync(SwitchOrderStatusRequest request)
    {
        var url = "https://dev-online-gateway.ghn.vn/integration/tool-support/public-api/v2/order/switchStatus";
        
        // Thêm đầy đủ tất cả headers từ GHNSetting
        var headers = new Dictionary<string, string>
        {
            { "Token", _ghnSetting.Token },
            { "Accept", _ghnSetting.Accept },
            { "Accept-Encoding", _ghnSetting.AcceptEncoding },
            { "Accept-Language", _ghnSetting.AcceptLanguage },
            { "Origin", _ghnSetting.Origin },
            { "Referer", _ghnSetting.Referer },
            { "User-Agent", _ghnSetting.UserAgent },
            { "Sec-Ch-Ua", _ghnSetting.SecChUa },
            { "Sec-Ch-Ua-Mobile", _ghnSetting.SecChUaMobile },
            { "Sec-Ch-Ua-Platform", _ghnSetting.SecChUaPlatform },
            { "Sec-Fetch-Dest", _ghnSetting.SecFetchDest },
            { "Sec-Fetch-Mode", _ghnSetting.SecFetchMode },
            { "Sec-Fetch-Site", _ghnSetting.SecFetchSite },
            { "Priority", _ghnSetting.Priority }
        };
        
        // Content-Type sẽ được ApiHelper.PostAsync tự động set khi tạo StringContent
        // Không cần thêm vào đây vì nó là content header, không phải request header

        var payload = new
        {
            order_code = request.OrderCode,
            status = request.Status,
            action = request.Action ?? "",
            reason = request.Reason ?? "",
            reasonCode = request.ReasonCode ?? ""
        };
        Console.WriteLine($"[GHN] SwitchOrderStatus payload: {JsonSerializer.Serialize(payload)}");
        Console.WriteLine($"[GHN] SwitchOrderStatus headers: {JsonSerializer.Serialize(headers)}");
        var response = await _apiHelper.PostAsync<SwitchOrderStatusResponse>(url, payload, headers);
        Console.WriteLine($"[GHN] SwitchOrderStatus response: code={response?.code}");
        return response;
    }

    public async Task<GHNTrackingResponse?> GetTrackingLogsAsync(string orderCode)
    {
        var url = $"{_appSetting.BaseApiGHNTracking}/tracking-logs";
        var request = new GHNTrackingRequest { OrderCode = orderCode };
        
        // Sử dụng các headers từ GHNSetting giống như SwitchOrderStatusAsync
        var headers = new Dictionary<string, string>
        {
            { "Accept", _ghnSetting.Accept },
            { "Accept-Encoding", _ghnSetting.AcceptEncoding },
            { "User-Agent", _ghnSetting.UserAgent },
            { "Connection", "keep-alive" }
        };
        
        Console.WriteLine("Request: " + JsonSerializer.Serialize(request));
        var response = await _apiHelper.PostAsync<GHNTrackingResponse>(url, request, headers);
        if (response?.Code != 200)
        {
            throw new BadRequestException(response?.Message ?? "Lỗi khi lấy tracking logs");
        }
        return response;
    }
}