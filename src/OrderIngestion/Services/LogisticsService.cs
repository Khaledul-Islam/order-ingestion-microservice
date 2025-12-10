using OrderIngestion.Models;

namespace OrderIngestion.Services;

public class LogisticsService(ILogger<LogisticsService> logger) : ILogisticsService
{
    public async Task NotifyLogisticsAsync(int orderId, OrderRequest req)
    {
        // Simulate network call to third-party that takes 2 seconds.
        logger.LogInformation("Simulating logistics call for Order {OrderId}", orderId);
        await Task.Delay(2000);
        // Log result — in real world, call HTTP client and handle failures/retries.
        logger.LogInformation("Logistics notified for Order {OrderId}", orderId);
    }
}