using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GameStop.ViewModels
{
    public class AddGameViewModel
    {
        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Genre { get; set; } = string.Empty;

        [Required]
        public string Platform { get; set; } = string.Empty;

        [Required]
        public decimal Price { get; set; }

        [Required]
        public int StockQuantity { get; set; }

        public int ReorderLevel { get; set; } = 5;

        public IFormFile? CoverImage { get; set; }
    }
}