using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnQuestCompleted : OnboardingEvent
    {
        public enum QuestCompletionMode
        {
            SingleQuest,
            AllQuestsInList,
            AnyQuestInList,
        }

        [SerializeField, HorizontalGroup]
        private QuestCompletionMode mode;

        [SerializeField, HorizontalGroup, ShowIf(nameof(mode), QuestCompletionMode.SingleQuest), HideLabel]
        private Quest quest;

        [SerializeField, HorizontalGroup, HideIf(nameof(mode), QuestCompletionMode.SingleQuest), HideLabel]
        private List<Quest> quests;

        public override string Description => "Triggers when the player completes a quest or quests.";

        public override void Activate()
        {
            base.Activate();

            // var state = SpacetimeService.conn.Db.OnboardingState.EntityId.Find(Player.LocalEntityId);
            // if (IsComplete(state))
            // {
            //     TriggerEvent();
            //     return;
            // }

            //SpacetimeService.conn.Db.OnboardingState.OnUpdate += OnboardingStateOnUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            //SpacetimeService.conn.Db.OnboardingState.OnUpdate -= OnboardingStateOnUpdate;
        }

        // public bool ReferencesQuestId(ushort id)
        // {
        //     if (mode == QuestCompletionMode.SingleQuest)
        //     {
        //         return quest.id == id;
        //     }
        //
        //     foreach (var q in quests)
        //     {
        //         if (q.id == id)
        //         {
        //             return true;
        //         }
        //     }
        //
        //     return false;
        // }
        //
        // private void OnboardingStateOnUpdate(EventContext dbEvent, Spacetime.OnboardingState oldvalue, Spacetime.OnboardingState newvalue)
        // {
        //     if (newvalue.EntityId != Player.LocalEntityId)
        //     {
        //         return;
        //     }
        //
        //     if (IsComplete(newvalue))
        //     {
        //         TriggerEvent();
        //     }
        // }
        //
        // private bool IsComplete(Spacetime.OnboardingState onboardingState)
        // {
        //     if (mode == QuestCompletionMode.SingleQuest)
        //     {
        //         return QuestRunner.Instance.IsQuestComplete(quest.id, onboardingState);
        //     }
        //
        //     if (mode == QuestCompletionMode.AllQuestsInList)
        //     {
        //         foreach (var q in quests)
        //         {
        //             if (!QuestRunner.Instance.IsQuestComplete(q.id, onboardingState))
        //             {
        //                 return false;
        //             }
        //         }
        //         return true;
        //     }
        //
        //     if (mode == QuestCompletionMode.AnyQuestInList)
        //     {
        //         foreach (var q in quests)
        //         {
        //             if (QuestRunner.Instance.IsQuestComplete(q.id, onboardingState))
        //             {
        //                 return true;
        //             }
        //         }
        //         return false;
        //     }
        //
        //     return false;
        // }
    }
}