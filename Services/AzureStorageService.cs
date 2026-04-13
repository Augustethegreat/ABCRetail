using Azure;
using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Azure.Storage.Files.Shares;
using ABCRetail.Models;

namespace ABCRetail.Services
{
    public class AzureStorageService
    {
        private readonly string _connectionString;

        private const string CustomerTable = "CustomerProfiles";
        private const string ProductTable = "ProductInfo";
        private const string BlobContainer = "productimages";
        private const string OrderQueue = "orderprocessing";
        private const string FileShareName = "logfiles";
        private const string LogDirectory = "logs";

        public AzureStorageService(IConfiguration config)
        {
            _connectionString = config["AzureStorage:ConnectionString"]!;
        }

        // TABLE STORAGE
        public async Task AddCustomerAsync(CustomerProfile customer)
        {
            var client = new TableClient(_connectionString, CustomerTable);
            await client.CreateIfNotExistsAsync();
            customer.PartitionKey = "Customer";
            customer.RowKey = Guid.NewGuid().ToString();
            await client.AddEntityAsync(customer);
        }

        public async Task<List<CustomerProfile>> GetCustomersAsync()
        {
            var client = new TableClient(_connectionString, CustomerTable);
            await client.CreateIfNotExistsAsync();
            var results = new List<CustomerProfile>();
            await foreach (var entity in client.QueryAsync<CustomerProfile>())
                results.Add(entity);
            return results;
        }

        public async Task AddProductAsync(ProductInfo product)
        {
            var client = new TableClient(_connectionString, ProductTable);
            await client.CreateIfNotExistsAsync();
            product.PartitionKey = "Product";
            product.RowKey = Guid.NewGuid().ToString();
            await client.AddEntityAsync(product);
        }

        public async Task<List<ProductInfo>> GetProductsAsync()
        {
            var client = new TableClient(_connectionString, ProductTable);
            await client.CreateIfNotExistsAsync();
            var results = new List<ProductInfo>();
            await foreach (var entity in client.QueryAsync<ProductInfo>())
                results.Add(entity);
            return results;
        }

        // BLOB STORAGE
        public async Task<string> UploadImageAsync(IFormFile file)
        {
            var containerClient = new BlobContainerClient(_connectionString, BlobContainer);
            await containerClient.CreateIfNotExistsAsync(Azure.Storage.Blobs.Models.PublicAccessType.None);

            var blobName = $"{Guid.NewGuid()}_{file.FileName}";
            var blobClient = containerClient.GetBlobClient(blobName);

            using var stream = file.OpenReadStream();
            await blobClient.UploadAsync(stream, overwrite: true);

            // Generate SAS URI valid for 2 hours
            var sasUri = blobClient.GenerateSasUri(Azure.Storage.Sas.BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddHours(2));
            return sasUri.ToString();
        }

        public async Task<List<BlobItem>> GetImagesAsync()
        {
            var containerClient = new BlobContainerClient(_connectionString, BlobContainer);
            await containerClient.CreateIfNotExistsAsync(Azure.Storage.Blobs.Models.PublicAccessType.None);

            var items = new List<BlobItem>();
            await foreach (var blob in containerClient.GetBlobsAsync())
            {
                var blobClient = containerClient.GetBlobClient(blob.Name);
                // Generate SAS URI valid for 2 hours
                var sasUri = blobClient.GenerateSasUri(Azure.Storage.Sas.BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddHours(2));
                items.Add(new BlobItem { Name = blob.Name, Uri = sasUri.ToString() });
            }
            return items;
        }

        public async Task DeleteBlobAsync(string blobName)
        {
            var containerClient = new BlobContainerClient(_connectionString, BlobContainer);
            await containerClient.DeleteBlobIfExistsAsync(blobName);
        }

        // QUEUE STORAGE
        public async Task SendOrderMessageAsync(string message)
        {
            var queueClient = new QueueClient(_connectionString, OrderQueue);
            await queueClient.CreateIfNotExistsAsync();
            await queueClient.SendMessageAsync(message);
        }

        public async Task<List<string>> PeekOrderMessagesAsync()
        {
            var queueClient = new QueueClient(_connectionString, OrderQueue);
            await queueClient.CreateIfNotExistsAsync();
            var messages = new List<string>();
            var peeked = await queueClient.PeekMessagesAsync(maxMessages: 20);
            foreach (var msg in peeked.Value)
                messages.Add(msg.MessageText);
            return messages;
        }

        public async Task<int> GetQueueLengthAsync()
        {
            var queueClient = new QueueClient(_connectionString, OrderQueue);
            await queueClient.CreateIfNotExistsAsync();
            var props = await queueClient.GetPropertiesAsync();
            return props.Value.ApproximateMessagesCount;
        }

        // AZURE FILES
        public async Task WriteLogAsync(string logMessage)
        {
            var shareClient = new ShareClient(_connectionString, FileShareName);
            await shareClient.CreateIfNotExistsAsync();

            var dirClient = shareClient.GetDirectoryClient(LogDirectory);
            await dirClient.CreateIfNotExistsAsync();

            var fileName = $"log_{DateTime.UtcNow:yyyyMMdd}.txt";
            var fileClient = dirClient.GetFileClient(fileName);

            string existingContent = "";
            if (await fileClient.ExistsAsync())
            {
                using var downloadStream = await fileClient.OpenReadAsync();
                using var reader = new StreamReader(downloadStream);
                existingContent = await reader.ReadToEndAsync();
            }

            string newContent = existingContent + $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] {logMessage}\n";
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(newContent);

            // Must create the file with exact size first, then upload
            await fileClient.CreateAsync(bytes.Length);
            using var ms = new MemoryStream(bytes);
            await fileClient.UploadRangeAsync(
                new Azure.HttpRange(0, bytes.Length),
                ms
            );
        }

        public async Task<List<LogFileEntry>> GetLogFilesAsync()
        {
            var shareClient = new ShareClient(_connectionString, FileShareName);
            await shareClient.CreateIfNotExistsAsync();

            var dirClient = shareClient.GetDirectoryClient(LogDirectory);
            await dirClient.CreateIfNotExistsAsync();

            var logs = new List<LogFileEntry>();
            await foreach (var item in dirClient.GetFilesAndDirectoriesAsync())
            {
                if (!item.IsDirectory)
                {
                    var fileClient = dirClient.GetFileClient(item.Name);
                    using var stream = await fileClient.OpenReadAsync();
                    using var reader = new StreamReader(stream);
                    var content = await reader.ReadToEndAsync();
                    logs.Add(new LogFileEntry { FileName = item.Name, Content = content });
                }
            }
            return logs;
        }

        public async Task<(byte[] content, string fileName)> DownloadLogAsync(string fileName)
        {
            var shareClient = new ShareClient(_connectionString, FileShareName);
            var dirClient = shareClient.GetDirectoryClient(LogDirectory);
            var fileClient = dirClient.GetFileClient(fileName);

            using var stream = await fileClient.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            return (ms.ToArray(), fileName);
        }
    }
}