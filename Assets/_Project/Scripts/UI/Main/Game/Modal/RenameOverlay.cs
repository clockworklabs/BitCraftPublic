using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Modal
    {
        private partial class RenameOverlay : RishElement<RenameOverlayProps, RenameOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetTitle(Props.title);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: "rename-content",
                gap: 3,
                children: new Children
                {
                    Form.Create(
                        content: TextInput.Create(
                            value: State.title,
                            maxLength: Props.titleMaxLength ?? StringUtils.LENGTH_BUILDNIG_NICKNAME,
                            autoFocus: true,
                            updateOnEveryKeystroke: true,
                            invalid: State.title.IsEmpty,
                            onChange: SetTitle),
                        submitAction: OnFormSubmit),
                    VStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            SmallButton.Create(
                                action: Rename,
                                disabled: State.title.IsEmpty || Props.title == State.title,
                                label: "Rename"),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                action: Cancel,
                                label: "Cancel")
                        })
                });

            private void OnFormSubmit()
            {
                if (!State.title.IsEmpty && Props.title != State.title)
                {
                    Rename();
                }
            }

            private void Rename() => Props.renameAction?.Invoke(State.title);

            private void Cancel() => Props.cancelAction?.Invoke();

            private void SetTitle(string v) => SetTitle((RishString)v);
        }

        [RishValueType]
        public struct RenameOverlayProps
        {
            public RishString title;
            public int? titleMaxLength;

            [IgnoreComparison]
            public Action<string> renameAction;

            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct RenameOverlayState
        {
            public RishString title;
        }
    }
}