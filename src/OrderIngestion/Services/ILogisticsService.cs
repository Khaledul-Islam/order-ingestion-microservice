using OrderIngestion.Models;

namespace OrderIngestion.Services;

public interface ILogisticsService
{
    Task NotifyLogisticsAsync(int orderId, OrderRequest req);
}