using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        public partial class ControlSchemeOverlay : RishElement<ControlSchemeOverlayProps, ControlSchemeOverlayState>
        {
            public enum ControlScheme
            {
                LeftClickToMove,
                LeftClickToInteract,
                WASD,
                Count,
            }

            protected override Element Render()
            {
                var controlSchemeOptions = new RishList<DropdownOption>();
                for (var i = 0; i < (int)ControlScheme.Count; i++)
                {
                    controlSchemeOptions.Add(GetText((ControlScheme)i));
                }

                return ConfirmationOverlay.Create(
                    className: "settings-overlay",
                    content: VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H4.Create(
                                className: "text-center",
                                text: Props.title),
                            P.Create(
                                className: "text-center",
                                text: Props.text),
                            Dropdown.Create(
                                placeholder: "Control Scheme",
                                options: controlSchemeOptions,
                                index: State.controlSchemeIndex,
                                action: SetControlSchemeIndex),
                        }),
                    irreversable: true,
                    confirmButtonDisabled: State.controlSchemeIndex == -1,
                    confirmAction: OnConfirm,
                    cancelAction: OnCancel);
            }

            private static string GetText(ControlScheme controlScheme) => controlScheme switch
            {
                ControlScheme.LeftClickToInteract => "Left click to Interact",
                ControlScheme.LeftClickToMove => "Left click to Move",
                ControlScheme.WASD => "WASD"
            };

            private void OnConfirm() => Props.confirmAction?.Invoke((ControlScheme)State.controlSchemeIndex);

            private void OnCancel() => Props.cancelAction?.Invoke();
        }


        [RishValueType]
        public struct ControlSchemeOverlayProps
        {
            public RishString title;
            public RishString text;

            [IgnoreComparison]
            public Action<ControlSchemeOverlay.ControlScheme> confirmAction;

            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct ControlSchemeOverlayState
        {
            public int controlSchemeIndex;

            [Default]
            private static ControlSchemeOverlayState Default => new()
            {
                controlSchemeIndex = -1
            };
        }
    }
}