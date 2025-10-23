using EcommerceAPI.DTOs;
using EcommerceAPI.Interfaces;
using EcommerceAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            IOrderService orderService,
            ILogger<OrdersController> logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<Order>> CreateOrder([FromBody] CreateOrderRequest request)
        {
            var userId = GetUserIdFromRequest();

            try
            {
                var order = await _orderService.CreateOrderFromCartAsync(userId, request.ShippingAddress);
                return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar pedido para usuário {UserId}", userId);
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("direct")]
        public async Task<ActionResult<Order>> CreateDirectOrder([FromBody] CreateDirectOrderRequest request)
        {
            var userId = GetUserIdFromRequest();

            try
            {
                var order = await _orderService.CreateDirectOrderAsync(userId, request.Items, request.ShippingAddress);
                return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar pedido direto para usuário {UserId}", userId);
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Order>> GetOrder(string id)
        {
            var userId = GetUserIdFromRequest();

            if (!await _orderService.CanUserAccessOrderAsync(userId, id))
            {
                return Forbid();
            }

            var order = await _orderService.GetOrderAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            return Ok(order);
        }

        [HttpGet("user/my-orders")]
        public async Task<ActionResult<List<Order>>> GetMyOrders()
        {
            var userId = GetUserIdFromRequest();
            var orders = await _orderService.GetUserOrdersAsync(userId);
            return Ok(orders);
        }

        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateOrderStatus(string id, [FromBody] UpdateOrderStatusRequest request)
        {
            try
            {
                await _orderService.UpdateOrderStatusAsync(id, request.Status);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao atualizar status do pedido {OrderId}", id);
                return BadRequest("Erro ao atualizar status do pedido");
            }
        }

        private string GetUserIdFromRequest()
        {
            return HttpContext.Request.Headers["X-User-Id"].FirstOrDefault() ?? "anonymous";
        }
    }
}