using System.Collections.Generic;

namespace OrderIngestion.Models;

public class OrderRequest
{
    public string? RequestId { get; set; }
    public CustomerDto? Customer { get; set; }
    public List<OrderItemDto>? Items { get; set; }
}

public class CustomerDto
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

public class OrderItemDto
{
    public string? SKU { get; set; }
    public string? Name { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}