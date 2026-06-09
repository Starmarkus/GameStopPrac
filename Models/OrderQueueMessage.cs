namespace GameStop.Models
{
    public class OrderQueueMessage
    {
        public int OrderId { get; set; }
        public int GameId { get; set; }
        public string Username { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateTimeOffset SubmittedAt { get; set; }
    }
}