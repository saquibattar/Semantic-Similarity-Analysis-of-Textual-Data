using Azure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MyCloudProject.Common;
using System;
using System.Threading.Tasks;

namespace MyExperiment
{
    /// <summary>
    /// Executes semantic analysis experiments using configured storage and logging providers.
    /// </summary>
    public class Experiment : IExperiment
    {
        #region Fields

        private readonly IStorageProvider _storageProvider;
        private readonly ILogger _logger;
        private readonly ILoggerFactory _loggerFactory;
        private readonly MyConfig _config;
        private readonly string _processingMode;

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes experiment with required dependencies.
        /// </summary>
        /// <param name="configSection">Configuration section</param>
        /// <param name="storageProvider">Storage provider instance</param>
        /// <param name="loggerFactory">Logger factory for creating loggers</param>
        /// <param name="processingMode">Processing mode for the experiment</param>
        public Experiment(IConfigurationSection configSection, IStorageProvider storageProvider,
            ILoggerFactory loggerFactory, string processingMode)
        {
            this._storageProvider = storageProvider;
            this._loggerFactory = loggerFactory;
            this._logger = loggerFactory.CreateLogger<Experiment>();
            this._processingMode = processingMode;
            _config = new MyConfig();
            configSection.Bind(_config);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Runs the semantic analysis experiment asynchronously.
        /// </summary>
        /// <param name="inputData">Input data for the experiment</param>
        /// <param name="outputPath">Output path for results</param>
        /// <returns>Experiment result containing metrics and metadata</returns>
        public async Task<IExperimentResult> RunAsync(string inputData, string outputPath)
        {
            DateTime startTime = DateTime.UtcNow;
            string resultFileName = null;
            int accuracy = 0;

            try
            {
                var semanticAnalysisService =
                    new SemanticAnalysisService(_config, _storageProvider, _loggerFactory, _processingMode);
                resultFileName = await semanticAnalysisService.RunSemanticAnalysisAsync();
                accuracy = CalculateAccuracy(resultFileName);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Experiment failed");
                resultFileName = $"Error: {ex.Message}";
                accuracy = 0;
                throw;
            }

            string description = "Semantic similarity analysis using cosine similarity";
            string name = "SemanticAnalysisExperiment";
            var duration = DateTime.UtcNow - startTime;

            var res = new ExperimentResult(this._config.GroupId, Guid.NewGuid().ToString())
            {
                StartTimeUtc = startTime,
                EndTimeUtc = DateTime.UtcNow,
                DurationSec = (long)duration.TotalSeconds,
                Duration = duration,
                Accuracy = accuracy,
                ExperimentId = resultFileName,
                Description = description,
                Name = name,
                Timestamp = DateTimeOffset.UtcNow, // Optional: set current time, but Azure will override this
                ETag = ETag.All
            };

            await _storageProvider.UploadResultAsync(outputPath ?? "experiment_result", res);
            return res;
        }

        #endregion

        #region Private Methods

        private int CalculateAccuracy(string resultFileName)
        {
            return 1;
        }

        #endregion
    }
}