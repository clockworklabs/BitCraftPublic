using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class DirectiveMessageContent : RishElement<DirectiveMessageContentProps, DirectiveMessageContentState>, IPropsListener
        {
            private const int MessageMaxLength = 320;
            private uint _timerId;

            void IPropsListener.PropsDidChange()
            {
                SetMessage(Props.message);
                SetSecondsSinceLastUpdate(null);

                Timer.ClearInterval(_timerId);
                if (!Props.messageTimestamp.HasValue)
                {
                    return;
                }

                OnTimerTick();
                _timerId = Timer.SetInterval(Interval.Second, OnTimerTick);
            }

            void IPropsListener.PropsWillChange()
            {
                Timer.ClearInterval(_timerId);
            }

            protected override Element Render() => SimpleContainer.Create(
                className: new ClassName
                {
                    "p-4",
                    "flex-grow-1"
                },
                content: VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: new ClassName
                            {
                                "justify-content-between",
                                "align-items-center"
                            },
                            gap: 3,
                            children: new Children
                            {
                                H4.Create(text: "Directive Message"),
                                P.Create(
                                    className: "flex-grow-1",
                                    text: State.secondsSinceLastUpdate.HasValue ? $"Last updated {{0}} ago|~{TimeFormat.Short(State.secondsSinceLastUpdate.Value, false)}" : string.Empty),
                                HStack.Create(
                                    gap: 2,
                                    children: new Children
                                    {
                                        !State.isEditing
                                            ? SmallButton.Create(
                                                type: SmallButton.Type.Secondary,
                                                icon: BasicIcons.Pencil,
                                                disabled: !Props.localPlayerRank.HasValue || !Global.EmpireRankState.IsEmperorRank(Props.localPlayerRank.Value),
                                                action: OnEditClicked)
                                            : Element.Null,
                                        State.isEditing
                                            ? SmallButton.Create(
                                                label: "Save",
                                                disabled: State.message.Length > MessageMaxLength || Props.message == State.message,
                                                action: OnSaveClicked)
                                            : Element.Null,
                                        State.isEditing
                                            ? SmallButton.Create(
                                                type: SmallButton.Type.Secondary,
                                                label: "Cancel",
                                                action: OnCancelButtonClicked)
                                            : Element.Null
                                    }
                                )
                            }),
                        State.isEditing
                            ? TextArea.Create(
                                className: "flex-grow-1",
                                value: State.message,
                                maxLength: MessageMaxLength,
                                onChange: SetMessage)
                            : VScrollView.Create(className: "flex-grow-1", children: P.Create(text: State.message, skipI18N: true))
                    }));

            private void SetMessage(string v) => SetMessage((RishString)v);

            private void OnEditClicked() => SetIsEditing(true);

            private void OnSaveClicked()
            {
                Props.saveAction?.Invoke(State.message);

                OnCancelButtonClicked(); // Revert the changes and wait for a game-state update from the parent
            }

            private void OnCancelButtonClicked()
            {
                SetMessage(Props.message);
                SetSecondsSinceLastUpdate(null);
                SetIsEditing(false);
            }

            private void OnTimerTick() => SetSecondsSinceLastUpdate((ServerTime.CurrentTime - (long)(Props.messageTimestamp.Value / 1000)) / 1000);
        }

        [RishValueType]
        public struct DirectiveMessageContentProps
        {
            public byte? localPlayerRank;
            public RishString message;
            public ulong? messageTimestamp;

            [IgnoreComparison]
            public Action<RishString> saveAction;
        }

        [RishValueType]
        public struct DirectiveMessageContentState
        {
            public RishString message;
            public float? secondsSinceLastUpdate;
            public bool isEditing;
        }
    }
}