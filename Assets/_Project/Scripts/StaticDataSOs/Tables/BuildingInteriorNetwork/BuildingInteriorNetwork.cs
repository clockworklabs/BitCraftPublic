using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class BuildingInteriorNetwork : StaticDataScriptableObject<InteriorNetworkDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;

        public DimensionType dimensionType;

        [Unit(Units.Second)]
        public uint triggerCollapseTime;

        [Unit(Units.Second)]
        public uint respawnTime;

        public bool startCollapsing;

        [LabelText("Destroy Building On Collapse")]
        public bool destroyBuildingOnCollapse;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";

        protected override InteriorNetworkDesc ToSats()
        {
            return new InteriorNetworkDesc
            {
                BuildingId = building.id,
                DimensionType = dimensionType,
                TriggerCollapseTime = triggerCollapseTime,
                RespawnTime = respawnTime,
                ChildInteriorInstances = GetAllChildInteriorInstances(),
                StartCollapsing = startCollapsing,
                DestroyBuildingOnCollapse = destroyBuildingOnCollapse,
            };
        }

        public override Action<List<InteriorNetworkDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorNetworkDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_network_desc";
        }

        private List<int> GetAllChildInteriorInstances()
        {
            var openDimensions = StaticDataCache<BuildingPortal>.Get()
                .Where(p => p.building == building)
                .SelectMany(p => StaticDataCache<PortalConnection>.Get().Where(conn => conn.entranceBuildingPortal == p))
                .Select(conn => conn.exitSpawnedPortal.interiorInstance)
                .ToList();

            var closedDimensions = new List<InteriorInstance>();
            while (openDimensions.Count > 0)
            {
                var dim = openDimensions[0];
                openDimensions.RemoveAt(0);
                closedDimensions.Add(dim);

                var uniqueConnectedInteriorInstances = StaticDataCache<InteriorSpawn>.Get()
                    .Where(sp =>
                        sp.interiorInstance == dim && sp.spawnType == InteriorSpawnType.Building)
                    .SelectMany(sp =>
                    {
                        var portals = StaticDataCache<BuildingPortal>.Get()
                            .Where(p => p.building == sp.building);
                        var conns = StaticDataCache<PortalConnection>.Get()
                            .Where(conn => conn.exitSpawnedPortal != null)
                            .Where(conn => conn.entranceSpawnedPortal == sp || conn.exitSpawnedPortal == sp)
                            .Where(conn => portals.Contains(conn.entranceBuildingPortal));
                        return conns.Select(conn => conn.exitSpawnedPortal.interiorInstance);
                    })
                    .Where(inst => !closedDimensions.Contains(inst) && !openDimensions.Contains(inst));

                openDimensions.AddRange(uniqueConnectedInteriorInstances);
            }

            return closedDimensions.Select(d => d.id).ToList();
        }

        public override object GetPrimaryKey(InteriorNetworkDesc sat)
        {
            return sat.BuildingId;
        }

    }
}