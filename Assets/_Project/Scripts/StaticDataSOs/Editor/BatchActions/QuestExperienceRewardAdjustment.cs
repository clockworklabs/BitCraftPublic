#if ODIN_INSPECTOR
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class QuestExperienceRewardAdjustment : BatchAction
    {
        protected override string Description => "Adjusts the quest reward experience of all quests according to a factor of the level requirement. " +
                                                 "For example, if a quest requires level 60, and the reward factor is 0.1, then you will gain experience equal to " +
                                                 "10% of the experience required to get to level 61. This also rounds the reward to the nearest 100 for nice round numbers.";

        public float rewardFactor = 0.1f;
        public int minimumReward = 500;

        protected override void Execute()
        {
            var counter = 0;

            foreach (var chain in StaticDataCache<QuestChain>.Get())
            {
                var req = chain.requirements.FirstOrDefault(r => r.type == QuestChainRequirement.Type.Level);

                var expGain = Mathf.RoundToInt(ExperienceStack.ExperienceUntilNextLevel(req?.skillAndLevel.level ?? 0) * rewardFactor);
                expGain = Mathf.Max(minimumReward, expGain);
                expGain = (expGain / 100) * 100;

                var expRewards = chain.rewards?.Where(r => r.type == QuestChainReward.Type.Experience).ToList();
                if (expRewards != null && expRewards.Count > 0)
                {
                    foreach (var expReward in expRewards)
                    {
                        expReward.experience.experience = expGain;
                    }

                    EditorUtility.SetDirty(chain);
                    counter++;
                }
            }

            Debug.Log($"Done updating {counter} items.");
            AssetDatabase.SaveAssets();
        }
    }
}
#endif