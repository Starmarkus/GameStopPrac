namespace GameStop.Models
{
    public class Inventory
    {
        public int InventoryId { get; set; }
        public int GameId { get; set; }
        public int StockQuantity { get; set; }
        public int ReorderLevel { get; set; }
        public DateTime LastUpdated { get; set; }

        public Game? Game { get; set; }
    }
}