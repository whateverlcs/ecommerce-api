using EcommerceAPI.Interfaces;
using EcommerceAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;
        private readonly IOrderService _orderService;
        private readonly ILogger<CartController> _logger;

        public CartController(
            ICartService cartService,
            IOrderService orderService,
            ILogger<CartController> logger)
        {
            _cartService = cartService;
            _orderService = orderService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<ShoppingCart>> GetCart()
        {
            var userId = GetUserIdFromRequest();
            var cart = await _cartService.GetCartAsync(userId);
            return Ok(cart);
        }

        [HttpPost("items")]
        public async Task<ActionResult<ShoppingCart>> AddToCart([FromBody] CartItemRequest request)
        {
            var userId = GetUserIdFromRequest();

            try
            {
                var cart = await _cartService.AddToCartAsync(userId, request.ProductId, request.Quantity);
                return Ok(cart);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("items/{productId}")]
        public async Task<ActionResult<ShoppingCart>> UpdateCartItem(string productId, [FromBody] int quantity)
        {
            var userId = GetUserIdFromRequest();

            try
            {
                var cart = await _cartService.UpdateCartItemAsync(userId, productId, quantity);
                return Ok(cart);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("items/{productId}")]
        public async Task<ActionResult<ShoppingCart>> RemoveFromCart(string productId)
        {
            var userId = GetUserIdFromRequest();
            var cart = await _cartService.RemoveFromCartAsync(userId, productId);
            return Ok(cart);
        }

        [HttpDelete("clear")]
        public async Task<IActionResult> ClearCart()
        {
            var userId = GetUserIdFromRequest();
            await _cartService.ClearCartAsync(userId);
            return NoContent();
        }

        [HttpPost("checkout")]
        public async Task<ActionResult<Order>> Checkout([FromBody] Address shippingAddress)
        {
            var userId = GetUserIdFromRequest();

            try
            {
                if (!await _cartService.ValidateCartForCheckoutAsync(userId))
                {
                    return BadRequest("Carrinho vazio");
                }

                var order = await _orderService.CreateOrderFromCartAsync(userId, shippingAddress);

                return Ok(order);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        private string GetUserIdFromRequest()
        {
            return HttpContext.Request.Headers["X-User-Id"].FirstOrDefault() ?? "anonymous";
        }
    }
}