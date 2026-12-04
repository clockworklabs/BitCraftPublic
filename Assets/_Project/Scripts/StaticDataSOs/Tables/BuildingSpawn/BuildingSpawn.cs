using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class BuildingSpawn : StaticDataScriptableObject<BuildingSpawnDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;

        [InlineProperty]
        public XZ spawnOffset;

        public int direction;

        [LabelText("Spawn"), HorizontalGroup("Spawn"), StaticDataFilterable]
        public BuildingSpawnType type;

        [HorizontalGroup("Spawn"), HideLabel]
        [ShowIf(nameof(type), BuildingSpawnType.StationaryNpc)]
        public NpcType travelerType;

        [HorizontalGroup("Spawn"), HideLabel]
        [ShowIf(nameof(type), BuildingSpawnType.Enemy)]
        public EnemyType enemyType;

        [StaticDataFilterable]
        public List<int> spawnIds;

        [BoxGroup("Respawn Delay"), LabelText("Min"), Unit(Units.Second)]
        public int respawnDelayMin;

        [BoxGroup("Respawn Delay"), LabelText("Max"), Unit(Units.Second)]
        public int respawnDelayMax;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";

        protected override BuildingSpawnDesc ToSats()
        {
            return new BuildingSpawnDesc
            {
                Id = id,
                BuildingId = building.id,
                X = spawnOffset.x,
                Z = spawnOffset.z,
                Direction = direction,
                SpawnType = type,
                SpawnIds = spawnIds ?? new List<int>(),
                RespawnTimeMin = respawnDelayMin,
                RespawnTimeMax = respawnDelayMax,
                TravelerType = travelerType,
                EnemyType = enemyType,
            };
        }

        public override Action<List<BuildingSpawnDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingSpawnDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_spawn_desc";
        }

        public override object GetPrimaryKey(BuildingSpawnDesc sat)
        {
            return sat.Id;
        }

    }
}
