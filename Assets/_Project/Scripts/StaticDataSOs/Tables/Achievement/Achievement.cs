using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Achievement : StaticDataScriptableObject<AchievementDesc>
    {
        [RenameAssetField, StaticDataFilterable]
        public string achievementName;

        [TextArea]
        public string description;

        public List<Collectible> rewards;

        public int pointsReward;

        [FoldoutGroup("Requirements"), LabelText("Achievements")]
        public List<Achievement> achievementPrerequisites;

        [StaticDataFilterable, LabelText("Skill"), FoldoutGroup("Requirements")]
        public SkillAndLevel skillRequirement;

        [FoldoutGroup("Requirements")]
        public List<Resource> resourceDiscovery;

        [FoldoutGroup("Requirements")]
        public List<Crafting> craftDiscovery;

        [FoldoutGroup("Requirements")]
        public List<Cargo> cargoDiscovery;

        [FoldoutGroup("Requirements")]
        public List<Item> itemDiscovery;

        [FoldoutGroup("Requirements")]
        public float pctChunksDiscovered;

        [FoldoutGroup("Requirements")]
        public int chunksDiscovered;

        public override string DisplayName => achievementName;

        protected override AchievementDesc ToSats()
        {
            return new AchievementDesc
            {
                Id = id,
                Name = achievementName,
                Description = description,
                Requisites = achievementPrerequisites?.Select(x => x.id).ToList() ?? new List<int>(),
                SkillId = skillRequirement.SkillId,
                SkillLevel = skillRequirement.Level,
                ResourceDisc = resourceDiscovery?.Select(x => x.id).ToList() ?? new List<int>(),
                CraftingDisc = craftDiscovery?.Select(x => x.id).ToList() ?? new List<int>(),
                CargoDisc = cargoDiscovery?.Select(x => x.id).ToList() ?? new List<int>(),
                ItemDisc = itemDiscovery?.Select(x => x.id).ToList() ?? new List<int>(),
                CollectibleRewards = rewards?.Select(x => x.id).ToList() ?? new List<int>(),
                PointsReward = pointsReward,
                PctChunksDiscovered = pctChunksDiscovered,
                ChunksDiscovered = chunksDiscovered,
            };
        }

        public override Action<List<AchievementDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportAchievementDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_achievement_desc";
        }

        public override object GetPrimaryKey(AchievementDesc sat)
        {
            return sat.Id;
        }

    }
}







