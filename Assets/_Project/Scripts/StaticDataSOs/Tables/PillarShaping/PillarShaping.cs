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
    public class PillarShaping : StaticDataScriptableObject<PillarShapingDesc>, InteriorToolAsset
    {
        [StaticDataFilterable, RenameAssetField]
        public string pillarShapingName;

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

        public int fullDiscoveryScore;

        [Unit(Units.Second)]
        public float duration;

        public string prefabAddress;

        public string iconAddress;

        public override string DisplayName => pillarShapingName;

        public int Id => this.id;

        public string iconAssetName => this.iconAddress;

        public string prefabAssetName => this.prefabAddress;

        protected override PillarShapingDesc ToSats()
        {
            var firstCargo = input?.Cast<InputStack?>().FirstOrDefault(s => s is { type: ItemType.Cargo });
            var cargoFound = firstCargo.HasValue;
            var cargoId = cargoFound ? firstCargo.Value.cargo.id : 0;
            var cargoDiscoveryScore = cargoFound ? firstCargo.Value.discoveryScore : 0;

            return new PillarShapingDesc
            {
                Id = id,
                Name = pillarShapingName,
                ConsumedItemStacks = input?.Where(s => s.type == ItemType.Item)
                    .Select(s => s.ToSats()).ToList() ?? new List<InputItemStack>(),
                InputCargoId = cargoId,
                InputCargoDiscoveryScore = cargoDiscoveryScore,
                ExperiencePerProgress = experiencePerProgress != null ?
                    experiencePerProgress.Select(e => e.ToSats()).ToList() : new List<ExperienceStackF32>(),
                DiscoveryTriggers = discoveryTriggers?.Select(s => s.id).ToList() ?? new List<int>(),
                RequiredKnowledges = requiredKnowledges?.Select(s => s.id).ToList() ?? new List<int>(),
                FullDiscoveryScore = fullDiscoveryScore,
                Duration = duration,
                PrefabAddress = prefabAddress,
                Tier = tier,
                IconAddress = iconAddress,
                Description = description
            };
        }

        public override Action<List<PillarShapingDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPillarShapingDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_pillar_shaping_desc";
        }

        public override object GetPrimaryKey(PillarShapingDesc sat)
        {
            return sat.Id;
        }

    }
}