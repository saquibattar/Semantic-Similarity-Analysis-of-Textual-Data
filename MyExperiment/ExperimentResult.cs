using Azure;
using Azure.Data.Tables;
using MyCloudProject.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace MyExperiment
{
    /// <summary>
    /// Represents the result of an experiment execution, implementing both Azure Table Storage entity and experiment result contracts.
    /// </summary>
    public class ExperimentResult : ITableEntity, IExperimentResult
    {
        /// <summary>
        /// Initializes a new instance of the ExperimentResult class with the specified partition and row keys.
        /// </summary>
        /// <param name="partitionKey">The partition key for Azure Table Storage.</param>
        /// <param name="rowKey">The row key for Azure Table Storage.</param>
        public ExperimentResult(string partitionKey, string rowKey)
        {
            this.PartitionKey = partitionKey;
            this.RowKey = rowKey;
        }

        /// <summary>
        /// The partition key for Azure Table Storage. Used for horizontal scaling and data distribution.
        /// </summary>
        public string PartitionKey { get; set; }

        /// <summary>
        /// The row key for Azure Table Storage. Combined with PartitionKey, uniquely identifies the entity.
        /// </summary>
        public string RowKey { get; set; }

        /// <summary>
        /// The timestamp when this entity was last modified in Azure Table Storage. Automatically managed by Azure.
        /// </summary>
        public DateTimeOffset? Timestamp { get; set; }

        /// <summary>
        /// The entity tag (ETag) used for optimistic concurrency control in Azure Table Storage. Automatically managed by Azure.
        /// </summary>
        public ETag ETag { get; set; }

        /// <summary>
        /// Unique identifier for this specific experiment instance or run.
        /// </summary>
        public string ExperimentId { get; set; }

        /// <summary>
        /// The display name or title of the experiment.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// A detailed description of what the experiment does or its purpose.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The UTC timestamp when the experiment started executing. Null if not yet started.
        /// </summary>
        public DateTime? StartTimeUtc { get; set; }

        /// <summary>
        /// The UTC timestamp when the experiment finished executing. Null if not yet completed.
        /// </summary>
        public DateTime? EndTimeUtc { get; set; }

        /// <summary>
        /// The total duration of the experiment execution in seconds.
        /// </summary>
        public long DurationSec { get; set; }

        /// <summary>
        /// The URL of the input file that was used for the experiment.
        /// </summary>
        public string InputFileUrl { get; set; }

        /// <summary>
        /// The accuracy metric of the experiment result, typically as a percentage (0.0 to 1.0 or 0 to 100).
        /// </summary>
        public float Accuracy { get; set; }

        /// <summary>
        /// The total duration of the experiment execution as a TimeSpan object.
        /// </summary>
        public TimeSpan Duration { get; set; }
    }
}
