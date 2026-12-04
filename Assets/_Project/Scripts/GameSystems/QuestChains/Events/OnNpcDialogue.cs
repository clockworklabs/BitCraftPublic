using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using UnityEngine;
using Stack = BitCraft.StaticData.Stack;

namespace BitCraft.Onboarding.New
{
    public static class NpcQuestDialogOptions
    {
        public struct DialogOption
        {
            public OnNpcDialogue Source;
            public DialogueSource Npc;
            public string QuestName;
            public Func<bool> IsEnabled;
            public Action OnClicked;
        }

        public static List<DialogOption> Options = new();
    }

    public class OnNpcDialogue : OnboardingEvent
    {
        [SerializeField]
        private DialogueSource npc;

        [SerializeField]
        private List<Stack> items;

        public static event Action<int, Action<bool>> OnItemsConsumedWarning;
        public static event Action OnHideItemConsumedWarning;

        public override string Description =>
            $"Triggers when the player initiates a dialogue with a traveler. Leave it as {(DialogueSource)default} for any traveler. " +
            $"Can optionally also require the player to have certain items in their inventory first.";

        public override void Activate()
        {
            base.Activate();

            if (QuestChain != null)
            {
                NpcQuestDialogOptions.Options.Add(new NpcQuestDialogOptions.DialogOption
                {
                    Source = this,
                    Npc = npc,
                    QuestName = QuestChain.QuestChainName,
                    OnClicked = ClickedQuestDialogueOption,
                    IsEnabled = PlayerHasRequiredItems
                });
            }
            else
            {
                TravelerEntity.OnDialogueStarted += OnDialogueStarted;
            }
        }

        private void ClickedQuestDialogueOption()
        {
            if (StageWillConsumeItems())
            {
                OnItemsConsumedWarning?.Invoke(QuestStage.id, OnConfirmation);
            }
            else
            {
                OnDialogueStarted(npc);
            }
        }

        private void OnConfirmation(bool ok)
        {
            if (ok)
            {
                OnDialogueStarted(npc);
            }
        }

        public override void Deactivate()
        {
            base.Deactivate();
            OnHideItemConsumedWarning?.Invoke();

            if (QuestChain != null)
            {
                for (int i = NpcQuestDialogOptions.Options.Count - 1; i >= 0; i--)
                {
                    if (NpcQuestDialogOptions.Options[i].Source == this)
                    {
                        NpcQuestDialogOptions.Options.RemoveAt(i);
                    }
                }
            }
            else
            {
                TravelerEntity.OnDialogueStarted -= OnDialogueStarted;
            }
        }

        private void OnDialogueStarted(DialogueSource src)
        {
            if (npc != default && src != npc)
            {
                return;
            }

            if (!PlayerHasRequiredItems())
            {
                return;
            }

            TriggerEvent();
        }

        private bool PlayerHasRequiredItems()
        {
            if (items is { Count: > 0 })
            {
                return InventoryState.HasInInventoryOrNearbyDeployableInventories(Player.Local,
                    items.Select(i => i.ToSats()));
            }
            return true;
        }

        private bool StageWillConsumeItems()
        {
            if (QuestStage == null)
            {
                return false;
            }

            var stageDesc = QuestStageDesc.Get(QuestStage.id);
            foreach (var cond in stageDesc.CompletionConditions)
            {
                if (cond is CompletionCondition.ItemStack { ItemStack_: { IsConsumed: true } })
                {
                    return true;
                }
            }

            return false;
        }
    }
}