using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenAI.Embeddings;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;
using MyExperiment.Interfaces;
using System.Threading;

namespace MyExperiment
{
    /// <summary>
    /// Memory-optimized EmbeddingProcessor for handling very large files (200-300MB+)
    /// with aggressive memory management and streaming capabilities
    /// </summary>
    public class EmbeddingProcessor : IEmbeddingProcessor
    {
        #region Fields and Constants

        private const int MaxTokens = 7000;
        private const int EmbeddingDimension = 3072;
        private const int OptimalBatchSize = 25;
        private const int MaxConcurrentBatches = 2;
        private const int MaxChunkSizeBytes = 5 * 1024 * 1024;
        private const int StreamingBufferSize = 4096;

        private readonly ILogger<EmbeddingProcessor> _logger;

        #endregion

        #region Constructor

        public EmbeddingProcessor(ILogger<EmbeddingProcessor> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        #endregion

        #region File Operations - Enhanced for Large Files

        public async Task<string> ReadJsonFileAsync(string jsonFilePath)
        {
            if (!File.Exists(jsonFilePath))
                throw new FileNotFoundException($"The specified JSON file does not exist: {jsonFilePath}");

            var fileInfo = new FileInfo(jsonFilePath);
            _logger.LogInformation("Reading file: {FileName} ({SizeMB:F2} MB)",
                Path.GetFileName(jsonFilePath), fileInfo.Length / 1024.0 / 1024.0);

            if (fileInfo.Length > MaxChunkSizeBytes)
            {
                return await ReadLargeFileStreamingAsync(jsonFilePath);
            }

            return await File.ReadAllTextAsync(jsonFilePath);
        }

        private async Task<string> ReadLargeFileStreamingAsync(string filePath)
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                StreamingBufferSize, FileOptions.SequentialScan);
            using var reader = new StreamReader(stream, Encoding.UTF8, false, StreamingBufferSize);

            var result = new StringBuilder();
            char[] buffer = new char[StreamingBufferSize];
            int bytesRead;

            while ((bytesRead = await reader.ReadAsync(buffer, 0, StreamingBufferSize)) > 0)
            {
                result.Append(buffer, 0, bytesRead);

                if (result.Length % (50 * 1024 * 1024 / 2) == 0)
                {
                    GC.Collect(0, GCCollectionMode.Optimized);
                }
            }

            return result.ToString();
        }

        public static IConfigurationRoot LoadConfiguration()
        {
            return new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
        }

        #endregion

        #region Text Processing - Ultra Memory Optimized

        private List<string> SplitIntoChunks(string text)
        {
            int estimatedTokens = EstimateTokens(text);

            if (estimatedTokens <= MaxTokens)
                return new List<string> { text };

            int targetTokensPerChunk = MaxTokens - 300;
            int estimatedCharsPerToken = 4;
            int targetCharsPerChunk = targetTokensPerChunk * estimatedCharsPerToken;

            var chunks = new List<string>();
            int position = 0;
            int chunkCount = 0;

            while (position < text.Length)
            {
                int chunkSize = Math.Min(targetCharsPerChunk, text.Length - position);

                if (position + chunkSize < text.Length)
                {
                    int lastSpace = text.LastIndexOf(' ', position + chunkSize);
                    int lastPeriod = text.LastIndexOf('.', position + chunkSize);
                    int lastNewline = text.LastIndexOf('\n', position + chunkSize);

                    int bestBreak = Math.Max(Math.Max(lastSpace, lastPeriod), lastNewline);
                    if (bestBreak > position + (chunkSize / 3))
                    {
                        chunkSize = bestBreak - position;
                    }
                }

                string chunk = text.Substring(position, chunkSize).Trim();

                if (!string.IsNullOrWhiteSpace(chunk))
                {
                    if (EstimateTokens(chunk) > MaxTokens)
                    {
                        chunks.AddRange(SplitLargeChunk(chunk));
                    }
                    else
                    {
                        chunks.Add(chunk);
                    }
                }

                position += chunkSize;
                chunkCount++;

                if (chunkCount % 50 == 0)
                {
                    GC.Collect(1, GCCollectionMode.Forced);
                    GC.WaitForPendingFinalizers();
                }
            }

            return chunks;
        }

        private int EstimateTokens(string text) => Math.Max(1, (int)Math.Ceiling(text.Length / 3.5));

