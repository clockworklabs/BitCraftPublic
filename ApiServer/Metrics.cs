namespace ApiServer
{
    public static class Metrics
    {
        public static readonly Prometheus.Counter NewUsers = Prometheus.Metrics.CreateCounter("bitcraft_api_new_users", "Number of returning users.");
        public static readonly Prometheus.Counter ExistingUsers = Prometheus.Metrics.CreateCounter("bitcraft_api_existing_users", "Number of new users.");
        public static readonly Prometheus.Counter ClientDisconnectReports = Prometheus.Metrics.CreateCounter("bitcraft_api_client_disconnect_reports", "Number of client disconnect reports received.", new Prometheus.CounterConfiguration { LabelNames = new[] { "error", "close_code", "native_error_code" } });
    }
}
