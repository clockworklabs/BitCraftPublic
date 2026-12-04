using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SignModal
    {
        private partial class TextContent : RishElement<TextContentProps, TextContentState>, IPropsListener
        {
            private const int TextMaxLength = 140;

            void IPropsListener.PropsDidChange()
            {
                SetText(Props.text);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => SimpleContainer.Create(
                className: new ClassName
                {
                    "sign-text-container",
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
                                H4.Create(text: "Text"),
                                HStack.Create(
                                    gap: 2,
                                    children: new Children
                                    {
                                        !State.isEditing
                                            ? SimpleTooltip.Create(
                                                content: SmallButton.Create(
                                                    type: SmallButton.Type.Secondary,
                                                    icon: BasicIcons.Pencil,
                                                    disabled: !Props.canEdit,
                                                    action: OnEditClicked),
                                                title: !Props.canEdit ? "You do not have the required build permissions" : string.Empty)
                                            : Element.Null,
                                        State.isEditing
                                            ? SmallButton.Create(
                                                label: "Save",
                                                disabled: State.text.Length > TextMaxLength || Props.text == State.text,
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
                                value: State.text,
                                maxLength: TextMaxLength,
                                onChange: SetText)
                            : VScrollView.Create(className: "flex-grow-1", children: P.Create(text: State.text, skipI18N: true))
                    }));

            private void OnEditClicked() => SetIsEditing(true);

            private void OnSaveClicked()
            {
                Props.saveAction?.Invoke(State.text);

                OnCancelButtonClicked(); // Revert the changes and wait for a game-state update from the parent
            }

            private void OnCancelButtonClicked()
            {
                SetText(Props.text);
                SetIsEditing(false);
            }

            private void SetText(string v) => SetText((RishString)v);
        }
    }

    [RishValueType]
    public struct TextContentProps
    {
        public RishString text;
        public bool canEdit;

        [IgnoreComparison]
        public Action<RishString> saveAction;
    }

    [RishValueType]
    public struct TextContentState
    {
        public RishString text;
        public bool isEditing;
    }
}