using System;
using System.Collections.Generic;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class QuestItemHandInConfirmationModal : RishElement<NoProps, QuestItemHandInConfirmationModalState>, IMountingListener
    {
        public const string Text = "In order to advance in this quest, the following items will be consumed:";

        void IMountingListener.ElementDidMount()
        {
            OnNpcDialogue.OnItemsConsumedWarning += ShowConfirmation;
            OnNpcDialogue.OnHideItemConsumedWarning += HideRequested;
        }

        void IMountingListener.ElementWillUnmount()
        {
            OnNpcDialogue.OnItemsConsumedWarning -= ShowConfirmation;
            OnNpcDialogue.OnHideItemConsumedWarning -= HideRequested;
        }

        protected override Element Render()
        {
            return Modal.Create(
                name: "onboarding-hint",
                size: Modal.Size.LG,
                guid: (ulong)ModalType.QuestItemHandInConfirmation,
                open: State.showing,
                title: "Confirmation",
                alwaysOnTop: true,
                content: VStack.Create(
                    gap: 4,
                    children: new Children
                    {
                        P.Create(text: Text, className: "text-center"),
                        ConsumedItems.Create(questStageId: State.questStageId),
                        HStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Primary,
                                    label: "OK",
                                    action: OkClicked),
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: "Cancel",
                                    action: CancelClicked)
                            })
                    }),
                closeAction: CancelClicked);
        }

        private void OkClicked()
        {
            State.Callback?.Invoke(true);
            SetShowing(false);
        }

        private void CancelClicked()
        {
            State.Callback?.Invoke(false);
            SetShowing(false);
        }

        private void ShowConfirmation(int questStageId, Action<bool> callback)
        {
            SetQuestStageId(questStageId);
            SetShowing(true);
            SetCallback(callback);
        }

        private void HideRequested()
        {
            SetShowing(false);
        }

        private partial class ConsumedItems : RishElement<ConsumedItemsProps>
        {
            protected override Element Render()
            {
                var consumedEntities = new Children();
                var stageDesc = QuestStageDesc.Get(Props.questStageId);

                foreach (var cond in stageDesc.CompletionConditions)
                {
                    switch (cond)
                    {
                        case CompletionCondition.ItemStack stackCond:
                            {
                                if (!stackCond.ItemStack_.IsConsumed)
                                {
                                    continue;
                                }

                                var stack = stackCond.ItemStack_.ItemStack;
                                switch (stack.ItemType)
                                {
                                    case ItemType.Item:
                                        consumedEntities.Add(ItemInstance.Create(
                                            id: stack.ItemId,
                                            quantity: stack.Quantity));
                                        break;
                                    case ItemType.Cargo:
                                        consumedEntities.Add(CargoInstance.Create(
                                            id: stack.ItemId,
                                            quantity: stack.Quantity));
                                        break;
                                    default:
                                        continue;
                                }
                                break;
                            }
                    }
                }

                return HStack.Create(gap: 1, children: consumedEntities, className: "justify-content-center");
            }
        }

        [RishValueType]
        public struct ConsumedItemsProps
        {
            public int questStageId;
        }
    }

    [RishValueType]
    public struct QuestItemHandInConfirmationModalState
    {
        public bool showing;
        public int questStageId;

        [IgnoreComparison]
        public Action<bool> Callback;
    }
}