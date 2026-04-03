using PeShop.Services.Interfaces;
using PeShop.Services.Admin.Interfaces;
using PeShop.Models.Enums;
using Hangfire;
using PeShop.Constants;
using PeShop.Dtos.Responses;
using PeShop.Interfaces;
using PeShop.Dtos.Shared;
using PeShop.Dtos.Job;
using PeShop.Setting;
using PeShop.Data.Repositories.Interfaces;
using PeShop.Data.Repositories;
using PeShop.Models.Entities;
using System.Text.Json;
using System.Text.Json.Nodes;
using Models.Enums;
using PeShop.Dtos.API;
using PeShop.GlobalVariables;
using PeShop.Exceptions;
using System.IO;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using PeShop.Helpers;
using PeShop.Data.Contexts;
using Microsoft.EntityFrameworkCore;
namespace PeShop.Services;

public class JobService : IJobService
{
    private readonly IVoucherService _voucherService;
    private readonly IRedisUtil _redisUtil;

    private readonly IUserRankRepository _userRankRepository;
    private readonly IRankService _rankService;
    private readonly AppSetting _appSetting;
    private readonly IApiHelper _apiHelper;
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly RequestCounterHelper _requestCounterHelper;
    private readonly ITrafficsService _trafficsService;
    private readonly IPayoutRepository _payoutRepository;
    private readonly PeShopDbContext _context;
    private readonly ILogRepository _logRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDashboardService _dashboardService;
    
