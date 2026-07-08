using System.Collections.Generic;

namespace MyExperiment
{
    /// <summary>
    /// Configuration class for cloud project settings and Azure storage parameters.
    /// </summary>
    public class MyConfig
    {
        #region Storage Configuration

        public string StorageConnectionString { get; set; }

        /// <summary>
        /// Container name for training files in blob storage.
        /// </summary>
        public string TrainingContainer { get; set; }

        /// <summary>
        /// Container name for result files in blob storage.
        /// </summary>
        public string ResultContainer { get; set; }

        /// <summary>
        /// Table name for storing result information.
        /// </summary>
        public string ResultTable { get; set; }

        /// <summary>
        /// Queue name for triggering computations.
        /// </summary>
        public string Queue { get; set; }

        /// <summary>
        /// Group identifier for the project.
        /// </summary>
        public string GroupId { get; set; }

        #endregion

        #region Container and File Configuration

        /// <summary>
        /// Container name for storing JSON files in blob storage.
        /// </summary>
        public string JsonContainer { get; set; }

        /// <summary>
        /// Container name for storing embedding files in blob storage.
        /// </summary>
        public string EmbeddingContainer { get; set; }

        /// <summary>
        /// List of file extensions supported by the application for processing.
        /// </summary>
        public List<string> SupportedFileExtensions { get; set; }

        #endregion

        #region File Prefixes and Naming

        /// <summary>
        /// Prefix used for input file naming conventions.
        /// </summary>
        public string InputPrefix { get; set; }

        /// <summary>
        /// Prefix used for JSON file naming conventions.
        /// </summary>
        public string JsonPrefix { get; set; }

        /// <summary>
        /// Prefix used for embedding file naming conventions.
        /// </summary>
        public string EmbeddingPrefix { get; set; }

        /// <summary>
        /// File name for the similarity computation output file.
        /// </summary>
        public string SimilarityOutputFileName { get; set; }

        #endregion

        #region External Services

        /// <summary>
        /// SAS URL for accessing the project dashboard.
        /// </summary>
        public string DashboardSasUrl { get; set; }

        /// <summary>
        /// API key for OpenAI services integration.
        /// </summary>
        public string OpenAiApiKey { get; set; }

        #endregion
    }
}