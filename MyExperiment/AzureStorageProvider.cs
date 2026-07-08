using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Queues.Models;
using Azure.Storage.Queues;
using Microsoft.Extensions.Configuration;
using MyCloudProject.Common;
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MyExperiment
{
    /// <summary>
    /// Azure Storage implementation for handling blob, queue, and table operations.
    /// </summary>
    public class AzureStorageProvider : IStorageProvider
    {
        #region Fields

        private readonly MyConfig _config;
        private BlobServiceClient _blobServiceClient;
        private QueueServiceClient _queueServiceClient;
        private TableServiceClient _tableServiceClient;
        private BlobContainerClient _containerClient;

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes Azure storage provider with configuration.
        /// </summary>
        /// <param name="configSection">Configuration section containing Azure storage settings</param>
        public AzureStorageProvider(IConfigurationSection configSection)
        {
            _config = new MyConfig();
            configSection.Bind(_config);
            InitializeClients();
        }

        #endregion

        #region Private Methods

        private void InitializeClients()
        {
            _blobServiceClient = new BlobServiceClient(_config.StorageConnectionString);
            _queueServiceClient = new QueueServiceClient(_config.StorageConnectionString);
            _tableServiceClient = new TableServiceClient(_config.StorageConnectionString);
            _containerClient = new BlobContainerClient(_config.StorageConnectionString, _config.TrainingContainer);
        }

        private string ExtractJsonProperty(string jsonText, string propertyName)
        {
            try
            {
                using var doc = JsonDocument.Parse(jsonText);
                if (doc.RootElement.TryGetProperty(propertyName, out var property))
                {
                    return property.GetString();
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private string GetMessageText(QueueMessage message)
        {
            try
            {
                byte[] messageBytes = Convert.FromBase64String(message.Body.ToString());
                return Encoding.UTF8.GetString(messageBytes);
            }
            catch (FormatException)
            {
                Console.WriteLine("DEBUG: Base64 decoding failed, using message body directly");
                return message.Body.ToString();
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Commits an experiment request by deleting the corresponding queue message.
        /// </summary>
        /// <param name="request">The experiment request to commit</param>
        public async Task CommitRequestAsync(IExerimentRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            try
            {
                var queueClient = _queueServiceClient.GetQueueClient(_config.Queue);
                await queueClient.DeleteMessageAsync(request.MessageId, request.MessageReceipt);
                Console.WriteLine($"DEBUG: Message {request.MessageId} deleted successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: Failed to delete message {request.MessageId}: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Downloads blob content as text.
        /// </summary>
        /// <param name="blobName">Name of the blob to download</param>
        /// <returns>Blob content as string</returns>
        public async Task<string> DownloadTextAsync(string blobName)
        {
            var blobClient = _containerClient.GetBlobClient(blobName);
            var response = await blobClient.DownloadAsync();
            using var reader = new StreamReader(response.Value.Content);
            return await reader.ReadToEndAsync();
        }

        /// <summary>
        /// Downloads blob content as a byte array.
        /// </summary>
        /// <param name="blobName">Name of the blob to download</param>
        /// <returns>Blob content as a byte array</returns>
        public async Task<byte[]> DownloadBytesAsync(string blobName)
        {
            var blobClient = _containerClient.GetBlobClient(blobName);
            var response = await blobClient.DownloadAsync();
            using var ms = new MemoryStream();
            await response.Value.Content.CopyToAsync(ms);
            return ms.ToArray();
        }

        /// <summary>
        /// Downloads input file from blob storage, handling different file types.
        /// </summary>
        /// <param name="fileName">Name of the input file to download</param>
        /// <returns>File content as a string or temporary file path for binary files</returns>
        public async Task<string> DownloadInputAsync(string fileName)
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(_config.TrainingContainer);
                var blobClient = containerClient.GetBlobClient(fileName);
                string extension = Path.GetExtension(fileName).ToLowerInvariant();

                if (!await blobClient.ExistsAsync())
                    throw new FileNotFoundException(
                        $"File '{fileName}' not found in container '{_config.TrainingContainer}'.");

                if (extension == ".pdf" || extension == ".docx")
                {
                    byte[] bytes = await DownloadBytesAsync(fileName);
                    string tempPath = Path.GetTempFileName();
                    await File.WriteAllBytesAsync(tempPath, bytes);
                    return tempPath;
                }
                else
                {
                    return await DownloadTextAsync(fileName);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error downloading file '{fileName}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Receives experiment request from the queue.
        /// </summary>
        /// <param name="token">Cancellation token</param>
        /// <returns>Experiment request or null if no messages available</returns>
        public IExerimentRequest ReceiveExperimentRequestAsync(CancellationToken token)
        {
            try
            {
                var queueClient = _queueServiceClient.GetQueueClient(_config.Queue);
                queueClient.CreateIfNotExistsAsync(cancellationToken: token).GetAwaiter().GetResult();
                QueueMessage[] messages = queueClient.ReceiveMessagesAsync(
                    maxMessages: 1,
                    visibilityTimeout: TimeSpan.FromMinutes(5),
                    cancellationToken: token).GetAwaiter().GetResult();

                if (messages.Length == 0)
                {
                    return null;
                }

                var message = messages[0];
                string messageText = GetMessageText(message);

                Console.WriteLine($"DEBUG: Raw message text: {messageText}");

                var request = new ExerimentRequestMessage
                {
                    InputFile = ExtractJsonProperty(messageText, "InputFile"),
                    ProcessingMode = ExtractJsonProperty(messageText, "ProcessingMode"),
                    ExperimentId = ExtractJsonProperty(messageText, "RequestId"),
                    Name = ExtractJsonProperty(messageText, "ExperimentType") ?? "SemanticAnalysis",
                    Description = "Semantic Analysis Experiment",
                    MessageId = message.MessageId,
                    MessageReceipt = message.PopReceipt
                };

                Console.WriteLine($"DEBUG: Created request with MessageId: {request.MessageId}");
                return request;
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"JSON Error: {ex.Message}");
                throw new InvalidOperationException($"Failed to parse queue message as JSON: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"General Error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Uploads experiment results to table storage.
        /// </summary>
        /// <param name="experimentName">Name of the experiment</param>
        /// <param name="result">Experiment result to upload</param>
        public async Task UploadResultAsync(string experimentName, IExperimentResult result)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result));

            var tableClient = _tableServiceClient.GetTableClient(_config.ResultTable);
            await tableClient.CreateIfNotExistsAsync();

            if (result is ExperimentResult experimentResult)
            {
                experimentResult.PartitionKey = _config.GroupId;
                experimentResult.RowKey = Guid.NewGuid().ToString();

                await tableClient.UpsertEntityAsync(experimentResult);
                Console.WriteLine(
                    $"DEBUG: Table record created - RowKey: {experimentResult.RowKey}, Duration: {experimentResult.DurationSec}s, ExperimentId: {experimentResult.ExperimentId}");
            }
            else
            {
                throw new InvalidOperationException("Result is not of type ExperimentResult.");
            }
        }

        #endregion
    }
}