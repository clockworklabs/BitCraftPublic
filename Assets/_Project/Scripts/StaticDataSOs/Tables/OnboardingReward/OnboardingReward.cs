using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class OnboardingReward : StaticDataScriptableObject<OnboardingRewardDesc>
    {
        public ushort tempId;

        [StaticDataFilterable, RenameAssetField]
        public string rewardName;

        public Onboarding.New.ActionSequence state;

        [ListDrawerSettings(ListElementLabelName = "ToString")]
        public List<Stack> rewards;

        public override string DisplayName => rewardName;
        protected override bool ShowIdInInspector => false;

        protected override OnboardingRewardDesc ToSats()
        {
            return new OnboardingRewardDesc
            {
                StateId = tempId,
                ItemStackRewards = rewards?.Select(s => s.ToSats()).ToList() ?? new List<ItemStack>()
            };
        }

        public override Action<List<OnboardingRewardDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportOnboardingRewardDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_onboarding_reward_desc";
        }

        public override object GetPrimaryKey(OnboardingRewardDesc sat)
        {
            return sat.StateId;
        }

    }
}