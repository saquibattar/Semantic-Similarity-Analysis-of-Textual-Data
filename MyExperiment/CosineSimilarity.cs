using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MyExperiment.Interfaces;

namespace MyExperiment
{
    /// <summary>
    /// Memory-optimized CosineSimilarity implementation for handling very large files (200-300MB+)
    /// with streaming CSV processing and aggressive memory management
    /// </summary>
    public class CosineSimilarity : ICosineSimilarity
    {
        #region Fields and Constants

        private const int ExpectedEmbeddingDimension = 3072;
        private const int StreamingBufferSize = 4096;
        private const int MaxVectorsInMemory = 100;
        private readonly ILogger<CosineSimilarity> _logger;

        #endregion

        #region Constructor

        public CosineSimilarity(ILogger<CosineSimilarity> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        #endregion

        #region Streaming CSV Processing

        /// <summary>
        /// Memory-optimized CSV reading with streaming for very large files
        /// </summary>
        public Dictionary<string, (string text, double[] vector)> ReadVectorsFromCsv(string inputFilePath)
        {
            if (string.IsNullOrEmpty(inputFilePath))
                throw new ArgumentException("File path must not be null or empty");

            if (!File.Exists(inputFilePath))
                throw new FileNotFoundException($"File does not exist: {inputFilePath}");

            var fileInfo = new FileInfo(inputFilePath);
            _logger.LogInformation("Reading CSV: {FileName} ({SizeMB:F1} MB)",
                Path.GetFileName(inputFilePath), fileInfo.Length / 1024.0 / 1024.0);

            var vectors = new Dictionary<string, (string text, double[] vector)>();
            int lineNumber = 0;
            int validVectors = 0;

            using var stream = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                StreamingBufferSize, FileOptions.SequentialScan);
            using var reader = new StreamReader(stream, Encoding.UTF8, false, StreamingBufferSize);

            string line;
            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;

                if (string.IsNullOrWhiteSpace(line)) continue;

                var parsedResult = ParseCsvLine(line, lineNumber);
                if (parsedResult.HasValue)
                {
                    var (text, vector) = parsedResult.Value;

                    if (vector.Length == ExpectedEmbeddingDimension && IsValidVector(vector))
                    {
                        string uniqueKey = $"line{lineNumber}";
                        vectors[uniqueKey] = (text, vector);
                        validVectors++;

                        if (validVectors % 50 == 0)
                        {
                            GC.Collect(0, GCCollectionMode.Optimized);
                        }
                    }
                }

                if (lineNumber % 1000 == 0)
                {
                    _logger.LogInformation("Processed {LineCount} lines, loaded {VectorCount} vectors",
                        lineNumber, validVectors);
                }
            }

            _logger.LogInformation("CSV processing complete: {VectorCount} vectors loaded from {LineCount} lines",
                vectors.Count, lineNumber);

            if (vectors.Count < 1)
                throw new InvalidOperationException($"CSV must contain at least one valid vector. Found {vectors.Count} valid vectors from {lineNumber} lines.");

            return vectors;
        }

        private bool IsValidVector(double[] vector)
        {
            if (vector == null || vector.Length == 0) return false;

            for (int i = 0; i < vector.Length; i++)
            {
                if (double.IsNaN(vector[i]) || double.IsInfinity(vector[i]))
                    return false;
            }
            return true;
        }

