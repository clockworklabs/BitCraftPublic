using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitCraft.MobMonitor
{
    internal static class Metrics
    {
        public static string InstanceName { get; private set; }

        public static readonly Prometheus.Gauge MobCount = Prometheus.Metrics.CreateGauge("bitcraft_mob_count", "Number of mobs.", ["monitor_instance", "mob_type"]);
        public static readonly Prometheus.Counter ReducerCalls = Prometheus.Metrics.CreateCounter("bitcraft_mob_reducers", "Number of reducer calls.", ["monitor_instance", "reducer"]);
        public static readonly Prometheus.Gauge SubscriptionTime = Prometheus.Metrics.CreateGauge("bitcraft_mob_subscription_time", "Subscription time.", ["monitor_instance"]);
        public static readonly Prometheus.Gauge TableRowCount = Prometheus.Metrics.CreateGauge("bitcraft_mob_table_row_count", "Number of entries in STDB tables.", ["monitor_instance", "table_name"]);

        public static void Init(int regionIndex)
        {
            InstanceName = $"Region {regionIndex}";

            int port;
            if (MobMonitorClient.MobMonitor.Arguments.PrometheusPort <= 0)
            {
                port = 12040 + (regionIndex - 1) * 2;
            }
            else
            {
                port = MobMonitorClient.MobMonitor.Arguments.PrometheusPort;
            }
            Console.WriteLine("Prometheus port: " + port);
            var server = new Prometheus.MetricServer(hostname: MobMonitorClient.MobMonitor.Arguments.PrometheusHostname, port: port);
            Prometheus.Metrics.SuppressDefaultMetrics();
            Prometheus.Metrics.DefaultRegistry.AddBeforeCollectCallback(OnBeforeSubmitMetrics);

            try
            {
                server.Start();
            }
            catch (Exception e)
            {
                Console.WriteLine($"[E] Failed to start metrics server: {e}");
            }
        }

        private static void OnBeforeSubmitMetrics()
        {
            foreach (var mob in MobMonitor.Instance.Mobs.Values.Select(m => (m as EnemyEntity)?.herdEntityId ?? 0).Where(m => m != 0).GroupBy(m => MobMonitor.Instance.Herds[m].enemyType))
            {
                MobCount.WithLabels([InstanceName, mob.Key.ToString()]).Set(mob.Count());
            }

            TableRowCount.WithLabels([InstanceName, "LocationState"]).Set(SpacetimeRegionService.Conn.Db.LocationState.Count);
            TableRowCount.WithLabels([InstanceName, "MobileEntityState"]).Set(SpacetimeRegionService.Conn.Db.MobileEntityState.Count);
            TableRowCount.WithLabels([InstanceName, "EnemyMobMonitorState"]).Set(SpacetimeRegionService.Conn.Db.EnemyMobMonitorState.Count);
            TableRowCount.WithLabels([InstanceName, "HerdState"]).Set(SpacetimeRegionService.Conn.Db.HerdState.Count);
            TableRowCount.WithLabels([InstanceName, "SignedInPlayerState"]).Set(SpacetimeRegionService.Conn.Db.SignedInPlayerState.Count);
            TableRowCount.WithLabels([InstanceName, "HealthState"]).Set(SpacetimeRegionService.Conn.Db.HealthState.Count);
            TableRowCount.WithLabels([InstanceName, "ActiveBuffState"]).Set(SpacetimeRegionService.Conn.Db.ActiveBuffState.Count);
            TableRowCount.WithLabels([InstanceName, "CharacterStatsState"]).Set(SpacetimeRegionService.Conn.Db.CharacterStatsState.Count);
            TableRowCount.WithLabels([InstanceName, "BuildingState"]).Set(SpacetimeRegionService.Conn.Db.BuildingState.Count);
            TableRowCount.WithLabels([InstanceName, "LightSourceState"]).Set(SpacetimeRegionService.Conn.Db.LightSourceState.Count);
            TableRowCount.WithLabels([InstanceName, "FootprintTileState"]).Set(SpacetimeRegionService.Conn.Db.FootprintTileState.Count);
            TableRowCount.WithLabels([InstanceName, "ThreatState"]).Set(SpacetimeRegionService.Conn.Db.ThreatState.Count);
            TableRowCount.WithLabels([InstanceName, "TerrainChunkState"]).Set(SpacetimeRegionService.Conn.Db.TerrainChunkState.Count);

            TableRowCount.WithLabels([InstanceName, "UserState"]).Set(SpacetimeGlobalService.Conn.Db.UserState.Count);
        }
    }
}
