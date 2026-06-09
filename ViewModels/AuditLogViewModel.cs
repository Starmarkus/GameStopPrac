namespace GameStop.ViewModels
{
    public class AuditLogViewModel
    {
        public string PartitionKey { get; set; } = string.Empty;
        public string RowKey { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public DateTimeOffset? CreatedAt { get; set; }
    }
}