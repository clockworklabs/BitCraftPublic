using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.StaticData;

namespace BitCraft.Cheats
{
    public class QuestTab : CheatTab
    {
        private int selectedQuestIndex;
        private List<QuestChainDesc> activeQuests = new List<QuestChainDesc>();
        private QuestChainDesc quest;
        private QuestChain overrideQuest;

        public override void OnPlayMode(bool playMode) { }

        protected override void RenderHeader() { }

        protected override void RenderCheatArea(ulong playerId, bool isInteractable)
        {
            GUI.enabled = isInteractable;

            if (isInteractable)
            {
                activeQuests = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId.Filter(Player.LocalEntityId)
                    .Where(qcs => !qcs.Completed)
                    .Select(qcs => QuestChainDesc.Get(qcs.QuestChainDescId)).ToList();
                selectedQuestIndex = GUILayout.Toolbar(selectedQuestIndex, activeQuests.Select(q => q.Name).ToArray());

                if (selectedQuestIndex < 0 || selectedQuestIndex >= activeQuests.Count)
                {
                    selectedQuestIndex = 0;
                    quest = null;
                }
                else
                {
                    quest = activeQuests[selectedQuestIndex];
                }

                overrideQuest = (QuestChain)EditorGUILayout.ObjectField("Override Quest", overrideQuest, typeof(QuestChain), false);
                if (overrideQuest != null && QuestChainDesc.TryGet(overrideQuest.id, out var desc))
                {
                    quest = desc;
                }
            }

            if (GUILayout.Button("Skip Current Stage"))
            {
                if (quest != null)
                {
                    SpacetimeService.conn.Reducers.CheatQuestSkipStage(playerId, quest.Id);
                    overrideQuest = null;
                }
            }
            if (GUILayout.Button("Skip to Hand-In Stage"))
            {
                if (quest != null)
                {
                    SpacetimeService.conn.Reducers.CheatQuestAdvanceToHandin(playerId, quest.Id);
                    overrideQuest = null;
                }
            }
            if (GUILayout.Button("Skip Quest (Force Complete)"))
            {
                if (quest != null)
                {
                    SpacetimeService.conn.Reducers.CheatQuestSkip(playerId, quest.Id);
                    overrideQuest = null;
                }
            }
            if (GUILayout.Button("Restart Quest"))
            {
                if (quest != null)
                {
                    SpacetimeService.conn.Reducers.CheatQuestRestart(playerId, quest.Id);
                    overrideQuest = null;
                }
            }
            if (GUILayout.Button("Clear Quest Progress"))
            {
                if (quest != null)
                {
                    SpacetimeService.conn.Reducers.CheatQuestClear(playerId, quest.Id);
                    overrideQuest = null;
                }
            }
            GUI.enabled = true;
        }
    }
}