    public JobService(IVoucherService voucherService, IRedisUtil redisUtil, AppSetting appSetting, IApiHelper apiHelper, IOrderRepository orderRepository, IUserRankRepository userRankRepository, IRankService rankService, IProductRepository productRepository, ITransactionRepository transactionRepository, IBackgroundJobClient backgroundJobClient, IWebHostEnvironment webHostEnvironment, RequestCounterHelper requestCounterHelper, ITrafficsService trafficsService, IPayoutRepository payoutRepository, PeShopDbContext context, ILogRepository logRepository, IUserRepository userRepository, IDashboardService dashboardService)
    {
        _voucherService = voucherService;
        _redisUtil = redisUtil;
        _userRankRepository = userRankRepository;
        _rankService = rankService;
        _appSetting = appSetting;
        _apiHelper = apiHelper;
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _transactionRepository = transactionRepository;
        _backgroundJobClient = backgroundJobClient;
        _webHostEnvironment = webHostEnvironment;
        _requestCounterHelper = requestCounterHelper;
        _trafficsService = trafficsService;
        _payoutRepository = payoutRepository;
        _context = context;
        _logRepository = logRepository;
        _userRepository = userRepository;
        _dashboardService = dashboardService;
    }
    public async Task UpdatePaymentStatusFailedInOrderAsync(string orderId, string userId)
    {

        var order = await _orderRepository.GetOrderByIdAsync(orderId, userId);
        if (order == null)
        {
            return;
        }
        if (order.StatusPayment == PaymentStatus.Processing)
        {
            order.StatusPayment = PaymentStatus.Failed;
            Console.WriteLine("order: " + JsonSerializer.Serialize(order));
            await _orderRepository.UpdatePaymentStatusInOrderAsync(order);
        }
    }
    public async Task SetExpireVoucherAsync(string voucherId, DateTime startTime, DateTime endTime, string voucherType)
    {
        var now = DateTime.Now;
        var startDelay = startTime - now;
        var endDelay = endTime - now;

        // --- Kích hoạt ---
        if (startDelay > TimeSpan.Zero)
        {
            if (voucherType == VoucherTypeConstant.System)
            {
                BackgroundJob.Schedule<IVoucherService>(
                    s => s.UpdateStatusVoucherSystemAsync(voucherId, VoucherStatus.Active, null),
                    startDelay
                );
            }
            else if (voucherType == VoucherTypeConstant.Shop)
            {
                BackgroundJob.Schedule<IVoucherService>(
                    s => s.UpdateStatusVoucherShopAsync(voucherId, VoucherStatus.Active, null),
                    startDelay
                );
            }
        }
        else
        {
            Console.WriteLine("startDelay: " + startDelay);
            if (voucherType == VoucherTypeConstant.System)
            {
                await _voucherService.UpdateStatusVoucherSystemAsync(voucherId, VoucherStatus.Active, null);
            }
            else if (voucherType == VoucherTypeConstant.Shop)
            {
                await _voucherService.UpdateStatusVoucherShopAsync(voucherId, VoucherStatus.Active, null);
            }
        }

        // --- Hết hạn ---
        if (endDelay > TimeSpan.Zero)
        {
            if (voucherType == VoucherTypeConstant.System)
            {
                BackgroundJob.Schedule<IVoucherService>(
                    s => s.UpdateStatusVoucherSystemAsync(voucherId, VoucherStatus.Expired, endTime),
                    endDelay
                );
            }
            else if (voucherType == VoucherTypeConstant.Shop)
            {
                BackgroundJob.Schedule<IVoucherService>(
                    s => s.UpdateStatusVoucherShopAsync(voucherId, VoucherStatus.Expired, endTime),
                    endDelay
                );
            }
        }
    }
    public async Task DeleteOrderOnRedisAsync(string orderId, string userId, bool isBank)
    {
        await _redisUtil.DeleteAsync($"order_{userId}_{orderId}");

        await _redisUtil.DeleteAsync($"voucher_eligibility_{userId}_{orderId}");

        await _redisUtil.DeleteAsync($"calculated_order_{userId}_{orderId}");

        await _redisUtil.DeleteAsync($"fee_shipping_{userId}_{orderId}");
        await _redisUtil.DeleteAsync($"fee_shipping_v2_{userId}_{orderId}");

        await _redisUtil.DeleteAsync($"promotion_in_order_{userId}_{orderId}");
        if (isBank)
        {
            await _redisUtil.DeleteAsync($"order_payment_processing_{userId}");
        }
    }
    public Task SetJobAsync(JobDto dto)
    {
        Console.WriteLine("SetJobAsync: " + JsonSerializer.Serialize(dto));

        // ✅ Xử lý DateTime UTC đúng cách
        DateTime utcDateTime = dto.RunTime.Kind == DateTimeKind.Utc
            ? dto.RunTime
            : DateTime.SpecifyKind(dto.RunTime, DateTimeKind.Utc);

        var runTime = new DateTimeOffset(utcDateTime, TimeSpan.Zero);
        var delay = runTime - DateTimeOffset.Now;
        
        // ✅ Convert JsonElement thành string JSON để lưu vào Hangfire (tránh serialize metadata)
        // Lưu JsonData dưới dạng string để Hangfire có thể deserialize lại đúng
        if (dto.JsonData is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.String)
            {
                // Nếu là string, lấy string đó
                dto.JsonData = jsonElement.GetString() ?? string.Empty;
            }
            else
            {
                // Nếu là object, convert thành JSON string
                // Deserialize JsonElement thành object rồi serialize lại thành string
                try
                {
                    var obj = JsonSerializer.Deserialize<object>(jsonElement);
                    dto.JsonData = JsonSerializer.Serialize(obj);
                }
                catch
                {
                    // Fallback: dùng GetRawText() nếu có thể
                    try
                    {
                        dto.JsonData = jsonElement.GetRawText();
                    }
                    catch
                    {
                        // Cuối cùng: giữ nguyên, sẽ xử lý ở RunJobAsync
                        Console.WriteLine("Warning: Could not convert JsonElement to string");
                    }
                }
            }
        }
        
        Console.WriteLine("dto.JsonData after convert: " + JsonSerializer.Serialize(dto.JsonData));
        if (!string.IsNullOrEmpty(dto.Id))
        {
            // Tự đặt ID cho job từ dto.Id
            // Hangfire không hỗ trợ set custom ID trực tiếp cho scheduled job
            // Nên dùng Create với ScheduledState, sau đó có thể dùng dto.Id để track
            var hangfireJobId = _backgroundJobClient.Create(
                () => RunJobAsync(dto),
                new Hangfire.States.ScheduledState(delay)
            );
            // Lưu mapping giữa dto.Id và hangfireJobId vào file
            SaveJobMapping(dto.Id, hangfireJobId);
            Console.WriteLine($"Job created with custom ID: {dto.Id}, Hangfire JobId: {hangfireJobId}");
        }
        else
        {
            // Để Hangfire tự tạo ID
            BackgroundJob.Schedule<JobService>(
                s => s.RunJobAsync(dto),
                runTime
            );
        }

