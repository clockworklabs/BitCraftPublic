using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class QuestChain : StaticDataScriptableObject<QuestChainDesc>
    {
        public string QuestChainNameInternal;

        [StaticDataFilterable, HideIf(nameof(isHint))]
        public string QuestChainName;

        /// <summary>Shows in the quest journal's detailed view of a quest.</summary>
        [TextArea, HideIf(nameof(isHint))]
        public string description;

        /// <summary>Shows in the quest journal's quest list item view. Much shorter.</summary>
        [TextArea, HideIf(nameof(isHint))]
        public string shortDescription;

        [StaticDataFilterable, HideIf(nameof(isHint))]
        public GlobalPicker<QuestChainGroup> questGroup;

        [StaticDataFilterable]
        public bool isHint;

        [StaticDataFilterable]
        public bool isSecret;

        [StaticDataFilterable, HideIf(nameof(isHint))]
        [Tooltip("0 disables recommendations. Lower positive values are recommended first; equal values can be recommended together.")]
        public uint recommendedPriority;

        public override string DisplayName => QuestChainNameInternal;

        [SerializeReference, LabelText("Event"), BoxGroup("Core"), ShowIf(nameof(isHint))]
        public OnboardingEvent onboardingEvent;

        [field: SerializeField, ShowIf(nameof(isHint)), BoxGroup("Core")]
        public ShowHint HintPopup { get; private set; }

        [StaticDataFilterable, HideIf(nameof(isHint))]
        public bool unstartable;

        [HideIf(nameof(isHint))]
        public List<QuestChainRequirement> requirements;

        [HideIf(nameof(isHint))]
        public List<QuestChainReward> rewards;

        [HideIf(nameof(isHint))]
        public List<QuestChainReward> implicitRewards;

        [ListDrawerSettings(ListElementLabelName = "stageNameInternal", CustomAddFunction = nameof(GenerateNewQuestStage), CustomRemoveElementFunction = nameof(RemoveStage))]
        [HideIf(nameof(isHint)), InlineEditor, LabelWidth(400)]
        public List<QuestStage> questStages = new();

        public const int ReadyForHandInStageId = -1;

        public override object GetPrimaryKey(QuestChainDesc sat)
        {
            return sat.Id;
        }

        protected override QuestChainDesc ToSats()
        {
            RefreshQuestStageList();

            return new QuestChainDesc
            {
                Id = id,
                Name = (isHint ? QuestChainNameInternal : QuestChainName) ?? "",
                IsHint = isHint,
                Stages = questStages?.Select(s => s.id).ToList() ?? new List<int>(),
                Requirements = requirements?.Select(r => r.ToSats()).ToList() ?? new List<QuestRequirement>(),
                Rewards = rewards?.Select(r => r.ToSats()).ToList() ?? new List<QuestReward>(),
                ImplicitRewards = implicitRewards?.Select(r => r.ToSats()).ToList() ?? new List<QuestReward>(),
                Unstartable = unstartable,
                IsSecret = isSecret,
                RecommendedPriority = recommendedPriority,
            };
        }

        public override Action<List<QuestChainDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportQuestChainDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_quest_chain_desc";
        }

        public bool IsComplete()
        {
            var questStates = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId.Filter(Player.LocalEntityId);
            var state = questStates.FirstOrDefault(s => s.QuestChainDescId == id);
            return state != null && state.Completed;
        }

        /// <summary>
        /// Returns the stage with a certain ID. If the ID is invalid, returns the first stage. If the ID is -1, returns null since this quest is ready to be handed in.
        /// </summary>
        public QuestStage GetStageWithId(int stageId)
        {
            if (stageId == ReadyForHandInStageId)
            {
                return null;
            }
            return questStages.FirstOrDefault(st => st.id == stageId) ?? questStages[0];
        }

        /// <summary>
        /// Returns the QuestStageDesc IDs of only the Quest stages, and not the ActionSequence stages.
        /// </summary>
        public List<int> GetQuestStageIds()
        {
            return questStages.Where(st => st.type == QuestStage.Type.Quest).Select(st => st.id).ToList();
        }

        public float GetDistanceToMeetingRequirements()
        {
            if (requirements == null)
            {
                return 0;
            }

            var sum = 0.0f;
            foreach (var req in requirements)
            {
                sum += req.GetDistance();
            }
            return sum;
        }

        private QuestStage GenerateNewQuestStage()
        {
            var stage = CreateInstance<QuestStage>();
            stage.chain = this;
            stage.stageNameInternal = "New Stage";
            stage.SaveToFile();
            return stage;
        }

        private void RemoveStage(QuestStage stage)
        {
#if UNITY_EDITOR
            UnityEditor.AssetDatabase.DeleteAsset(UnityEditor.AssetDatabase.GetAssetPath(stage));
            RefreshQuestStageList();
#endif
        }

        private void RefreshQuestStageList()
        {
#if UNITY_EDITOR
            StaticDataCache<QuestStage>.Refresh();
            var trueStages = StaticDataCache<QuestStage>.Get().Where(s => s.chain == this).ToList();
            foreach (var stage in trueStages)
            {
                if (!questStages.Contains(stage))
                {
                    questStages.Add(stage);
                }
            }
            
            for (int i = questStages.Count - 1; i >= 0; i--)
            {
                var stage = questStages[i];
                if (!trueStages.Contains(stage))
                {
                    questStages.RemoveAt(i);
                }
            }
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        [OnInspectorInit]
        private void OnInspectorInit()
        {
            RefreshQuestStageList();
        }
    }
}