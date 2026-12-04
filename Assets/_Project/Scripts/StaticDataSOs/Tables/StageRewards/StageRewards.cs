using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class StageRewards : StaticDataScriptableObject<StageRewardsDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string rewardName;

        [Required]
        public QuestChain questChain;

        [ListDrawerSettings(ListElementLabelName = "ToString")]
        public List<Stack> rewards;

        public override string DisplayName => rewardName;

        protected override StageRewardsDesc ToSats()
        {
            return new StageRewardsDesc
            {
                Id = id,
                ChainDescId = questChain.id,
                Rewards = rewards?.Select(s => s.ToSats()).ToList() ?? new List<ItemStack>()
            };
        }

        public override Action<List<StageRewardsDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportStageRewardsDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_stage_rewards_desc";
        }

        public override object GetPrimaryKey(StageRewardsDesc sat)
        {
            return sat.Id;
        }

    }
}