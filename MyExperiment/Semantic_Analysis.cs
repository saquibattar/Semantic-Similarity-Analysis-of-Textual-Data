using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Microsoft.Extensions.Logging;
using MyCloudProject.Common;
using MyExperiment.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyExperiment
{
    /// <summary>
    /// Memory-optimized Semantic Analysis Service for handling very large files (200-300MB+)
    /// with minimal memory footprint and efficient processing
    /// </summary>
    public class SemanticAnalysisService
    {
        #region Fields

        private readonly MyConfig _config;
        private readonly IStorageProvider _storageProvider;
        private readonly ILogger _logger;
        private readonly ILoggerFactory _loggerFactory;
        private readonly string _processingMode;

        #endregion

        #region Constructor

        public SemanticAnalysisService(MyConfig config, IStorageProvider storageProvider, ILoggerFactory loggerFactory,
            string processingMode = "WordByWord")
        {
            _config = config;
            _storageProvider = storageProvider;
            _logger = loggerFactory.CreateLogger<SemanticAnalysisService>();
            _loggerFactory = loggerFactory;
            _processingMode = processingMode ?? "WordByWord";

            if (string.IsNullOrEmpty(_config.OpenAiApiKey))
                throw new Exception("OpenAI API key is not configured.");
        }

        #endregion

        #region Public Methods

        public async Task<string> RunSemanticAnalysisAsync()
        {
            try
            {
                _logger.LogInformation("Execution started at {Time}", DateTime.Now.ToString("HH:mm:ss"));

                await CleanupExistingFilesAsync();

                _logger.LogInformation("DATA EXTRACTION - Started");
                await ExecuteDataExtractionStepAsync();
                _logger.LogInformation("DATA EXTRACTION - Completed");

                _logger.LogInformation("EMBEDDING GENERATION - Started at {Time}", DateTime.Now.ToString("HH:mm:ss"));
                await ExecuteEmbeddingGenerationStepAsync();
                _logger.LogInformation("EMBEDDING GENERATION - Completed ");

                _logger.LogInformation("COSINE SIMILARITY - Started at {Time}", DateTime.Now.ToString("HH:mm:ss"));
                await ExecuteCosineSimilarityStepAsync();
                _logger.LogInformation("COSINE SIMILARITY - Completed ");

                _logger.LogInformation("GRAPH GENERATION - Started");
                await GenerateAndDisplayGraphAsync();
                _logger.LogInformation("GRAPH GENERATION - Completed");

                _logger.LogInformation("=== ML 24/25-09 Semantic Similarity Analysis of Textual Data ===");
                _logger.LogInformation("Execution finished at {Time}", DateTime.Now.ToString("HH:mm:ss"));
                return "cosinesimilarity_calculation.csv";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Semantic analysis failed");
                throw;
            }
        }

        #endregion

        #region File Cleanup

        private async Task CleanupExistingFilesAsync()
        {
            try
            {
                var blobServiceClient = new BlobServiceClient(_config.StorageConnectionString);
                var containerClient = blobServiceClient.GetBlobContainerClient(_config.TrainingContainer);

                string jsonPrefix = _config.JsonPrefix ?? "output_json/";
                string embeddingPrefix = _config.EmbeddingPrefix ?? "embedding_output/";

                await CleanupFolderAsync(containerClient, jsonPrefix, "output_json");
                await CleanupFolderAsync(containerClient, embeddingPrefix, "embedding_output");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Warning: Some files could not be cleaned up, continuing...");
            }
        }

        private async Task CleanupFolderAsync(BlobContainerClient containerClient, string prefix, string folderName)
        {
            try
            {
                var filesToDelete = new List<string>();

                await foreach (var blobItem in containerClient.GetBlobsAsync(prefix: prefix))
                {
                    if (!Path.GetFileName(blobItem.Name).Equals("Not_to_be_deleted.keep", StringComparison.OrdinalIgnoreCase))
                    {
                        filesToDelete.Add(blobItem.Name);
                    }
                }

                foreach (var blobName in filesToDelete)
                {
                    try
                    {
                        var blobClient = containerClient.GetBlobClient(blobName);
                        await blobClient.DeleteIfExistsAsync();
                    }
                    catch (Exception)
                    {
                        // Continue on individual file failures
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error during cleanup of {FolderName}", folderName);
                throw;
            }
        }

        #endregion

        #region Data Extraction

        private async Task ExecuteDataExtractionStepAsync()
        {
            var blobServiceClient = new BlobServiceClient(_config.StorageConnectionString);
            BlobContainerClient inputContainer = blobServiceClient.GetBlobContainerClient(_config.TrainingContainer);
            BlobContainerClient outputContainer = blobServiceClient.GetBlobContainerClient(_config.JsonContainer ?? _config.TrainingContainer);

            await inputContainer.CreateIfNotExistsAsync(PublicAccessType.None);
            await outputContainer.CreateIfNotExistsAsync(PublicAccessType.None);

            var supportedExtensions = (_config.SupportedFileExtensions ?? new List<string>
            { ".txt", ".csv", ".json", ".md", ".xml", ".html", ".pdf", ".docx", ".xlsx" })
                .Select(x => x.Trim().ToLowerInvariant()).ToList();

            var inputBlobs = new List<BlobItem>();
            await foreach (BlobItem blobItem in inputContainer.GetBlobsAsync(prefix: _config.InputPrefix ?? "input_rawfiles/"))
            {
                string extension = Path.GetExtension(blobItem.Name).ToLowerInvariant();
                if (supportedExtensions.Contains(extension))
                    inputBlobs.Add(blobItem);
            }

            if (inputBlobs.Count != 2)
                throw new Exception($"Expected exactly two files, found {inputBlobs.Count}.");

            string tempDirectory = Path.Combine(Path.GetTempPath(), "SemanticAnalysis", Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDirectory);

            try
            {
                var downloadedFiles = new List<(string blobName, string localPath)>();

                foreach (var blob in inputBlobs)
                {
                    _logger.LogInformation("Processing file: {FileName} ({SizeMB:F1} MB)",
                        Path.GetFileName(blob.Name), (blob.Properties.ContentLength ?? 0) / 1024.0 / 1024.0);

                    string extension = Path.GetExtension(blob.Name).ToLowerInvariant();
                    string safeFileName = Path.GetFileName(blob.Name);
                    string localPath = Path.Combine(tempDirectory, safeFileName);

                    if (extension == ".pdf" || extension == ".docx" || extension == ".xlsx")
                    {
                        byte[] bytes = await ((AzureStorageProvider)_storageProvider).DownloadBytesAsync(blob.Name);
                        await File.WriteAllBytesAsync(localPath, bytes);
                    }
                    else
                    {
                        string text = await ((AzureStorageProvider)_storageProvider).DownloadTextAsync(blob.Name);
                        await File.WriteAllTextAsync(localPath, text);
                    }
                    downloadedFiles.Add((blob.Name, localPath));
                }

                IDataExtraction processor = new DataExtraction();

                foreach (var (blobName, localPath) in downloadedFiles)
                {
                    string fileName = Path.GetFileNameWithoutExtension(blobName);
                    _logger.LogInformation("Extracting data from: {FileName}", fileName);

                    List<string> extracted = await Task.Run(() => processor.ExtractDataFromFile(localPath));
                    List<string> cleaned = await Task.Run(() => processor.CleanData(extracted));

                    string jsonContent = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        type = fileName.ToLowerInvariant().Contains("extract") ? "extracted" : "reference",
                        data = cleaned
                    }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });

                    string blobName2 = $"{_config.JsonPrefix ?? "output_json/"}{fileName}.json";
                    await UploadTextToBlobAsync(outputContainer, blobName2, jsonContent);

                    _logger.LogInformation("Extracted and saved: {FileName}.json ({DataCount} items)",
                        fileName, cleaned.Count);

                    extracted.Clear();
                    cleaned.Clear();
                    jsonContent = null;
                    GC.Collect(1, GCCollectionMode.Forced);
                }
            }
            finally
            {
                if (Directory.Exists(tempDirectory))
                    Directory.Delete(tempDirectory, true);
            }
        }

        #endregion

        #region Embedding Generation

        private async Task ExecuteEmbeddingGenerationStepAsync()
        {
            string apiKey = _config.OpenAiApiKey;
            var blobServiceClient = new BlobServiceClient(_config.StorageConnectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(_config.TrainingContainer);

            await containerClient.CreateIfNotExistsAsync();

            string inputPrefix = _config.JsonPrefix ?? "output_json/";
            string outputPrefix = _config.EmbeddingPrefix ?? "embedding_output/";

            string tempDirectory = Path.Combine(Path.GetTempPath(), "EmbeddingTemp", Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDirectory);

            IEmbeddingProcessor processor = new EmbeddingProcessor(_loggerFactory.CreateLogger<EmbeddingProcessor>());

            try
            {
                await foreach (var blobItem in containerClient.GetBlobsAsync(prefix: inputPrefix))
                {
                    if (!blobItem.Name.EndsWith(".json")) continue;

                    string fileName = Path.GetFileNameWithoutExtension(blobItem.Name);
                    _logger.LogInformation("Processing embeddings for: {FileName} ({SizeMB:F1} MB)",
                        fileName, (blobItem.Properties.ContentLength ?? 0) / 1024.0 / 1024.0);

                    string localJsonPath = Path.Combine(tempDirectory, fileName + ".json");
                    string localCsvPath = Path.Combine(tempDirectory, fileName + "_embedding.csv");

                    var blobClient = containerClient.GetBlobClient(blobItem.Name);
                    await blobClient.DownloadToAsync(localJsonPath);

                    await processor.ProcessJsonFileAsync(localJsonPath, localCsvPath, apiKey, 10, _processingMode);

                    await ValidateEmbeddingOutputAsync(localCsvPath, fileName);

                    var outputBlobClient = containerClient.GetBlobClient($"{outputPrefix}{fileName}_embedding.csv");

                    await using (FileStream csvStream = File.OpenRead(localCsvPath))
                    {
                        await outputBlobClient.UploadAsync(csvStream, overwrite: true);
                    }

                    _logger.LogInformation("Embedding completed for: {FileName}", fileName);

                    await Task.Delay(100);

                    await DeleteFileWithRetryAsync(localJsonPath);
                    await DeleteFileWithRetryAsync(localCsvPath);

                    GC.Collect(1, GCCollectionMode.Forced);
                }
            }
            finally
            {
                if (Directory.Exists(tempDirectory))
                    Directory.Delete(tempDirectory, true);
            }
        }

        private async Task ValidateEmbeddingOutputAsync(string csvPath, string fileName)
        {
            try
            {
                var lines = await File.ReadAllLinesAsync(csvPath);
                int vectorCount = lines.Where(line => !string.IsNullOrWhiteSpace(line)).Count();

                if (_processingMode.Equals("WholeDocument", StringComparison.OrdinalIgnoreCase))
                {
                    if (vectorCount > 1)
                    {
                        _logger.LogWarning("WholeDocument mode should produce 1 vector but got {VectorCount} for {FileName}",
                            vectorCount, fileName);
                    }
                }

                _logger.LogInformation("Generated {VectorCount} vectors for: {FileName}", vectorCount, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not validate embedding output for: {FileName}", fileName);
            }
        }

        #endregion

        #region Memory-Optimized Cosine Similarity Calculation

        private async Task ExecuteCosineSimilarityStepAsync()
        {
            var blobServiceClient = new BlobServiceClient(_config.StorageConnectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(_config.EmbeddingContainer ?? _config.TrainingContainer);

            var embeddingBlobs = new List<BlobItem>();
            await foreach (var blobItem in containerClient.GetBlobsAsync(prefix: _config.EmbeddingPrefix ?? "embedding_output/"))
            {
                if (blobItem.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                    embeddingBlobs.Add(blobItem);
            }

            var latestTwo = embeddingBlobs.OrderByDescending(b => b.Properties.LastModified).Take(2).ToList();

            if (latestTwo.Count < 2)
                throw new Exception($"Expected at least 2 embedding files, found {latestTwo.Count}.");

            string localTempDir = Path.Combine(Path.GetTempPath(), "CosineTemp", Guid.NewGuid().ToString());
            Directory.CreateDirectory(localTempDir);

            try
            {
                var localPaths = new List<string>();
                var fileNames = new List<string>();

                for (int i = 0; i < 2; i++)
                {
                    string blobName = latestTwo[i].Name;
                    string fileName = Path.GetFileNameWithoutExtension(blobName);
                    string localPath = Path.Combine(localTempDir, Path.GetFileName(blobName));

                    _logger.LogInformation("Downloading embedding file: {FileName} ({SizeMB:F1} MB)",
                        fileName, (latestTwo[i].Properties.ContentLength ?? 0) / 1024.0 / 1024.0);

                    var blobClient = containerClient.GetBlobClient(blobName);
                    await blobClient.DownloadToAsync(localPath);
                    localPaths.Add(localPath);
                    fileNames.Add(fileName);
                }

                ICosineSimilarity cosineSimilarity = new CosineSimilarity(_loggerFactory.CreateLogger<CosineSimilarity>());

                _logger.LogInformation("Loading vectors from: {File1}", fileNames[0]);
                var vectors1 = cosineSimilarity.ReadVectorsFromCsv(localPaths[0]);

                _logger.LogInformation("Loading vectors from: {File2}", fileNames[1]);
                var vectors2 = cosineSimilarity.ReadVectorsFromCsv(localPaths[1]);

                cosineSimilarity.ValidateVectors(vectors1);
                cosineSimilarity.ValidateVectors(vectors2);

                bool isFile1Document = vectors1.Count == 1;
                bool isFile2Document = vectors2.Count == 1;

                int totalComparisons = vectors1.Count * vectors2.Count;
                _logger.LogInformation("Calculating {TotalComparisons} similarity comparisons between {File1} and {File2}",
                    totalComparisons, fileNames[0], fileNames[1]);

                var resultContainer = blobServiceClient.GetBlobContainerClient(_config.ResultContainer);
                await resultContainer.CreateIfNotExistsAsync();

                string resultBlobName = _config.SimilarityOutputFileName ?? "cosinesimilarity_calculation.csv";
                var appendBlobClient = resultContainer.GetAppendBlobClient(resultBlobName);

                await appendBlobClient.DeleteIfExistsAsync();
                await appendBlobClient.CreateAsync();

                string header = "Text1/Document1,Text2/Document2,Cosine_Similarity\n";
                using (var headerStream = new MemoryStream(Encoding.UTF8.GetBytes(header)))
                {
                    await appendBlobClient.AppendBlockAsync(headerStream);
                }

                _logger.LogInformation("Starting chunked upload to Azure...");

                int processedComparisons = 0;
                int batchSize = 1000;
                var batchData = new List<string>();

                foreach (var kvp1 in vectors1)
                {
                    foreach (var kvp2 in vectors2)
                    {
                        string label1 = isFile1Document ? fileNames[0] : CleanLabel(kvp1.Value.text);
                        string label2 = isFile2Document ? fileNames[1] : CleanLabel(kvp2.Value.text);

                        double score = Math.Round(cosineSimilarity.CosineSimilarityCalculation(kvp1.Value.vector, kvp2.Value.vector), 10);
                        batchData.Add($"\"{label1}\",\"{label2}\",{score.ToString(CultureInfo.InvariantCulture)}");

                        processedComparisons++;

                        if (batchData.Count >= batchSize)
                        {
                            string batchContent = string.Join("\n", batchData) + "\n";
                            using (var batchStream = new MemoryStream(Encoding.UTF8.GetBytes(batchContent)))
                            {
                                await appendBlobClient.AppendBlockAsync(batchStream);
                            }

                            if (processedComparisons % 5000 == 0)
                            {
                                _logger.LogInformation("Uploaded: {Processed}/{Total} comparisons ({Percentage:F1}%)",
                                    processedComparisons, totalComparisons, (double)processedComparisons / totalComparisons * 100);
                            }

                            batchData.Clear();
                            GC.Collect(0, GCCollectionMode.Optimized);
                        }
                    }
                }

                if (batchData.Count > 0)
                {
                    string batchContent = string.Join("\n", batchData) + "\n";
                    using (var batchStream = new MemoryStream(Encoding.UTF8.GetBytes(batchContent)))
                    {
                        await appendBlobClient.AppendBlockAsync(batchStream);
                    }
                    batchData.Clear();
                }

                double docScore = cosineSimilarity.CalculateDocumentSimilarity(vectors1, vectors2);
                string finalLine = $"Overall Document Similarity --> {docScore.ToString(CultureInfo.InvariantCulture)}\n";
                using (var finalStream = new MemoryStream(Encoding.UTF8.GetBytes(finalLine)))
                {
                    await appendBlobClient.AppendBlockAsync(finalStream);
                }

                _logger.LogInformation("Similarity calculation completed for {File1} vs {File2}", fileNames[0], fileNames[1]);

                vectors1.Clear();
                vectors2.Clear();
                GC.Collect(2, GCCollectionMode.Forced);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in cosine similarity calculation");
                throw;
            }
            finally
            {
                try
                {
                    if (Directory.Exists(localTempDir))
                        Directory.Delete(localTempDir, true);
                }
                catch (Exception cleanupEx)
                {
                    _logger.LogWarning(cleanupEx, "Failed to clean up temporary directory: {TempDir}", localTempDir);
                }
            }
        }

        #endregion

        #region Dashboard Generation

        private async Task GenerateAndDisplayGraphAsync()
        {
            try
            {
                var blobServiceClient = new BlobServiceClient(_config.StorageConnectionString);
                var resultContainer = blobServiceClient.GetBlobContainerClient(_config.ResultContainer);

                string blobName = _config.SimilarityOutputFileName ?? "cosinesimilarity_calculation.csv";
                string localTempDir = Path.Combine(Path.GetTempPath(), "DashboardTemp", Guid.NewGuid().ToString());
                Directory.CreateDirectory(localTempDir);

                try
                {
                    string localCsvPath = Path.Combine(localTempDir, blobName);
                    string localHtmlPath = Path.Combine(localTempDir, "similarity_dashboard.html");

                    var csvBlobClient = resultContainer.GetBlobClient(blobName);

                    if (!await csvBlobClient.ExistsAsync())
                        throw new FileNotFoundException($"Results CSV blob '{blobName}' not found in container '{_config.ResultContainer}'");

                    var downloadTask = csvBlobClient.DownloadToAsync(localCsvPath);
                    var timeoutTask = Task.Delay(TimeSpan.FromMinutes(20));
                    var completedTask = await Task.WhenAny(downloadTask, timeoutTask);

                    if (completedTask == timeoutTask)
                        throw new TimeoutException("CSV download timed out after 5 minutes");

                    await downloadTask;

                    _logger.LogInformation("Generating dashboard HTML...");
                    SimilarityGraphGenerator.GenerateDashboardHtml(localCsvPath, localHtmlPath);

                    string dashboardBlobName = "Sematic_Analysis.html";
                    var htmlBlobClient = resultContainer.GetBlobClient(dashboardBlobName);

                    if (await htmlBlobClient.ExistsAsync())
                        await htmlBlobClient.DeleteAsync();

                    var headers = new BlobHttpHeaders
                    {
                        ContentType = "text/html",
                        CacheControl = "no-cache, no-store, must-revalidate"
                    };

                    await using (FileStream htmlStream = File.OpenRead(localHtmlPath))
                    {
                        var uploadTask = htmlBlobClient.UploadAsync(htmlStream, new BlobUploadOptions
                        {
                            HttpHeaders = headers
                        });

                        var uploadTimeoutTask = Task.Delay(TimeSpan.FromMinutes(5));
                        var uploadCompletedTask = await Task.WhenAny(uploadTask, uploadTimeoutTask);

                        if (uploadCompletedTask == uploadTimeoutTask)
                            throw new TimeoutException("Dashboard upload timed out after 5 minutes");

                        await uploadTask;
                    }

                    if (Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME") != null)
                    {
                        _logger.LogInformation("Dashboard saved as 'Sematic_Analysis.html'");
                    }
                    else
                    {
                        string htmlBlobSasUrl = _config.DashboardSasUrl;

                        if (!string.IsNullOrWhiteSpace(htmlBlobSasUrl))
                        {
                            try
                            {
                                string refreshUrl = htmlBlobSasUrl.Contains("?")
                                    ? $"{htmlBlobSasUrl}&v={DateTime.UtcNow.Ticks}"
                                    : $"{htmlBlobSasUrl}?v={DateTime.UtcNow.Ticks}";

                                var processInfo = new System.Diagnostics.ProcessStartInfo
                                {
                                    FileName = refreshUrl,
                                    UseShellExecute = true
                                };

                                System.Diagnostics.Process.Start(processInfo);
                                _logger.LogInformation("Dashboard opened in browser");
                            }
                            catch (Exception)
                            {
                                _logger.LogInformation("Dashboard saved to results container. Access it at: {DashboardUrl}", htmlBlobSasUrl);
                            }
                        }
                        else
                        {
                            _logger.LogInformation("Dashboard saved as 'Sematic_Analysis.html'");
                        }
                    }
                }
                finally
                {
                    try
                    {
                        if (Directory.Exists(localTempDir))
                            Directory.Delete(localTempDir, true);
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogWarning(cleanupEx, "Failed to clean up dashboard temp directory: {TempDir}", localTempDir);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in dashboard generation");
                throw;
            }
        }

        #endregion

        #region Utility Methods

        private static async Task UploadTextToBlobAsync(BlobContainerClient container, string blobName, string content)
        {
            var blobClient = container.GetBlobClient(blobName);
            await using var ms = new MemoryStream(Encoding.UTF8.GetBytes(content));
            await blobClient.UploadAsync(ms, overwrite: true);
        }

        private static string CleanLabel(string rawText)
        {
            int colonIndex = rawText.LastIndexOf(':');
            if (colonIndex >= 0 && colonIndex < rawText.Length - 1)
            {
                return rawText[(colonIndex + 1)..].Trim().Trim('.', '"');
            }
            return rawText.Trim().Trim('.', '"');
        }

        /// <summary>
        /// Safely deletes a file with retry logic to handle file locking issues
        /// </summary>
        private static async Task DeleteFileWithRetryAsync(string filePath, int maxRetries = 3)
        {
            if (!File.Exists(filePath)) return;

            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                try
                {
                    File.Delete(filePath);
                    return;
                }
                catch (IOException) when (attempt < maxRetries - 1)
                {
                    await Task.Delay(200 * (attempt + 1));
                }
                catch (UnauthorizedAccessException) when (attempt < maxRetries - 1)
                {
                    await Task.Delay(200 * (attempt + 1));
                }
            }
        }

        #endregion
    }
}