        return Task.CompletedTask;
    }

    public Task DeleteJobAsync(string jobId)
    {
        if (string.IsNullOrEmpty(jobId))
        {
            throw new BadRequestException("Job ID is required");
        }

        // Tìm Hangfire JobId từ custom ID
        var hangfireJobId = GetHangfireJobId(jobId);

        if (!string.IsNullOrEmpty(hangfireJobId))
        {
            // Xóa job bằng Hangfire job ID
            BackgroundJob.Delete(hangfireJobId);
            // Xóa mapping khỏi file
            RemoveJobMapping(jobId);
            Console.WriteLine($"Deleted job with custom ID: {jobId}, Hangfire JobId: {hangfireJobId}");
        }
        else
        {
            // Nếu không tìm thấy mapping, coi như jobId là Hangfire JobId trực tiếp
            BackgroundJob.Delete(jobId);
            Console.WriteLine($"Deleted job with Hangfire JobId: {jobId}");
        }

        return Task.CompletedTask;
    }

    private string JobMappingFilePath
    {
        get
        {
            var dataPath = Path.Combine(_webHostEnvironment.ContentRootPath, "data");
            // Đảm bảo thư mục data tồn tại
            if (!Directory.Exists(dataPath))
            {
                Directory.CreateDirectory(dataPath);
            }
            return Path.Combine(dataPath, "job_mappings.json");
        }
    }

    private void SaveJobMapping(string customId, string hangfireJobId)
    {
        try
        {
            var mappings = LoadJobMappings();
            mappings[customId] = hangfireJobId;

            var json = JsonSerializer.Serialize(mappings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(JobMappingFilePath, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving job mapping: {ex.Message}");
        }
    }

    private string? GetHangfireJobId(string customId)
    {
        try
        {
            var mappings = LoadJobMappings();
            return mappings.TryGetValue(customId, out var jobId) ? jobId : null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting job mapping: {ex.Message}");
            return null;
        }
    }

    private void RemoveJobMapping(string customId)
    {
        try
        {
            var mappings = LoadJobMappings();
            if (mappings.Remove(customId))
            {
                var json = JsonSerializer.Serialize(mappings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(JobMappingFilePath, json);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error removing job mapping: {ex.Message}");
        }
    }

    private Dictionary<string, string> LoadJobMappings()
    {
        try
        {
            if (File.Exists(JobMappingFilePath))
            {
                var json = File.ReadAllText(JobMappingFilePath);
                var mappings = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                return mappings ?? new Dictionary<string, string>();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading job mappings: {ex.Message}");
        }
        return new Dictionary<string, string>();
    }

    public async Task RunJobAsync(JobDto dto)
    {
        var apiName = dto.ApiName;
        var apiUrl = $"{apiName}";
        var headers = new Dictionary<string, string>
        {
            { "API-KEY", $"{_appSetting.ApiKeySystem}"}
        };
        Console.WriteLine("API-KEY: " + headers["API-KEY"]);
        
        // ✅ Convert JsonData thành object để gửi (không phải string JSON)
        object? requestBody = null;
        
        if (dto.JsonData is string jsonString)
        {
            // Nếu là string JSON, parse thành object
            try
            {
                requestBody = JsonSerializer.Deserialize<object>(jsonString);
            }
            catch
            {
                // Nếu không parse được, giữ nguyên string
                requestBody = jsonString;
            }
        }
        else if (dto.JsonData is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.String)
            {
                // Nếu JsonElement là string, parse string đó thành object
                var str = jsonElement.GetString();
                if (!string.IsNullOrEmpty(str))
                {
                    try
                    {
                        requestBody = JsonSerializer.Deserialize<object>(str);
                    }
                    catch
                    {
                        requestBody = str;
                    }
                }
            }
            else
            {
                // Nếu JsonElement là object, deserialize thành object
                try
                {
                    requestBody = JsonSerializer.Deserialize<object>(jsonElement);
                }
                catch
                {
                    try
                    {
                        requestBody = JsonSerializer.Deserialize<object>(jsonElement.GetRawText());
                    }
                    catch
                    {
                        Console.WriteLine("Warning: Could not convert JsonElement to object");
                    }
                }
            }
        }
        else
        {
            requestBody = dto.JsonData;
        }
        
        Console.WriteLine("requestBody: " + JsonSerializer.Serialize(requestBody));
        var response = await _apiHelper.PostAsync<string>(apiUrl, requestBody, headers);
        if (!string.IsNullOrEmpty(response))
        {
            Console.WriteLine("Job executed successfully");
        }
        else
        {
            Console.WriteLine("Job executed failed");
        }
    }

    public async Task UpdateUserRankAsync(string userId, decimal totalSpent)
    {
        var userRank = await _userRankRepository.GetUserRankByIdAsync(userId);

        if (userRank == null)
        {
            var rank = await _rankService.GetRankByTotalSpentAsync(totalSpent);
            if (rank == null)
            {
                return;
            }
            await _userRankRepository.CreateUserRankAsync(new UserRank
            {
                Id = Guid.NewGuid().ToString(),
                UserId = userId,
                RankId = rank.Id,
                TotalSpent = totalSpent,
                AchievedAt = DateTime.Now,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                CreatedBy = userId,
                UpdatedBy = userId
            });
        }
        else
        {
            userRank.TotalSpent += totalSpent;
            var rank = await _rankService.GetRankByTotalSpentAsync(userRank.TotalSpent ?? totalSpent);
            if (userRank.RankId != rank.Id)
            {
                userRank.AchievedAt = DateTime.Now;
            }
            userRank.RankId = rank.Id;
            userRank.UpdatedAt = DateTime.Now;
            await _userRankRepository.UpdateUserRankAsync(userRank);
        }
    }
    public async Task UpdateReviewInProductAsync(string productId, float rating)
    {
        var product = await _productRepository.GetProductByIdAsync(productId);
        if (product == null)
        {
            return;
        }
        product.ReviewCount++;
        product.ReviewPoint = (product.ReviewPoint * product.ReviewCount + rating) / product.ReviewCount;
        product.UpdatedAt = DateTime.Now;
        await _productRepository.UpdateProductAsync(product);
    }
    public async Task ApproveProductJobAsync()
    {
        var key = KeyConstants.ApproveProduct;
        Console.WriteLine("key: " + key);
        // var products = await _productRepository.GetProductsByStatusAsync(ProductStatus.Pending);
        var productInRedis = await _redisUtil.GetAsync<List<ProductApi>>(key);
        Console.WriteLine("productInRedis: " + JsonSerializer.Serialize(productInRedis));
        if (productInRedis == null || productInRedis.Count == 0)
        {
            return;
        }
        HandleProduct.IsRunningHandleProduct = true;
        var productDtos = productInRedis.Select(p => new ProductApi
        {
            id = p.id ?? string.Empty,
            name = p.name,
            imgMain = p.imgMain
        }).ToList();
        await _transactionRepository.ExecuteInTransactionAsync(async () =>
        {
            var response = await _apiHelper.PostAsync<ApproveProductResponse>($"{_appSetting.BaseApiFlask}/approve_products", new ApproveProductDto { Products = productDtos });
            // await _apiHelper.PostAsync<dynamic>($"{_appSetting.BaseApiFlask}/add_to_vector", new ApproveProductDto { Products = productDtos });
            // Console.WriteLine("Response: " + JsonSerializer.Serialize(response));
            if (response?.Results != null)
            {
                // Console.WriteLine("Response: " + JsonSerializer.Serialize(response));
                foreach (var result in response.Results)
                {
                    if (result.IsApprove == true)
                    {
                        // Console.WriteLine("Approve product: " + result.Id);
                        await _productRepository.UpdateProductStatusAsync(result.Id, ProductStatus.Active, null);
                    }
                    else if (result.IsApprove == false)
                    {
                        // Console.WriteLine("Lock product: " + result.Id);
                        await _productRepository.UpdateProductStatusAsync(result.Id, ProductStatus.Locked, result.Reason);
                    }
                    else
                    {
                        await _productRepository.UpdateProductStatusAsync(result.Id, ProductStatus.Unspecified, null);
                    }
                }
            }
        });
        
        // Xóa key trên Redis sau khi xử lý thành công
        try
        {
            await _redisUtil.DeleteAsync(key);
            Console.WriteLine($"Đã xóa key Redis: {key}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lỗi khi xóa key Redis {key}: {ex.Message}");
            // Không throw để không ảnh hưởng đến flow chính
        }
        
        HandleProduct.IsRunningHandleProduct = false;
    }
    public async Task SaveTrafficDataAsync()
    {
        try
        {
            // Lấy dữ liệu từ counter
            var totalRequests = (int)_requestCounterHelper.GetTotalCount();
            var processedRequests = (int)_requestCounterHelper.GetProcessedCount();

            var endTime = DateTime.Now;
            var startTime = endTime.AddHours(-1);
            string format = "yyyy-MM-ddTHH:mm:ss";
            string url = $"{_appSetting.BaseApiBackendJava}/system/log-statistics"+$"?startDate={startTime.ToString(format)}&endDate={endTime.ToString(format)}";
            var header = new Dictionary<string, string>
            {
                {"API-KEY" , $"{_appSetting.ApiKeySystem}"}
            };

            var totalRequestBEJava = await _apiHelper.GetAsync<TrafficJavaDto>(url, header);
            if (totalRequestBEJava != null)
            {
                totalRequests += totalRequestBEJava.content;
                Console.WriteLine("totalRequestBEJava: "+totalRequestBEJava.content);
            }
            // Tạo record mới
            var traffic = new RequestTraffic
            {
                TotalRequests = totalRequests,
                ProcessedRequests = processedRequests,
                CreatedAt = DateTime.Now
            };

            // Lưu vào database
            await _trafficsService.CreateTraffic(traffic);

            // Reset counter sau khi lưu
            _requestCounterHelper.Reset();
        }
        catch (Exception ex)
        {
            // Log error nhưng không throw để job không bị fail
            Console.WriteLine($"Error saving traffic data: {ex.Message}");
        }
    }

    public async Task ReloadCacheFlaskAsync()
    {
        var response = await _apiHelper.GetAsync<dynamic>($"{_appSetting.BaseApiFlask}/reload_cache");
        Console.WriteLine(response);
    }

    /// Xử lý payouts có status = Processing (3): cộng net_amount vào wallet balance và chuyển status thành Completed
    /// Tất cả trong 1 transaction để đảm bảo atomicity
    public async Task ProcessPayoutsToWalletAsync()
    {
        try
        {
            // Lấy tất cả payouts có status = Processing (3)
            var payouts = await _payoutRepository.GetPayoutsByStatusAsync(PayoutStatus.Processing);
            
            // Nếu không có payout nào cần xử lý, return sớm để tránh tạo transaction không cần thiết
            if (payouts.Count == 0)
            {
                return;
            }

            await _transactionRepository.ExecuteInTransactionAsync(async () =>
            {
                foreach (var payout in payouts)
                {
                    if (payout.NetAmount == null || payout.NetAmount <= 0)
                    {
                        Console.WriteLine($"Payout {payout.Id} có NetAmount không hợp lệ: {payout.NetAmount}");
                        continue;
                    }

                    if (string.IsNullOrEmpty(payout.ShopId))
                    {
                        Console.WriteLine($"Payout {payout.Id} không có ShopId");
                        continue;
                    }

                    // Tìm wallet của shop
                    var wallet = await _context.Wallets
                        .FirstOrDefaultAsync(w => w.ShopId == payout.ShopId);

                    if (wallet == null)
                    {
                        Console.WriteLine($"Không tìm thấy wallet cho shop {payout.ShopId}");
                        continue;
                    }

                    // Cộng net_amount vào balance
                    wallet.Balance = (wallet.Balance ?? 0) + payout.NetAmount.Value;
                    wallet.UpdatedAt = DateTime.Now;

                    // Update payout status thành Completed (1)
                    await _payoutRepository.UpdatePayoutStatusByIdAsync(payout.Id, PayoutStatus.Completed);
                    payout.PaidAt = DateTime.Now;

                    Console.WriteLine($"Đã xử lý payout {payout.Id}: +{payout.NetAmount} vào wallet shop {payout.ShopId}");
                }

                // SaveChangesAsync sẽ được gọi tự động trong ExecuteInTransactionAsync
            });
        }
        catch (Exception ex)
        {
            // Log error nhưng không throw để job không bị fail
            Console.WriteLine($"Error processing payouts to wallet: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
    }

    public async Task CreateSystemLogAsync(string userId, string content)
    {
        // Lấy thông tin user để lấy tên
        var user = await _userRepository.GetByIdAsync(userId);
        var userName = user?.Name ?? "Unknown";
        
        // Ghép userName với content
        var fullContent = $"{userName}: {content}";
        
        // Gọi log repository để lưu
        await _logRepository.CreateLogAsync(fullContent);
    }

    public async Task CacheProductsToRedisAsync()
    {
        try
        {
            // Get tổng số products
            var totalCount = await _productRepository.GetCountProductAsync();
            
            if (totalCount == 0)
            {
                Console.WriteLine("[CacheProducts] No products found in database");
                return;
            }
            
            // Random 200 products trong khoảng [0, totalCount)
            var random = new Random();
            var selectedProducts = new List<ProductDto>();
            var productsToGet = Math.Min(200, totalCount); // Nếu < 200 products thì lấy tất cả
            
            // Tạo list các page numbers cần get (mỗi page 20 products)
            var pagesNeeded = (int)Math.Ceiling((double)productsToGet / 20);
            var totalPages = (int)Math.Ceiling((double)totalCount / 20);
            
            // Random các pages khác nhau
            var selectedPages = new HashSet<int>();
            while (selectedPages.Count < Math.Min(pagesNeeded, totalPages))
            {
                var randomPage = random.Next(1, totalPages + 1);
                selectedPages.Add(randomPage);
            }
            
            // Get products từ các pages đã random
            var allProducts = new List<Models.Entities.Product>();
            foreach (var page in selectedPages)
            {
                var products = await _productRepository.GetListProductAsync(page, 20);
                allProducts.AddRange(products);
            }
            
            // Random lại để lấy đúng 200 products (nếu có nhiều hơn)
            if (allProducts.Count > productsToGet)
            {
                allProducts = allProducts.OrderBy(x => random.Next()).Take(productsToGet).ToList();
            }
            
            // Map products to ProductDto
            var productDtos = allProducts.Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name ?? string.Empty,
                Image = p.ImgMain ?? string.Empty,
                ReviewCount = p.ReviewCount ?? 0,
                ReviewPoint = p.ReviewPoint ?? 0,
                Price = p.Price ?? 0,
                BoughtCount = p.BoughtCount ?? 0,
                AddressShop = p.Shop?.NewProviceId ?? string.Empty,
                Slug = p.Slug ?? string.Empty,
                ShopId = p.Shop?.Id ?? string.Empty,
                ShopName = p.Shop?.Name ?? string.Empty,
                HasPromotion = null, // Sẽ được set sau từ Redis
                HasFlashSale = null, // Sẽ được set sau từ Redis
                FlashSalePrice = null // Sẽ được set sau từ DB khi cần
            }).ToList();

            // Cache vào Redis
            await _redisUtil.SetAsync(KeyConstants.CachedProductsList, productDtos);
            Console.WriteLine($"[CacheProducts] Cached {productDtos.Count} random products (from {totalCount} total) to Redis at {DateTime.Now}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CacheProducts] Error caching products to Redis: {ex.Message}");
        }
    }

    public async Task CacheDashboardToRedisAsync()
    {
        try
        {
            // Get dashboard data directly from database (bypass cache)
            var dashboardData = await _dashboardService.GetOverallFromDatabaseAsync();
            
            // Cache vào Redis với TTL 60 giây (để đảm bảo data không quá cũ nếu job bị delay)
            await _redisUtil.SetAsync(KeyConstants.DashboardOverall, dashboardData, TimeSpan.FromSeconds(60));
            Console.WriteLine($"[CacheDashboard] Cached dashboard data to Redis at {DateTime.Now}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CacheDashboard] Error caching dashboard to Redis: {ex.Message}");
        }
    }

    private class TrafficJavaDto
    {
        public string error { get; set; } = string.Empty;
        public int content { get; set; } = 0;
    }
}
