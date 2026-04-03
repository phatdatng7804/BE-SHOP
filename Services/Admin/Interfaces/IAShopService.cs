using PeShop.Dtos.Requests;
using PeShop.Dtos.Responses;
using PeShop.Dtos.Shared;

namespace PeShop.Services.Admin.Interfaces;

public interface IAShopService
{
    Task<PaginationResponse<AShopResponse>> GetShopsAsync(AGetShopRequest request);
    Task<AShopDetailResponse?> GetShopDetailAsync(string shopId);
    Task<StatusResponse> UpdateShopStatusAsync(string shopId, AUpdateShopStatusRequest request);
    Task<StatusResponse> UpdateShopInfoAsync(string shopId, AUpdateShopInfoRequest request);
}

