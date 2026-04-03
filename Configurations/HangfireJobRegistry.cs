using Hangfire;
using PeShop.Services.Interfaces;
namespace PeShop.Configurations
{
    public static class HangfireJobRegistry
    {
        public static void RegisterRecurringJobs(this IServiceProvider provider)
        {
            var recurringJobManager = provider.GetRequiredService<IRecurringJobManager>();
            
            // Dọn token hết hạn mỗi 10 phút
            // recurringJobManager.AddOrUpdate<AuthService>(
            //     "clear-expired-tokens",
            //     service => service.ClearExpiredTokens(),
            //     "*/10 * * * *");

            // Sắp xếp sản phẩm mỗi ngày 0h
            recurringJobManager.AddOrUpdate<ISQLPureService>(
                "sort-products",
                service => service.SortProductsAsync(),
                Cron.Daily);
            
            // Check products mỗi phút
            recurringJobManager.AddOrUpdate<IJobService>(
                "check-products",
                service => service.ApproveProductJobAsync(),
                "* * * * *"); // Mỗi phút 
            
            // Reload cache flask mỗi 35 phút
            recurringJobManager.AddOrUpdate<IJobService>(
                "reload-cache-flask",
                service => service.ReloadCacheFlaskAsync(),
                "*/35 * * * *");
            
            // Lưu traffic data mỗi giờ vào phút 00
            recurringJobManager.AddOrUpdate<IJobService>(
                "save-traffic-data",
                service => service.SaveTrafficDataAsync(),
                "0 * * * *"); // Mỗi giờ vào phút 00
            
            // Xử lý payouts mỗi phút
            recurringJobManager.AddOrUpdate<IJobService>(
                "process-payouts-to-wallet",
                service => service.ProcessPayoutsToWalletAsync(),
                "* * * * *"); // Mỗi phút

            // Cache 200 random products vào Redis mỗi phút
            recurringJobManager.AddOrUpdate<IJobService>(
                "cache-products-to-redis",
                service => service.CacheProductsToRedisAsync(),
                "* * * * *"); // Mỗi phút

            // Cache dashboard data vào Redis mỗi phút
            recurringJobManager.AddOrUpdate<IJobService>(
                "cache-dashboard-to-redis",
                service => service.CacheDashboardToRedisAsync(),
                "* * * * *"); // Mỗi phút
        }
    }
}
