using System;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class OptionsModal
    {
        public partial class SettingsLogoutInsetOverlay : RishElement<SettingsLogoutInsetOverlayProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    className: new ClassName
                    {
                        "themed",
                        "text-azure",
                        "text-center",
                        "settings-w-600",
                        "settings-y-289"
                    },
                    gap: 3,
                    children: new Children
                    {
                        H4.Create(text: Props.title),
                        P.Create(text: Props.body),
                        VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(type: SmallButton.Type.Primary, label: Props.confirmButtonLabel, action: Confirm),
                                SmallButton.Create(type: SmallButton.Type.Secondary, label: Props.cancelButtonLabel, action: Cancel),
                            })
                    });
            }

            private void Confirm() => Props.onConfirm?.Invoke();
            private void Cancel() => Props.onCancel?.Invoke();
        }

        [RishValueType]
        public struct SettingsLogoutInsetOverlayProps
        {
            public RishString title;
            public RishString body;
            public RishString confirmButtonLabel;
            public RishString cancelButtonLabel;

            [IgnoreComparison]
            public Action onConfirm;

            [IgnoreComparison]
            public Action onCancel;
        }
    }
}