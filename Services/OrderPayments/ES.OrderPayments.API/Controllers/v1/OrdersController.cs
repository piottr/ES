using ES.OrderPayments.API.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ES.OrderPayments.API.Controllers;

[ApiController]
[Route("api/v1")]
public class OrdersController : ControllerBase
{
    private readonly OrderPaymentsDbContext _context;

    public OrdersController(OrderPaymentsDbContext context)
    {
        _context = context;
    }


    [HttpGet("orders/{orderId}")]
    public async Task<IActionResult> GetOrder(string orderId)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderId == orderId);

        if (order == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = $"Zamówienie o ID '{orderId}' nie istnieje.",
                Instance = HttpContext.Request.Path
            });
        }

        return Ok(order);
    }

    // do usunięcia po dodaniu dedykowanego outbox workera
    [HttpGet("outbox/pending")]
    public async Task<IActionResult> GetPendingOutbox()
    {
        var messages = await _context.OutboxMessages
            .Where(m => m.ProcessedOnUtc == null)
            .OrderBy(m => m.OccurredOnUtc)
            .AsNoTracking()
            .ToListAsync();

        return Ok(messages);
    }
}
