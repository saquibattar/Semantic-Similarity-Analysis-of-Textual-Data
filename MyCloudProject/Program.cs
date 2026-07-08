using MyCloudProject.Common;
using System;
using Microsoft.Extensions.Logging;
using System.Threading;
using MyExperiment;
using System.Threading.Tasks;
using System.Runtime;

namespace MyCloudProject
{
    /// <summary>
    /// Main application for processing experiment requests from cloud storage.
    /// </summary>
    class Program
    {
        #region Constants

        private static int _maxRetryAttempts = 5;
        private static int _retryDelayMs = 5000;
        private static string _projectName = "\n=== ML 24/25-09 Semantic Similarity Analysis of Textual Data ===";

        #endregion

        #region Main Method

        /// <summary>
        /// Application entry point that processes experiment requests continuously.
        /// </summary>
        /// <param name="args">Command line arguments</param>
        static async Task Main(string[] args)
        {
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();

            if (Environment.Is64BitProcess)
            {
                GCSettings.LatencyMode = GCLatencyMode.Batch;
            }

            CancellationTokenSource tokeSrc = new CancellationTokenSource();
            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                tokeSrc.Cancel();
            };

            var cfgRoot = Common.InitHelpers.InitConfiguration(args);
            var cfgSec = cfgRoot.GetSection("MyConfig");

            var logFactory = InitHelpers.InitLogging(cfgRoot);
            var logger = logFactory.CreateLogger("Train.Console");

            IStorageProvider storageProvider = null;
            int initRetryCount = 0;

            while (storageProvider == null && initRetryCount < _maxRetryAttempts &&
                   !tokeSrc.Token.IsCancellationRequested)
            {
                try
                {
                    storageProvider = new AzureStorageProvider(cfgSec);
                }
                catch
                {
                    initRetryCount++;
                    if (initRetryCount < _maxRetryAttempts)
                    {
                        await Task.Delay(_retryDelayMs, tokeSrc.Token);
                    }
                }
            }

            if (storageProvider == null)
            {
                logger?.LogError("Failed to initialize storage provider after {MaxAttempts} attempts. Exiting.",
                    _maxRetryAttempts);
                return;
            }

            logger?.LogInformation($"{DateTime.Now} -  Started experiment: {_projectName}");
            logger?.LogInformation("Waiting for experiment requests...");

            while (tokeSrc.Token.IsCancellationRequested == false)
            {
                IExerimentRequest request = null;
                int queueRetryCount = 0;

                while (request == null && queueRetryCount < _maxRetryAttempts && !tokeSrc.Token.IsCancellationRequested)
                {
                    try
                    {
                        request = storageProvider.ReceiveExperimentRequestAsync(tokeSrc.Token);
                        if (request != null)
                        {
                            break;
                        }

                        await Task.Delay(500, tokeSrc.Token);
                        break;
                    }
                    catch
                    {
                        queueRetryCount++;
                        int delayMs = Math.Min(_retryDelayMs * (int)Math.Pow(2, queueRetryCount - 1), 30000);

                        if (queueRetryCount < _maxRetryAttempts)
                        {
                            await Task.Delay(delayMs, tokeSrc.Token);
                        }
                        else
                        {
                            await Task.Delay(_retryDelayMs, tokeSrc.Token);
                            queueRetryCount = 0;
                        }
                    }
                }

                if (request != null)
                {
                    try
                    {
                        logger?.LogInformation("Processing experiment request...");

                        IExperiment experiment =
                            new Experiment(cfgSec, storageProvider, logFactory, request.ProcessingMode);
                        string outputFileName = $"output_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.json";

                        var startTime = DateTime.Now;
                        IExperimentResult result = await experiment.RunAsync(request.InputFile, outputFileName);
                        var duration = DateTime.Now - startTime;

                        await storageProvider.CommitRequestAsync(request);

                        logger?.LogInformation(
                            "Experiment completed in {Duration:F1} seconds. Waiting for next request...",
                            duration.TotalSeconds);

                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        GC.Collect();
                    }
                    catch (Exception ex)
                    {
                        logger?.LogError(ex, "Error processing experiment request");

                        try
                        {
                            GC.Collect();
                            GC.WaitForPendingFinalizers();
                            GC.Collect();
                        }
                        catch (Exception gcEx)
                        {
                            logger?.LogWarning(gcEx, "Failed to run garbage collection after error");
                        }
                    }
                }
            }

            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "Error during final cleanup");
            }
        }

        #endregion
    }
}