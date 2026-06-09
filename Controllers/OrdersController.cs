using GameStop.Data;
using GameStop.Models;
using GameStop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameStop.Controllers
{
    public class OrdersController : Controller
    {
        private readonly GameStopDbContext _context;
        private readonly AzureStorageService _storageService;

        public OrdersController(GameStopDbContext context, AzureStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            var username = HttpContext.Session.GetString("Username");

            if (string.IsNullOrWhiteSpace(username))
            {
                return RedirectToAction("Login", "Auth");
            }

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Game)
                .Where(o => o.Username == username)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

        [HttpPost]
        public async Task<IActionResult> Buy(int gameId, int quantity = 1)
        {
            var username = HttpContext.Session.GetString("Username");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (string.IsNullOrWhiteSpace(username))
            {
                return RedirectToAction("Login", "Auth");
            }

            var game = await _context.Games
                .Include(g => g.Inventory)
                .FirstOrDefaultAsync(g => g.GameId == gameId);

            if (game == null)
            {
                return NotFound();
            }

            if (game.Inventory == null || game.Inventory.StockQuantity < quantity)
            {
                TempData["Message"] = "Not enough stock available.";
                return RedirectToAction("Details", "Games", new { id = gameId });
            }

            var order = new Order
            {
                UserId = userId,
                Username = username,
                OrderStatus = "Queued",
                CreatedAt = DateTime.UtcNow
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            var orderItem = new OrderItem
            {
                OrderId = order.OrderId,
                GameId = game.GameId,
                Quantity = quantity,
                UnitPrice = game.Price
            };

            _context.OrderItems.Add(orderItem);
            await _context.SaveChangesAsync();

            var queueMessage = new OrderQueueMessage
            {
                OrderId = order.OrderId,
                GameId = game.GameId,
                Username = username,
                Quantity = quantity,
                SubmittedAt = DateTimeOffset.UtcNow
            };

            await _storageService.SendOrderMessageAsync(queueMessage);

            await _storageService.WriteAuditLogAsync(
                "OrderQueued",
                $"Order {order.OrderId} queued for {username}. Game: {game.Title}, Quantity: {quantity}");

            TempData["Message"] = "Order placed and queued successfully.";
            return RedirectToAction(nameof(MyOrders));
        }
    }
}