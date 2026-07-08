namespace MyCloudProject.Common
{
    /// <summary>
    /// Defines the contract for the message request that will run your experiment.
    /// </summary>
    public interface IExerimentRequest
    {
        /// <summary>
        /// Any identifier of yout choice.
        /// </summary>
        public string ExperimentId { get; set; }

        /// <summary>
        /// The URI of the file that contains the input arguments for your experiment.
        /// </summary>
        public string InputFile { get; set; }

        /// <summary>
        /// The display name or title of the experiment.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// A detailed description of what the experiment does or its purpose.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Unique identifier for the message associated with this experiment request.
        /// </summary>
        public string MessageId { get; set; }

        /// <summary>
        /// Receipt or acknowledgment token for message processing confirmation.
        /// </summary>
        public string MessageReceipt { get; set; }

        /// <summary>
        /// Specifies how the experiment should be processed (e.g., synchronous, asynchronous, batch).
        /// </summary>
        public string ProcessingMode { get; set; }
    }
}
