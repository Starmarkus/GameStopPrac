using GameStop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameStop.Controllers
{
    public class GamesController : Controller
    {
        private readonly GameStopDbContext _context;

        public GamesController(GameStopDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var games = await _context.Games
                .Include(g => g.Inventory)
                .OrderBy(g => g.Title)
                .ToListAsync();

            return View(games);
        }

        public async Task<IActionResult> Details(int id)
        {
            var game = await _context.Games
                .Include(g => g.Inventory)
                .FirstOrDefaultAsync(g => g.GameId == id);

            if (game == null)
            {
                return NotFound();
            }

            return View(game);
        }
    }
}