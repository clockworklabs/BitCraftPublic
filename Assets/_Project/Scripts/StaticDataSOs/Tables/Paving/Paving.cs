using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class Paving : StaticDataScriptableObject<PavingTileDesc>, InteriorToolAsset
    {
        [StaticDataFilterable, RenameAssetField]
        public string pavingName;

        [TextArea]
        public string description;

        [StaticDataFilterable]
        public int tier;

        [InfoBox("The server only supports a single cargo input, any extra cargo gets ignored.")]
        public List<InputStack> input;

        [StaticDataFilterable]
        public List<SkillAndExperienceGroup> experiencePerProgress;

        public List<SecondaryKnowledge> discoveryTriggers;

        public List<SecondaryKnowledge> requiredKnowledges;

        public List<Buff.BuffStat> stats;

        public int fullDiscoveryScore;

        [Unit(Units.Second)]
        public float pavingDuration;

        public string prefabAddress;

        public string iconAddress;

        public override string DisplayName => pavingName;

        public int Id => this.id;

        public string iconAssetName => this.iconAddress;

        public string prefabAssetName => this.prefabAddress;

        protected override PavingTileDesc ToSats()
        {
            if (stats != null && stats.Any(b => b.statType == CharacterStatType.SprintMultiplier || b.statType == CharacterStatType.SprintStaminaDrain))
            {
                UnityEngine.Debug.LogError($"Paving {pavingName} ({id}) has SprintMultiplier or SprintStaminaDrain stat");
            }

            var firstCargo = input?.Cast<InputStack?>().FirstOrDefault(s => s is { type: ItemType.Cargo });
            var cargoFound = firstCargo.HasValue;
            var cargoId = cargoFound ? firstCargo.Value.cargo.id : 0;
            var cargoDiscoveryScore = cargoFound ? firstCargo.Value.discoveryScore : 0;

            return new PavingTileDesc
            {
                Id = id,
                Name = pavingName,
                ConsumedItemStacks = input?.Where(s => s.type == ItemType.Item)
                    .Select(s => s.ToSats()).ToList() ?? new List<InputItemStack>(),
                InputCargoId = cargoId,
                InputCargoDiscoveryScore = cargoDiscoveryScore,
                ExperiencePerProgress = experiencePerProgress != null ?
                    experiencePerProgress.Select(e => e.ToSats()).ToList() : new List<ExperienceStackF32>(),
                DiscoveryTriggers = discoveryTriggers?.Select(s => s.id).ToList() ?? new List<int>(),
                RequiredKnowledges = requiredKnowledges?.Select(s => s.id).ToList() ?? new List<int>(),
                FullDiscoveryScore = fullDiscoveryScore,
                PavingDuration = pavingDuration,
                PrefabAddress = prefabAddress,
                Tier = tier,
                StatEffects = stats?.Select(s => s.ToSats()).ToList() ?? new List<CsvStatEntry>(),
                IconAddress = iconAddress,
                Description = description
            };
        }

        public override Action<List<PavingTileDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPavingTileDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_paving_tile_desc";
        }

        public override object GetPrimaryKey(PavingTileDesc sat)
        {
            return sat.Id;
        }

    }
}