        private (string text, double[] vector)? ParseCsvLine(string line, int lineNumber)
        {
            try
            {
                var parts = new List<string>();
                bool inQuotes = false;
                var currentPart = new StringBuilder();

                for (int i = 0; i < line.Length; i++)
                {
                    char c = line[i];

                    if (c == '"')
                    {
                        if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                        {
                            currentPart.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = !inQuotes;
                        }
                    }
                    else if (c == ',' && !inQuotes)
                    {
                        parts.Add(currentPart.ToString());
                        currentPart.Clear();
                    }
                    else
                    {
                        currentPart.Append(c);
                    }
                }
                parts.Add(currentPart.ToString());

                if (parts.Count < 2) return null;

                string rawText = parts[0].Trim();
                string cleanedText = rawText;

                if (cleanedText.Contains(":"))
                {
                    int colonIndex = cleanedText.LastIndexOf(':');
                    if (colonIndex >= 0 && colonIndex < cleanedText.Length - 1)
                    {
                        cleanedText = cleanedText.Substring(colonIndex + 1).Trim();
                    }
                }

                var vectorValues = new List<double>();
                for (int i = 1; i < parts.Count; i++)
                {
                    if (double.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double num))
                    {
                        vectorValues.Add(num);
                    }
                }

                if (string.IsNullOrWhiteSpace(cleanedText) || vectorValues.Count != ExpectedEmbeddingDimension)
                    return null;

                return (cleanedText, vectorValues.ToArray());
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region Memory-Optimized Similarity Calculations

        /// <summary>
        /// Calculates cosine similarity between two vectors with memory optimization
        /// </summary>
        public double CosineSimilarityCalculation(double[] vectorA, double[] vectorB)
        {
            if (vectorA == null || vectorB == null)
                throw new ArgumentException("Vectors cannot be null");

            if (vectorA.Length != vectorB.Length)
                throw new ArgumentException("Vectors must have the same length");

            if (vectorA.Length == 0)
                throw new ArgumentException("Vectors cannot be empty");

            double dotProduct = 0, magnitudeA = 0, magnitudeB = 0;

            for (int i = 0; i < vectorA.Length; i++)
            {
                dotProduct += vectorA[i] * vectorB[i];
                magnitudeA += vectorA[i] * vectorA[i];
                magnitudeB += vectorB[i] * vectorB[i];
            }

            magnitudeA = Math.Sqrt(magnitudeA);
            magnitudeB = Math.Sqrt(magnitudeB);

            if (magnitudeA == 0 || magnitudeB == 0)
                return 0.0;

            return Math.Max(-1.0, Math.Min(1.0, dotProduct / (magnitudeA * magnitudeB)));
        }

        /// <summary>
        /// Memory-optimized document similarity calculation for large datasets
        /// </summary>
        public double CalculateDocumentSimilarity(Dictionary<string, (string text, double[] vector)> vectorsFile1,
            Dictionary<string, (string text, double[] vector)> vectorsFile2)
        {
            if (vectorsFile1.Count == 0 || vectorsFile2.Count == 0)
                return 0.0;

            _logger.LogInformation("Calculating similarity between {Count1} and {Count2} vectors",
                vectorsFile1.Count, vectorsFile2.Count);

            double totalSimilarity = 0;
            int comparisonCount = 0;
            int processedComparisons = 0;

            foreach (var entry1 in vectorsFile1)
            {
                foreach (var entry2 in vectorsFile2)
                {
                    try
                    {
                        double similarity = CosineSimilarityCalculation(entry1.Value.vector, entry2.Value.vector);
                        totalSimilarity += similarity;
                        comparisonCount++;
                        processedComparisons++;

                        if (processedComparisons % 1000 == 0)
                        {
                            GC.Collect(0, GCCollectionMode.Optimized);
                        }
                    }
                    catch
                    {
                        // Skip invalid comparisons
                    }
                }
            }

            var result = comparisonCount > 0 ? totalSimilarity / comparisonCount : 0;
            _logger.LogInformation("Document similarity: {Similarity:F4} from {ComparisonCount} comparisons",
                result, comparisonCount);

            return result;
        }

        /// <summary>
        /// Streaming similarity matrix calculation to handle large datasets
        /// </summary>
        public void CalculateAndSaveSimilarityMatrix(
            Dictionary<string, (string text, double[] vector)> vectorsFile1,
            Dictionary<string, (string text, double[] vector)> vectorsFile2,
            string outputPath)
        {
            _logger.LogInformation("Generating similarity matrix for {Count1}x{Count2} comparisons",
                vectorsFile1.Count, vectorsFile2.Count);

            using var writer = new StreamWriter(outputPath, false, Encoding.UTF8, StreamingBufferSize);
            writer.AutoFlush = false;

            int processedComparisons = 0;
            int totalComparisons = vectorsFile1.Count * vectorsFile2.Count;

            foreach (var entry1 in vectorsFile1)
            {
                foreach (var entry2 in vectorsFile2)
                {
                    try
                    {
                        double similarity = CosineSimilarityCalculation(entry1.Value.vector, entry2.Value.vector);
                        writer.WriteLine($"{entry1.Key},{entry2.Key},{similarity:F10}");
                        processedComparisons++;

                        if (processedComparisons % 500 == 0)
                        {
                            writer.Flush();
                            GC.Collect(0, GCCollectionMode.Optimized);

                            if (processedComparisons % 5000 == 0)
                            {
                                _logger.LogInformation("Progress: {Processed}/{Total} comparisons",
                                    processedComparisons, totalComparisons);
                            }
                        }
                    }
                    catch
                    {
                        writer.WriteLine($"{entry1.Key},{entry2.Key},0.0");
                    }
                }
            }

            writer.Flush();
            _logger.LogInformation("Similarity matrix saved with {ProcessedCount} entries", processedComparisons);
        }

        #endregion

        #region Vector Operations

        public double[] NormalizeVector(double[] vector)
        {
            if (vector == null || vector.Length == 0)
                throw new ArgumentException("Vector cannot be null or empty");

            double magnitude = Math.Sqrt(vector.Sum(v => v * v));
            if (magnitude == 0)
                return new double[vector.Length];

            return vector.Select(v => v / magnitude).ToArray();
        }

        public bool IsNormalized(double[] vector, double tolerance = 1e-6)
        {
            if (vector == null || vector.Length == 0) return false;
            double magnitude = Math.Sqrt(vector.Sum(v => v * v));
            return Math.Abs(magnitude - 1.0) < tolerance;
        }

        public void ValidateVectors(Dictionary<string, (string text, double[] vector)> vectors)
        {
            if (vectors.Count < 1)
                throw new InvalidOperationException("Each file must contain at least one valid vector.");

            var dimensionGroups = vectors.GroupBy(kvp => kvp.Value.vector.Length).ToList();

            if (dimensionGroups.Count > 1)
            {
                throw new InvalidOperationException(
                    $"All vectors must have the same length. Found vectors with dimensions: {string.Join(", ", dimensionGroups.Select(g => g.Key))}");
            }
        }

        public double CosineSimilarityWithNormalization(double[] vectorA, double[] vectorB)
        {
            if (vectorA == null || vectorB == null)
                throw new ArgumentException("Vectors cannot be null");

            if (vectorA.Length != vectorB.Length)
                throw new ArgumentException("Vectors must have the same length");

            if (vectorA.Length == 0)
                throw new ArgumentException("Vectors cannot be empty");

            var normalizedA = NormalizeVector(vectorA);
            var normalizedB = NormalizeVector(vectorB);

            double similarity = 0;
            for (int i = 0; i < normalizedA.Length; i++)
            {
                similarity += normalizedA[i] * normalizedB[i];
            }

            return Math.Max(-1.0, Math.Min(1.0, similarity));
        }

        public Dictionary<(string key1, string key2), double> CalculateSimilarityMatrix(
            Dictionary<string, (string text, double[] vector)> vectorsFile1,
            Dictionary<string, (string text, double[] vector)> vectorsFile2)
        {
            if (vectorsFile1.Count * vectorsFile2.Count > 10000)
            {
                throw new InvalidOperationException("Use CalculateAndSaveSimilarityMatrix for large datasets to avoid memory issues");
            }

            var similarityMatrix = new Dictionary<(string, string), double>();

            foreach (var entry1 in vectorsFile1)
            {
                foreach (var entry2 in vectorsFile2)
                {
                    try
                    {
                        double similarity = CosineSimilarityCalculation(entry1.Value.vector, entry2.Value.vector);
                        similarityMatrix[(entry1.Key, entry2.Key)] = similarity;
                    }
                    catch
                    {
                        similarityMatrix[(entry1.Key, entry2.Key)] = 0.0;
                    }
                }
            }

            return similarityMatrix;
        }

        #endregion

        #region File Handling

        public void SaveOutputToCsv(string outputFilePath, List<string> outputData)
        {
            if (outputData == null || outputData.Count == 0) return;

            try
            {
                string directory = Path.GetDirectoryName(outputFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using var writer = new StreamWriter(outputFilePath, false, Encoding.UTF8, StreamingBufferSize);
                writer.AutoFlush = false;

                for (int i = 0; i < outputData.Count; i++)
                {
                    writer.WriteLine(outputData[i]);

                    if (i % 1000 == 0)
                    {
                        writer.Flush();
                    }
                }

                writer.Flush();
                _logger.LogInformation("Output saved: {FilePath} ({LineCount} lines)", outputFilePath, outputData.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving output file: {FilePath}", outputFilePath);
                throw new IOException($"Error saving output file: {ex.Message}", ex);
            }
        }

        #endregion
    }
}