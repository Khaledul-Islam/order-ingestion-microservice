using Microsoft.AspNetCore.Mvc;
using OrderIngestion.Models;
using OrderIngestion.Data;
using OrderIngestion.Services;

namespace OrderIngestion.Controllers;

[ApiController]
[Route("api/v1/orders")]
public class OrdersController(IOrderRepository repo, ILogisticsService logistics, ILogger<OrdersController> logger)
    : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] OrderRequest req)
    {
        if (req == null) return BadRequest(new { code = "ERR_INVALID_PAYLOAD", message = "Payload is required" });

        // idempotency key header
        var idempotencyKey = Request.Headers["Idempotency-Key"].FirstOrDefault() ?? req.RequestId;
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { code = "ERR_MISSING_IDEMPOTENCY_KEY", message = "Idempotency-Key header or requestId is required" });

        // Basic validation
        if (req.Customer == null || string.IsNullOrWhiteSpace(req.Customer.Email))
            return BadRequest(new { code = "ERR_INVALID_CUSTOMER_EMAIL", message = "Customer email is required" });

        if (!System.Text.RegularExpressions.Regex.IsMatch(req.Customer.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            return BadRequest(new { code = "ERR_INVALID_CUSTOMER_EMAIL", message = "Customer email format invalid" });

        if (req.Items == null || !req.Items.Any())
            return BadRequest(new { code = "ERR_INVALID_ITEM", message = "At least one item required" });

        foreach (var it in req.Items)
        {
            if (it.Quantity <= 0 || it.UnitPrice <= 0)
                return BadRequest(new { code = "ERR_INVALID_ITEM", message = "Item quantity and unitPrice must be > 0" });
        }

        try
        {
            var orderId = await repo.InsertOrderAsync(idempotencyKey, req);

            // Fire-and-forget the logistics call so API is responsive.
            // We log exceptions inside the service; don't await here.
            _ = Task.Run(async () =>
            {
                try
                {
                    await logistics.NotifyLogisticsAsync(orderId, req);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Logistics notification failed for order {OrderId}", orderId);
                }
            });

            return Accepted(new { orderId, message = "Order accepted" });
        }
        catch (ArgumentException aex)
        {
            return BadRequest(new { code = "ERR_INVALID_PAYLOAD", message = aex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create order");
            return StatusCode(500, new { code = "ERR_INTERNAL", message = "Internal server error" });
        }
    }
}