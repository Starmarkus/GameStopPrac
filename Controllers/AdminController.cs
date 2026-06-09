using GameStop.Data;
using GameStop.Models;
using GameStop.Services;
using GameStop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GameStop.Controllers
{
    public class AdminController : Controller
    {
        private readonly GameStopDbContext _context;
        private readonly AzureStorageService _storageService;

        public AdminController(GameStopDbContext context, AzureStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("RoleName") == "Admin";
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Auth");
            }

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Game)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

        [HttpGet]
        public IActionResult CreateGame()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Auth");
            }

            return View(new AddGameViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> CreateGame(AddGameViewModel model)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Auth");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string? imageUrl = null;

            if (model.CoverImage != null && model.CoverImage.Length > 0)
            {
                imageUrl = await _storageService.UploadGameCoverAsync(model.CoverImage);
            }

            var game = new Game
            {
                Title = model.Title,
                Genre = model.Genre,
                Platform = model.Platform,
                Price = model.Price,
                CoverImageUrl = imageUrl,
                CreatedAt = DateTime.UtcNow
            };

            _context.Games.Add(game);
            await _context.SaveChangesAsync();

            var inventory = new Inventory
            {
                GameId = game.GameId,
                StockQuantity = model.StockQuantity,
                ReorderLevel = model.ReorderLevel,
                LastUpdated = DateTime.UtcNow
            };

            _context.Inventory.Add(inventory);
            await _context.SaveChangesAsync();

            await _storageService.UpsertInventoryCategoryAsync(
                game,
                inventory.StockQuantity,
                inventory.ReorderLevel);

            await _storageService.WriteAuditLogAsync(
                "GameCreated",
                $"Admin created game '{game.Title}' with stock {model.StockQuantity}. Image URL: {imageUrl}");

            return RedirectToAction("Details", "Games", new { id = game.GameId });
        }

        [HttpGet]
        public async Task<IActionResult> AuditLogs()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Auth");
            }

            var logs = await _storageService.GetAuditLogsAsync();
            return View(logs);
        }

        [HttpPost]
        public async Task<IActionResult> ProcessQueue()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Auth");
            }

            var messages = await _storageService.ReceiveOrderMessagesAsync();
            var processedCount = 0;

            foreach (var message in messages)
            {
                var orderMessage = JsonSerializer.Deserialize<OrderQueueMessage>(message.MessageText);

                if (orderMessage == null)
                {
                    continue;
                }

                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.OrderId == orderMessage.OrderId);

                var inventory = await _context.Inventory
                    .FirstOrDefaultAsync(i => i.GameId == orderMessage.GameId);

                if (order != null && inventory != null)
                {
                    if (inventory.StockQuantity >= orderMessage.Quantity)
                    {
                        inventory.StockQuantity -= orderMessage.Quantity;
                        inventory.LastUpdated = DateTime.UtcNow;
                        order.OrderStatus = "Processed";
                    }
                    else
                    {
                        order.OrderStatus = "OutOfStock";
                    }

                    await _context.SaveChangesAsync();

                    var processedGame = await _context.Games.FindAsync(orderMessage.GameId);

                    if (processedGame != null)
                    {
                        await _storageService.UpsertInventoryCategoryAsync(
                            processedGame,
                            inventory.StockQuantity,
                            inventory.ReorderLevel);
                    }

                    await _storageService.WriteAuditLogAsync(
                        "OrderProcessed",
                        $"Order {orderMessage.OrderId} processed from queue. GameId: {orderMessage.GameId}, Quantity: {orderMessage.Quantity}");

                    await _storageService.DeleteOrderMessageAsync(message.MessageId, message.PopReceipt);

                    processedCount++;
                }
            }

            TempData["Message"] = $"{processedCount} queue message(s) processed.";
            return RedirectToAction("Index");
        }
    }
}