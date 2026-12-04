using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class InteriorSpawn : StaticDataScriptableObject<InteriorSpawnDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string spawnName;

        [Required, StaticDataFilterable]
        public InteriorInstance interiorInstance;

        public XZ spawnOffset;

        public int direction;

        public bool respawn;

        public bool collapseTrigger;

        [LabelText("Spawn"), HorizontalGroup("Spawn"), StaticDataFilterable]
        public BitCraft.Spacetime.InteriorSpawnType spawnType;

        [HorizontalGroup("Spawn"), HideLabel]
        [ShowIf(nameof(spawnType), InteriorSpawnType.Traveler)]
        public NpcType travelerType;

        [HorizontalGroup("Spawn")]
        [ShowIf(nameof(spawnType), InteriorSpawnType.Traveler)]
        public Building ruins;

        [HorizontalGroup("Spawn")]
        [ShowIf(nameof(spawnType), InteriorSpawnType.Chest)]
        public List<LootChest> chests;

        [HorizontalGroup("Spawn")]
        [ShowIf(nameof(spawnType), InteriorSpawnType.Paving)]
        public Paving paving;

        [HorizontalGroup("Spawn"), HideLabel]
        [ShowIf(nameof(spawnType), InteriorSpawnType.Building)]
        public Building building;

        [HorizontalGroup("Spawn"), HideLabel]
        [ShowIf(nameof(spawnType), InteriorSpawnType.Resource)]
        public ResourceClump resource;

        [HorizontalGroup("Spawn"), HideLabel]
        [ShowIf(nameof(spawnType), InteriorSpawnType.InteriorSpawnRandomGroup)]
        public InteriorSpawnRandomGroup randomGroup;

        [HorizontalGroup("Spawn"), HideLabel]
        [ShowIf(nameof(spawnType), InteriorSpawnType.Enemy)]
        public EnemyAI enemyType;

        public override string DisplayName => spawnName;

        public HexDirection hexDirection
        {
            get
            {
                return (HexDirection)this.direction;
            }
            set
            {
                this.direction = (int)value;
            }
        }

        protected override InteriorSpawnDesc ToSats()
        {
            var oc = GetAdjustedCoords();

            return new InteriorSpawnDesc
            {
                Id = id,
                Name = spawnName,
                InteriorInstanceId = interiorInstance.id,
                SpawnX = oc.X,
                SpawnZ = oc.Z,
                Direction = direction,
                SpawnType = spawnType,
                BuildingId = building != null ? building.id : 0,
                PavingId = paving != null ? paving.id : 0,
                LootChests = chests?.Select(c => c.id).ToList() ?? new List<int>(),
                ResourceClumpId = resource != null ? resource.id : 0,
                EnemyType = EnemyType.None,
                TravelerType = travelerType,
                TravelerRuinEntityId = ruins != null ? ruins.id : (spawnType == InteriorSpawnType.Enemy ? enemyType.id : 0),
                Respawn = respawn,
                CollapseTrigger = collapseTrigger,
                InteriorSpawnRandomGroupId = randomGroup != null ? randomGroup.id : 0
            };
        }

        public override Action<List<InteriorSpawnDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorSpawnDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_spawn_desc";
        }

        // This post-processing on InteriorShape used to happen on the server, and has been replicated here.
        private OffsetCoordinates GetAdjustedCoords()
        {
            var oc = spawnOffset.ToOffsetCoords();
            var minZ = interiorInstance.shape.AllToSats().First().MinZ;
            if ((minZ % 2 != 0 && oc.Z > 0) || (minZ % 2 == 0 && oc.Z < 0))
            {
                oc.X += oc.Z % 2;
            }

            return oc;
        }

        public string GetDisplayName()
        {
            if (building != null) return building.DisplayName;
            if (resource != null) return resource.DisplayName;
            if (randomGroup != null) return randomGroup.DisplayName;
            if (chests != null && chests.Any()) return chests[0].DisplayName;

            if (travelerType != NpcType.None) return travelerType.ToString();
            if (ruins != null) return ruins.DisplayName;

            return DisplayName;
        }

        public string GetTypeName()
        {
            if (building != null) return "Building";
            if (resource != null) return "Resource";
            if (randomGroup != null) return "Random Resource Group";
            if (chests != null && chests.Any()) return "Chest";

            if (travelerType != NpcType.None) return "Traveler";
            if (ruins != null) return "Ruins";

            return "Unknown";
        }

        public override object GetPrimaryKey(InteriorSpawnDesc sat)
        {
            return sat.Id;
        }

    }
}
