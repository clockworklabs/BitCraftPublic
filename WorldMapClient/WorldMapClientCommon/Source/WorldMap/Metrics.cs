
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap
{
    public static class Metrics
    {
        public static readonly Prometheus.Histogram MapGenerationTime = Prometheus.Metrics.CreateHistogram("bitcraft_map_generation_time", "How long maps take to generate.", ["map_type"]);
        public static readonly Prometheus.Gauge TableRowCount = Prometheus.Metrics.CreateGauge("bitcraft_map_table_row_count", "Number of entries in STDB tables.", ["table_name"]);
        public static readonly Prometheus.Histogram MapFileSize = Prometheus.Metrics.CreateHistogram("bitcraft_map_file_size", "File size of generated maps (in kb).", ["map_type"]);

        public static void Init(int portNumber)
        {
            var server = new Prometheus.MetricServer(hostname: Config.AppSettings.Instance.PrometheusHostname, port: portNumber);
            Prometheus.Metrics.SuppressDefaultMetrics();
            Prometheus.Metrics.DefaultRegistry.AddBeforeCollectCallback(OnBeforeSubmitMetrics);

            try
            {
                server.Start();
            }
            catch (Exception e)
            {
                Logger.Error($"[E] Failed to start metrics server: {e}");
            }
        }

        private static void OnBeforeSubmitMetrics()
        {
            TableRowCount.WithLabels("LocationState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.LocationState.Count));
            TableRowCount.WithLabels("ExplorationChunksState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.ExplorationChunksState.Count));
            TableRowCount.WithLabels("TerrainChunkState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.TerrainChunkState.Count));
            TableRowCount.WithLabels("DimensionDescriptionState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.DimensionDescriptionState.Count));
            TableRowCount.WithLabels("BuildingState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.BuildingState.Count));
            TableRowCount.WithLabels("BuildingNicknameState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.BuildingNicknameState.Count));
            TableRowCount.WithLabels("ClaimLocalState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.ClaimLocalState.Count));
            TableRowCount.WithLabels("DimensionNetworkState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.DimensionNetworkState.Count));
            TableRowCount.WithLabels("ClaimState").Set(SpacetimeService.Connections.Sum(c => c.Value.Db.ClaimState.Count)); //This should be global

            if (SpacetimeService.GlobalConnection != null)
            {
                TableRowCount.WithLabels("EmpireState").Set(SpacetimeService.GlobalConnection.Db.EmpireState.Count);
                TableRowCount.WithLabels("EmpireEmblemState").Set(SpacetimeService.GlobalConnection.Db.EmpireEmblemState.Count);
                TableRowCount.WithLabels("EmpireSettlementState").Set(SpacetimeService.GlobalConnection.Db.EmpireSettlementState.Count);
                TableRowCount.WithLabels("EmpireChunkState").Set(SpacetimeService.GlobalConnection.Db.EmpireChunkState.Count);
            }
        }
    }
}
