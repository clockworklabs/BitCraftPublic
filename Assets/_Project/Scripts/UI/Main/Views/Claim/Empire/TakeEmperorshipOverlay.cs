using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public partial class TakeEmperorshipOverlay : RishElement<TakeEmperorshipOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-overlay",
                    "text-center"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Take control"),
                    P.Create(text: $"Are you sure you want to take control of the empire? This will make you the new emperor of {{0}}.|~{Props.empireName}"),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                label: "Take control",
                                action: OnTakeControlButtonClicked,
                                irreversible: true),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Close)
                        })
                });

            private void OnTakeControlButtonClicked()
            {
                RequestManager.Shared.EmpireTakeEmperorship();
                Close();
            }

            private void Close() => Props.closeAction?.Invoke();
        }

        [RishValueType]
        public struct TakeEmperorshipOverlayProps
        {
            public RishString empireName;

            [IgnoreComparison]
            public Action closeAction;
        }
    }
}