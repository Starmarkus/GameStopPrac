using GameStop.Data;
using GameStop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameStop.Controllers
{
    [Route("api/inventory")]
    [ApiController]
    public class InventoryApiController : ControllerBase
    {
        private readonly GameStopDbContext _context;
        private readonly AzureStorageService _storageService;

        public InventoryApiController(GameStopDbContext context, AzureStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        [HttpGet("stock/{gameId}")]
        public async Task<IActionResult> GetStock(int gameId)
        {
            var game = await _context.Games
                .Include(g => g.Inventory)
                .FirstOrDefaultAsync(g => g.GameId == gameId);

            if (game == null)
            {
                return NotFound(new
                {
                    message = "Game not found"
                });
            }

            await _storageService.WriteAuditLogAsync(
                "GameStockViewed",
                $"Real-time stock requested for {game.Title}");

            return Ok(new
            {
                gameId = game.GameId,
                title = game.Title,
                platform = game.Platform,
                genre = game.Genre,
                price = game.Price,
                stockQuantity = game.Inventory?.StockQuantity ?? 0,
                reorderLevel = game.Inventory?.ReorderLevel ?? 0,
                stockStatus = (game.Inventory?.StockQuantity ?? 0) <= (game.Inventory?.ReorderLevel ?? 0)
                    ? "LowStock"
                    : "Available",
                checkedAt = DateTimeOffset.UtcNow
            });
        }
    }
}