using System;

namespace MyCloudProject.Common
{
    /// <summary>
    /// Defines the contract for the result of an experiment execution.
    /// </summary>
    public interface IExperimentResult
    {
        /// <summary>
        /// The unique identifier of the experiment that was executed.
        /// </summary>
        string ExperimentId { get; set; }

        /// <summary>
        /// The URL of the input file that was used for the experiment.
        /// </summary>
        public string InputFileUrl { get; set; }

        /// <summary>
        /// The UTC timestamp when the experiment started executing. Null if not yet started.
        /// </summary>
        DateTime? StartTimeUtc { get; set; }

        /// <summary>
        /// The UTC timestamp when the experiment finished executing. Null if not yet completed.
        /// </summary>
        DateTime? EndTimeUtc { get; set; }

        /// <summary>
        /// The total duration of the experiment execution.
        /// </summary>
        public TimeSpan Duration { get; set; }         
    }

}
