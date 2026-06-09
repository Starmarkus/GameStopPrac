using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using GameStop.Models;
using GameStop.ViewModels;
using System.Text.Json;

namespace GameStop.Services
{
    public class AzureStorageService
    {
        private readonly IConfiguration _configuration;

        public AzureStorageService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetStorageConnectionString()
        {
            var connectionString =
                _configuration["AzureStorage:ConnectionString"]
                ?? Environment.GetEnvironmentVariable("AzureStorageConnectionString");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Azure Storage connection string is missing. Add it to appsettings.json, User Secrets, or Azure App Service App Settings as AzureStorageConnectionString.");
            }

            return connectionString;
        }

        private QueueClient GetQueueClient()
        {
            var connectionString = GetStorageConnectionString();

            var queueName = _configuration["AzureStorage:QueueName"]
                ?? Environment.GetEnvironmentVariable("QueueName")
                ?? "ordersqueue";

            return new QueueClient(
                connectionString,
                queueName,
                new QueueClientOptions
                {
                    MessageEncoding = QueueMessageEncoding.Base64
                });
        }

        public async Task<string> UploadGameCoverAsync(IFormFile file)
        {
            var connectionString = GetStorageConnectionString();

            var containerName = _configuration["AzureStorage:BlobContainerName"]
                ?? Environment.GetEnvironmentVariable("BlobContainerName")
                ?? "gamecovers";

            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

            await containerClient.CreateIfNotExistsAsync();

            var fileExtension = Path.GetExtension(file.FileName);
            var blobName = $"{Guid.NewGuid()}{fileExtension}";

            var blobClient = containerClient.GetBlobClient(blobName);

            using var stream = file.OpenReadStream();

            await blobClient.UploadAsync(
                stream,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = file.ContentType
                    }
                });

            return blobClient.Uri.ToString();
        }

        public async Task WriteAuditLogAsync(string action, string details)
        {
            var connectionString = GetStorageConnectionString();

            var tableName = _configuration["AzureStorage:AuditTableName"]
                ?? Environment.GetEnvironmentVariable("AuditTableName")
                ?? "AuditLogs";

            var tableClient = new TableClient(connectionString, tableName);
            await tableClient.CreateIfNotExistsAsync();

            var entity = new TableEntity("GameStopAudit", Guid.NewGuid().ToString())
            {
                { "Action", action },
                { "Details", details },
                { "CreatedAt", DateTimeOffset.UtcNow }
            };

            await tableClient.AddEntityAsync(entity);
        }

        public async Task<List<AuditLogViewModel>> GetAuditLogsAsync()
        {
            var connectionString = GetStorageConnectionString();

            var tableName = _configuration["AzureStorage:AuditTableName"]
                ?? Environment.GetEnvironmentVariable("AuditTableName")
                ?? "AuditLogs";

            var tableClient = new TableClient(connectionString, tableName);
            await tableClient.CreateIfNotExistsAsync();

            var logs = new List<AuditLogViewModel>();

            await foreach (var entity in tableClient.QueryAsync<TableEntity>())
            {
                logs.Add(new AuditLogViewModel
                {
                    PartitionKey = entity.PartitionKey,
                    RowKey = entity.RowKey,
                    Action = entity.ContainsKey("Action") ? entity["Action"]?.ToString() ?? "" : "",
                    Details = entity.ContainsKey("Details") ? entity["Details"]?.ToString() ?? "" : "",
                    CreatedAt = entity.ContainsKey("CreatedAt") && entity["CreatedAt"] is DateTimeOffset createdAt
                        ? createdAt
                        : null
                });
            }

            return logs
                .OrderByDescending(l => l.CreatedAt)
                .Take(50)
                .ToList();
        }

        public async Task UpsertInventoryCategoryAsync(Game game, int stockQuantity, int reorderLevel)
        {
            var connectionString = GetStorageConnectionString();

            var tableName = _configuration["AzureStorage:InventoryCategoryTableName"]
                ?? Environment.GetEnvironmentVariable("InventoryCategoryTableName")
                ?? "InventoryCategories";

            var tableClient = new TableClient(connectionString, tableName);
            await tableClient.CreateIfNotExistsAsync();

            var stockStatus = stockQuantity <= reorderLevel ? "LowStock" : "Available";

            var entity = new TableEntity("InventoryCategory", game.GameId.ToString())
            {
                { "GameId", game.GameId },
                { "Title", game.Title },
                { "Genre", game.Genre },
                { "Platform", game.Platform },
                { "StockQuantity", stockQuantity },
                { "ReorderLevel", reorderLevel },
                { "StockStatus", stockStatus },
                { "UpdatedAt", DateTimeOffset.UtcNow }
            };

            await tableClient.UpsertEntityAsync(entity);
        }

        public async Task SendOrderMessageAsync(OrderQueueMessage orderMessage)
        {
            var queueClient = GetQueueClient();
            await queueClient.CreateIfNotExistsAsync();

            var json = JsonSerializer.Serialize(orderMessage);
            await queueClient.SendMessageAsync(json);
        }

        public async Task<QueueMessage[]> ReceiveOrderMessagesAsync(int maxMessages = 10)
        {
            var queueClient = GetQueueClient();
            await queueClient.CreateIfNotExistsAsync();

            var response = await queueClient.ReceiveMessagesAsync(
                maxMessages: maxMessages,
                visibilityTimeout: TimeSpan.FromSeconds(30));

            return response.Value;
        }

        public async Task DeleteOrderMessageAsync(string messageId, string popReceipt)
        {
            var queueClient = GetQueueClient();
            await queueClient.DeleteMessageAsync(messageId, popReceipt);
        }
    }
}