        private List<string> SplitLargeChunk(string chunk)
        {
            var subChunks = new List<string>();
            int targetChars = (MaxTokens - 300) * 3;

            for (int i = 0; i < chunk.Length; i += targetChars)
            {
                int length = Math.Min(targetChars, chunk.Length - i);
                string subChunk = chunk.Substring(i, length).Trim();

                if (!string.IsNullOrWhiteSpace(subChunk))
                    subChunks.Add(subChunk);
            }

            return subChunks;
        }

        #endregion

        #region JSON Processing - Enhanced Streaming for Very Large Files

        public List<string> ProcessWholeJson(string jsonContent)
        {
            try
            {
                if (!IsValidJsonStructure(jsonContent))
                    throw new Exception("Invalid JSON structure");
            }
            catch (Exception ex)
            {
                throw new Exception($"Malformed JSON: {ex.Message}");
            }

            try
            {
                if (jsonContent.Length > MaxChunkSizeBytes)
                {
                    return ProcessVeryLargeJsonStreaming(jsonContent);
                }

                var parsedJson = JsonConvert.DeserializeObject<JObject>(jsonContent);

                if (parsedJson != null && parsedJson.ContainsKey("data") && parsedJson["data"] is JArray dataArray)
                {
                    return ProcessDataArrayMemoryEfficient(dataArray);
                }
                else
                {
                    return EstimateTokens(jsonContent) > MaxTokens
                        ? SplitIntoChunks(jsonContent)
                        : new List<string> { jsonContent };
                }
            }
            catch
            {
                return EstimateTokens(jsonContent) > MaxTokens
                    ? SplitIntoChunks(jsonContent)
                    : new List<string> { jsonContent };
            }
        }

