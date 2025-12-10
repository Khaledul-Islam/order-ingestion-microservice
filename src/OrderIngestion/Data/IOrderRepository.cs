using OrderIngestion.Models;

namespace OrderIngestion.Data;

public interface IOrderRepository
{
    Task<int> InsertOrderAsync(string requestId, OrderRequest req);
}