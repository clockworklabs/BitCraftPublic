using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NLog;

namespace BitCraft
{
    internal static class Metrics
    {
        public static readonly Prometheus.Counter MessageCount = Prometheus.Metrics.CreateCounter("bitcraft_relay_messages", "Number of received inter-module messages.", ["message_type"]);
        public static readonly Prometheus.Counter MessageErrorCount = Prometheus.Metrics.CreateCounter("bitcraft_relay_message_errors", "Number of inter-module messages that resulted in errors.", ["message_type"]);
        public static readonly Prometheus.Counter ModuleConnectAttempts = Prometheus.Metrics.CreateCounter("bitcraft_relay_module_connect_attempts", "Number of attempted STDB connections.", ["module_id"]);
        public static readonly Prometheus.Gauge OutstandingMessages = Prometheus.Metrics.CreateGauge("bitcraft_relay_outstanding_messages", "Number of outstanding messages.", ["module_id"]);
        public static readonly Prometheus.Histogram MessageProcessingTime = Prometheus.Metrics.CreateHistogram("bitcraft_relay_message_processing_time", "Histogram of how long it takes modules to process messages.", ["dst_module_id", "message_type"]);

        public static event Action OnBeforeSubmitMetrics;

        public static void Init()
        {
            var server = new Prometheus.MetricServer(hostname: Config.Data.PrometheusHostname, port: 12030);
            Prometheus.Metrics.SuppressDefaultMetrics();
            Prometheus.Metrics.DefaultRegistry.AddBeforeCollectCallback(() => OnBeforeSubmitMetrics?.Invoke());

            try
            {
                server.Start();
            }
            catch (Exception e)
            {
                LogManager.GetCurrentClassLogger().Error($"Failed to start metrics server: {e}");
            }
        }
    }
}
