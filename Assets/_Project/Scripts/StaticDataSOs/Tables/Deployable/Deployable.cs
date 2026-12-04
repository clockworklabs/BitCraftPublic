using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class Deployable : StaticDataScriptableObject<DeployableDesc>
    {
        [StaticDataFilterable, RenameAssetField, FormerlySerializedAs("vehicleName")]
        public string deployableName;

        public Collectible deployFromCollectible;

        public float deployTime;

        public Pathfinding pathfinding;

        [StaticDataFilterable]
        public DeployableType deployableType;

        [StaticDataFilterable]
        public MovementType movementType;

        public bool canEnterPortals;

        public bool canAutoFollow;

        public MovementSpeed[] speed;

        public bool usePlayerSpeedModifier;

        public bool placeableOnLand;

        public int capacity;

        public int storage;

        public int stockpile;

        public int barter;

        public int itemSlotSize = 6000;

        public int cargoSlotSize;

        public string modelAddress;

        public bool allowDriverExtract;

        public bool allowPassengerExtract;

        public List<Buff.BuffStat> stats;

        public bool allowEmoteWhileDriver;

        public bool allowEmoteWhilePassenger;

        public bool allowHunting;

        [UnityEngine.Serialization.FormerlySerializedAs("playerAnimationsInVehicleSlots")]
        public List<PlayerDeployableAnimation> playerAnimationsInDeployableSlots;
        public override string DisplayName => deployableName;

        public int showForSecsAfterOwnerLogout;

        public float mountingRadius = 3.0f;

        public float radius = 0f;

        [StaticDataFilterable]
        public float affectedByWind;


        [StaticDataFilterable]
        public List<SkillAndExperienceGroup> experiencePerProgress;

        protected override DeployableDesc ToSats()
        {
            if (stats != null && stats.Any(b => b.statType == CharacterStatType.SprintMultiplier || b.statType == CharacterStatType.SprintStaminaDrain))
            {
                UnityEngine.Debug.LogError($"Deployable {deployableName} ({id}) has SprintMultiplier or SprintStaminaDrain stat");
            }
            return new DeployableDesc
            {
                Id = id,
                Name = deployableName,
                DeployFromCollectibleId = deployFromCollectible?.id ?? 0,
                DeployTime = deployTime,
                DeployableType = deployableType,
                MovementType = movementType,
                CanEnterPortals = canEnterPortals,
                CanAutoFollow = canAutoFollow,
                Speed = speed.Select(s => s.ToSats()).ToList(),
                UsePlayerSpeedModifier = usePlayerSpeedModifier,
                PlaceableOnLand = placeableOnLand,
                PlaceableInWater = true, // obsolete, using max water depth instead
                Capacity = capacity,
                Storage = storage,
                Stockpile = stockpile,
                Barter = barter,
                ItemSlotSize = itemSlotSize,
                CargoSlotSize = cargoSlotSize,
                ModelAddress = modelAddress,
                Stats = stats?.Select(s => s.ToSats()).ToList() ?? new List<CsvStatEntry>(),
                PlayerAnimationsInDeployableSlots = playerAnimationsInDeployableSlots.Cast<int>().ToList(),
                AllowDriverExtract = allowDriverExtract,
                AllowPassengerExtract = allowPassengerExtract,
                PathfindingId = pathfinding?.id ?? 0,
                ShowForSecsAfterOwnerLogout = showForSecsAfterOwnerLogout,
                AllowEmoteWhileDriver = allowEmoteWhileDriver,
                AllowEmoteWhilePassenger = allowEmoteWhilePassenger,
                AllowHunting = allowHunting,
                ExperiencePerProgress = experiencePerProgress != null ?
                    experiencePerProgress.Select(e => e.ToSats()).ToList() : new List<ExperienceStackF32>(),
                MountingRadius = mountingRadius,
                AffectedByWind = affectedByWind,
                Radius = radius,
            };
        }

        public override Action<List<DeployableDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportDeployableDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_deployable_desc";
        }

        public override object GetPrimaryKey(DeployableDesc sat)
        {
            return sat.Id;
        }

    }
}