        private bool IsValidJsonStructure(string jsonContent)
        {
            try
            {
                using var stringReader = new StringReader(jsonContent);
                using var jsonReader = new JsonTextReader(stringReader);

                int depth = 0;
                while (jsonReader.Read() && depth < 10)
                {
                    if (jsonReader.TokenType == JsonToken.StartObject || jsonReader.TokenType == JsonToken.StartArray)
                        depth++;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private List<string> ProcessDataArrayMemoryEfficient(JArray dataArray)
        {
            var result = new List<string>();
            var currentChunk = new StringBuilder();
            const int maxChunkTokens = MaxTokens - 500;

            for (int i = 0; i < dataArray.Count; i++)
            {
                string itemText = dataArray[i].ToString().Trim();
                if (string.IsNullOrWhiteSpace(itemText)) continue;

                string potentialChunk = currentChunk.Length > 0
                    ? $"{currentChunk} {itemText}"
                    : itemText;

                if (EstimateTokens(potentialChunk) <= maxChunkTokens)
                {
                    if (currentChunk.Length > 0) currentChunk.Append(" ");
                    currentChunk.Append(itemText);
                }
                else
                {
                    if (currentChunk.Length > 0)
                    {
                        result.Add(currentChunk.ToString());
                        currentChunk.Clear();
                    }
                    currentChunk.Append(itemText);
                }

                if (i % 1000 == 0 && i > 0)
                {
                    GC.Collect(0, GCCollectionMode.Optimized);
                }
            }

            if (currentChunk.Length > 0)
            {
                result.Add(currentChunk.ToString());
            }

            return result;
        }

        private List<string> ProcessVeryLargeJsonStreaming(string jsonContent)
        {
            var result = new List<string>();
            using var stringReader = new StringReader(jsonContent);
            using var jsonReader = new JsonTextReader(stringReader);

            var currentText = new StringBuilder();
            const int maxChunkSize = 30000;
            int processedTokens = 0;

            try
            {
                while (jsonReader.Read())
                {
                    if (jsonReader.TokenType == JsonToken.String && !string.IsNullOrWhiteSpace(jsonReader.Value?.ToString()))
                    {
                        string value = jsonReader.Value.ToString();

                        if (currentText.Length + value.Length > maxChunkSize)
                        {
                            if (currentText.Length > 0)
                            {
                                result.Add(currentText.ToString());
                                currentText.Clear();
                            }

                            if (result.Count % 100 == 0)
                            {
                                GC.Collect(1, GCCollectionMode.Forced);
                            }
                        }

                        if (currentText.Length > 0) currentText.Append(" ");
                        currentText.Append(value);
                        processedTokens++;
                    }
                }

                if (currentText.Length > 0)
                {
                    result.Add(currentText.ToString());
                }
            }
            catch
            {
                return SplitIntoChunks(jsonContent);
            }

            return result.Count > 0 ? result : SplitIntoChunks(jsonContent);
        }

        public List<string> AnalyzeJson(string jsonContent)
        {
            if (jsonContent.Length > MaxChunkSizeBytes)
            {
                return AnalyzeVeryLargeJsonStreaming(jsonContent);
            }

            var extractedData = new List<string>();
            var parsedJson = JsonConvert.DeserializeObject(jsonContent);

            if (parsedJson == null)
                throw new Exception("Empty or malformed JSON content.");

            TraverseJsonMemoryEfficient(parsedJson, extractedData);
            return OptimizeWordByWordData(extractedData);
        }

        private void TraverseJsonMemoryEfficient(object obj, List<string> extractedData, string prefix = "")
        {
            switch (obj)
            {
                case JObject jObject:
                    foreach (var property in jObject.Properties())
                    {
                        if (property.Name != "type")
                            TraverseJsonMemoryEfficient(property.Value, extractedData, $"{prefix}{property.Name}: ");
                    }
                    break;
                case JArray jArray:
                    for (int i = 0; i < jArray.Count; i++)
                    {
                        TraverseJsonMemoryEfficient(jArray[i], extractedData, $"{prefix}[{i}]: ");

                        if (i % 500 == 0 && i > 0)
                        {
                            GC.Collect(0, GCCollectionMode.Optimized);
                        }
                    }
                    break;
                case JValue jValue when jValue.Value != null:
                    string valueText = jValue.Value.ToString();
                    if (!string.IsNullOrWhiteSpace(valueText))
                        extractedData.Add($"{prefix.TrimEnd(' ', ':')}: {valueText}");
                    break;
            }
        }

        private List<string> AnalyzeVeryLargeJsonStreaming(string jsonContent)
        {
            var extractedData = new List<string>();
            using var stringReader = new StringReader(jsonContent);
            using var jsonReader = new JsonTextReader(stringReader);

            string currentPath = "";
            int processedItems = 0;

            try
            {
                while (jsonReader.Read())
                {
                    switch (jsonReader.TokenType)
                    {
                        case JsonToken.PropertyName:
                            currentPath = jsonReader.Value?.ToString() ?? "";
                            break;
                        case JsonToken.String:
                        case JsonToken.Integer:
                        case JsonToken.Float:
                        case JsonToken.Boolean:
                            if (!string.IsNullOrWhiteSpace(jsonReader.Value?.ToString()) && currentPath != "type")
                            {
                                extractedData.Add($"{currentPath}: {jsonReader.Value}");
                                processedItems++;

                                if (processedItems % 1000 == 0)
                                {
                                    GC.Collect(0, GCCollectionMode.Optimized);
                                }
                            }
                            break;
                    }
                }
            }
            catch
            {
                return ProcessWholeJson(jsonContent);
            }

            return OptimizeWordByWordData(extractedData);
        }

        private List<string> OptimizeWordByWordData(List<string> extractedData)
        {
            if (extractedData.Count <= 50)
                return extractedData;

            var optimizedData = new List<string>();
            var currentGroup = new StringBuilder();
            const int targetTokensPerGroup = MaxTokens - 600;

            int processedItems = 0;

            foreach (var item in extractedData)
            {
                string trimmedItem = item.Trim();
                if (string.IsNullOrWhiteSpace(trimmedItem)) continue;

                string potentialGroup = currentGroup.Length > 0
                    ? $"{currentGroup} {trimmedItem}"
                    : trimmedItem;

                if (EstimateTokens(potentialGroup) <= targetTokensPerGroup)
                {
                    if (currentGroup.Length > 0) currentGroup.Append(" ");
                    currentGroup.Append(trimmedItem);
                }
                else
                {
                    if (currentGroup.Length > 0)
                    {
                        optimizedData.Add(currentGroup.ToString());
                        currentGroup.Clear();
                    }
                    currentGroup.Append(trimmedItem);
                }

                processedItems++;

                if (processedItems % 500 == 0)
                {
                    GC.Collect(0, GCCollectionMode.Optimized);
                }
            }

            if (currentGroup.Length > 0)
            {
                optimizedData.Add(currentGroup.ToString());
            }

            return optimizedData;
        }

        #endregion

        #region Embedding Generation - Ultra Memory Optimized

        private async Task<OpenAIEmbedding> GenerateEmbeddingWithRetryAsync(EmbeddingClient client, string text,
            int maxRetries = 3)
        {
            return await RetryOperationAsync(() => client.GenerateEmbeddingAsync(text), maxRetries);
        }

        private async Task<T> RetryOperationAsync<T>(Func<Task<T>> operation, int maxRetries = 3)
        {
            int attempt = 0;
            Exception lastException = null;

            while (attempt < maxRetries)
            {
                try
                {
                    return await operation();
                }
                catch (Exception ex) when (attempt < maxRetries - 1)
                {
                    lastException = ex;
                    attempt++;

                    int delay = (int)(Math.Pow(2, attempt) * 1000 + (new Random().NextDouble() * 1000));
                    await Task.Delay(delay);

                    GC.Collect(1, GCCollectionMode.Forced);
                }
            }

            throw new Exception($"Failed after {maxRetries} attempts. Last error: {lastException?.Message}",
                lastException);
        }

        private float[] AverageEmbeddings(List<float[]> embeddings)
        {
            if (embeddings.Count == 0)
                throw new ArgumentException("Cannot average empty list of embeddings");

            int expectedDimension = embeddings[0].Length;
            foreach (var embedding in embeddings)
            {
                if (embedding.Length != expectedDimension)
                    throw new ArgumentException(
                        $"Inconsistent embedding dimensions: expected {expectedDimension}, got {embedding.Length}");
            }

            float[] result = new float[expectedDimension];

            for (int i = 0; i < expectedDimension; i++)
            {
                double sum = 0;
                for (int j = 0; j < embeddings.Count; j++)
                {
                    sum += embeddings[j][i];
                }
                result[i] = (float)(sum / embeddings.Count);
            }

            return result;
        }

        private bool ValidateEmbedding(float[] embedding)
        {
            if (embedding == null || embedding.Length != EmbeddingDimension)
                return false;

            return embedding.All(value => !float.IsNaN(value) && !float.IsInfinity(value));
        }

        private async Task<float[]> GenerateChunkedEmbeddingAsync(EmbeddingClient client, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Text cannot be null or empty");

            int estimatedTokens = EstimateTokens(text);

            if (estimatedTokens <= MaxTokens)
            {
                OpenAIEmbedding embedding = await GenerateEmbeddingWithRetryAsync(client, text);
                var result = embedding.ToFloats().ToArray();

                if (!ValidateEmbedding(result))
                    throw new InvalidOperationException("Generated single embedding has invalid dimensions");

                return result;
            }

            List<string> chunks = SplitIntoChunks(text);
            var chunkEmbeddings = new List<float[]>();

            const int chunkBatchSize = 5;

            for (int i = 0; i < chunks.Count; i += chunkBatchSize)
            {
                var chunkBatch = chunks.Skip(i).Take(chunkBatchSize).ToList();
                var tasks = new List<Task<float[]>>();

                foreach (var chunk in chunkBatch)
                {
                    if (string.IsNullOrWhiteSpace(chunk)) continue;
                    tasks.Add(ProcessSingleChunk(client, chunk));
                }

                var results = await Task.WhenAll(tasks);
                chunkEmbeddings.AddRange(results.Where(r => r != null));

                if (i % chunkBatchSize == 0)
                {
                    GC.Collect(1, GCCollectionMode.Forced);
                    GC.WaitForPendingFinalizers();
                }

                await Task.Delay(100);
            }

            if (chunkEmbeddings.Count == 0)
                throw new Exception($"Failed to generate any valid embeddings from {chunks.Count} chunks");

            var averagedResult = AverageEmbeddings(chunkEmbeddings);

            if (!ValidateEmbedding(averagedResult))
                throw new InvalidOperationException("Final averaged embedding has invalid dimensions");

            chunkEmbeddings.Clear();
            GC.Collect(2, GCCollectionMode.Forced);

            return averagedResult;
        }

        private async Task<float[]> ProcessSingleChunk(EmbeddingClient client, string chunk)
        {
            try
            {
                string trimmedChunk = chunk.Trim();
                if (string.IsNullOrWhiteSpace(trimmedChunk)) return null;

                if (EstimateTokens(trimmedChunk) > MaxTokens)
                {
                    int maxChars = (MaxTokens - 300) * 3;
                    trimmedChunk = trimmedChunk.Length > maxChars
                        ? trimmedChunk.Substring(0, maxChars).Trim()
                        : trimmedChunk;
                }

                OpenAIEmbedding embedding = await GenerateEmbeddingWithRetryAsync(client, trimmedChunk);
                var embeddingArray = embedding.ToFloats().ToArray();

                return ValidateEmbedding(embeddingArray) ? embeddingArray : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        #endregion

        #region Batch Processing - Ultra Memory Optimized

        public async Task GenerateAndSaveEmbeddingsAsync(string apiKey, List<string> descriptions, string csvFilePath,
            int saveInterval)
        {
            var client = new EmbeddingClient("text-embedding-3-large", apiKey);

            await using var writer = new StreamWriter(csvFilePath, append: false, encoding: Encoding.UTF8, bufferSize: StreamingBufferSize);
            writer.AutoFlush = false;

            var validDescriptions = descriptions.Where(d => !string.IsNullOrWhiteSpace(d)).ToList();

            int successfulEmbeddings = 0;
            var semaphore = new SemaphoreSlim(MaxConcurrentBatches, MaxConcurrentBatches);

            int effectiveBatchSize = validDescriptions.Count > 1000 ? 10 : OptimalBatchSize;

            for (int i = 0; i < validDescriptions.Count; i += effectiveBatchSize)
            {
                await semaphore.WaitAsync();

                try
                {
                    var batch = validDescriptions.Skip(i).Take(effectiveBatchSize).ToList();
                    var batchResult = await ProcessBatchAsync(client, batch);

                    foreach (var (description, embedding) in batchResult)
                    {
                        if (embedding != null && ValidateEmbedding(embedding))
                        {
                            string embeddingString = string.Join(",",
                                embedding.Select(e => e.ToString(CultureInfo.InvariantCulture)));

                            await writer.WriteLineAsync($"\"{description.Replace("\"", "\"\"")}\",{embeddingString}");
                            successfulEmbeddings++;

                            if (successfulEmbeddings % saveInterval == 0)
                            {
                                await writer.FlushAsync();
                            }
                        }
                    }

                    if (i % (effectiveBatchSize * 5) == 0)
                    {
                        GC.Collect(2, GCCollectionMode.Forced);
                        GC.WaitForPendingFinalizers();
                        GC.Collect(2, GCCollectionMode.Forced);
                    }
                }
                finally
                {
                    semaphore.Release();
                }
            }

            await writer.FlushAsync();

            GC.Collect(2, GCCollectionMode.Forced);
        }

        private async Task<List<(string description, float[] embedding)>> ProcessBatchAsync(
            EmbeddingClient client, List<string> batch)
        {
            var results = new List<(string, float[])>();

            try
            {
                foreach (var item in batch)
                {
                    try
                    {
                        float[] embeddingArray;
                        if (EstimateTokens(item) > MaxTokens)
                        {
                            embeddingArray = await GenerateChunkedEmbeddingAsync(client, item);
                        }
                        else
                        {
                            var embedding = await GenerateEmbeddingWithRetryAsync(client, item);
                            embeddingArray = embedding.ToFloats().ToArray();
                        }

                        results.Add((item, embeddingArray));
                    }
                    catch (Exception)
                    {
                        results.Add((item, null));
                    }

                    await Task.Delay(50);
                }
            }
            catch (Exception)
            {
                foreach (var item in batch)
                {
                    results.Add((item, null));
                }
            }

            return results;
        }

        #endregion

        #region Main Processing

        public async Task ProcessJsonFileAsync(string jsonFilePath, string csvFilePath, string apiKey, int saveInterval,
            string processingMode = "WordByWord")
        {
            try
            {
                string fileName = Path.GetFileName(jsonFilePath);
                _logger.LogInformation("Starting embedding processing for file: {FileName}", fileName);

                if (File.Exists(csvFilePath))
                    File.Delete(csvFilePath);

                string jsonContent = await ReadJsonFileAsync(jsonFilePath);

                List<string> processedData;
                bool processAsWholeDocument =
                    processingMode?.Trim().Equals("WholeDocument", StringComparison.OrdinalIgnoreCase) == true;

                if (processAsWholeDocument)
                {
                    processedData = ProcessWholeJson(jsonContent);
                }
                else
                {
                    processedData = AnalyzeJson(jsonContent);
                }

                if (processAsWholeDocument && processedData.Count > 1)
                {
                    string consolidatedContent = string.Join(" ", processedData);
                    processedData = new List<string> { consolidatedContent };
                }

                _logger.LogInformation("Generated {ChunkCount} text chunks from file: {FileName}",
                    processedData.Count, fileName);

                await GenerateAndSaveEmbeddingsAsync(apiKey, processedData, csvFilePath, saveInterval);

                _logger.LogInformation("Completed embedding processing for file: {FileName}", fileName);

                processedData.Clear();
                jsonContent = null;
                GC.Collect(2, GCCollectionMode.Forced);
                GC.WaitForPendingFinalizers();
                GC.Collect(2, GCCollectionMode.Forced);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing JSON file '{FilePath}'", jsonFilePath);
                throw;
            }
        }

        #endregion
    }
}