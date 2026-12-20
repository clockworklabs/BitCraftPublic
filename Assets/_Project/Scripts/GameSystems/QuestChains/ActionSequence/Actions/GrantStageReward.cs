using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Onboarding.New
{
    public class GrantStageReward : AtomicAction
    {
        [SerializeField, ValueDropdown("GetAvailableRewards")]
        private StageRewards reward;

        public int RewardId => reward != null ? reward.id : 0;

        public override string Description => "Grants the player a reward in the middle of this chain. The player can never receive the same reward more than once. " +
                                              "Note that the quest chain listed in the reward has to be this quest chain.";

        public override void Execute()
        {
            if (reward != null)
            {
                SpacetimeService.conn.Reducers.RequestStageReward(reward.id);
            }

            Done();
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
        }

        public override void Cleanup()
        {
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        private IEnumerable GetAvailableRewards(InspectorProperty prop)
        {
            var actionSequence = prop.SerializationRoot.ValueEntry?.WeakSmartValue as ActionSequence;
            if (actionSequence == null)
            {
                return null;
            }

            StaticDataCache<QuestStage>.Refresh();
            var chains = StaticDataCache<QuestStage>.Get()
                .Where(stage => stage.type == QuestStage.Type.ActionSequence && stage.actionSequence == actionSequence)
                .Select(stage => stage.chain);
            
            StaticDataCache<StageRewards>.Refresh();
            return StaticDataCache<StageRewards>.Get()
                .Where(r => chains.Any(ch => r.questChain == ch));
        }
#endif
    }
}