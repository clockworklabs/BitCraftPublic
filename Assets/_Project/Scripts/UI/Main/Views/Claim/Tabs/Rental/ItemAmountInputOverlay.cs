using System;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        public partial class ItemAmountInputOverlay : RishElement<ItemAmountOverlayProps, ItemAmountOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetAmount(Math.Min(Props.maxAmount, 1));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                gap: 3,
                className: new ClassName
                {
                    "claim-overlay",
                    "align-items-stretch",
                    "text-center"
                },
                children: new Children
                {
                    H4.Create(text: Props.title),
                    RTL.Create(details: RTLDetails.Simple(), size: RTL.Size.S400),
                    Div.Create(
                        className: "align-self-center",
                        children: ItemInstance.Create(
                            id: 1,
                            quantity: State.amount)),
                    NumericInput.Create(
                        value: State.amount,
                        step: 1,
                        range: new Vector2Int(0, Props.maxAmount),
                        showSlider: true,
                        onChange: SetAmount),

                    VStack.Create(
                        gap: 2,
                        className: "w-100",
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Primary,
                                label: Props.title,
                                disabled: State.amount <= 0,
                                action: Confirm),
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Cancel)
                        })
                });

            private void Confirm()
            {
                Props.submitAction?.Invoke(State.amount);

                Cancel();
            }
            private void Cancel() => Props.cancelAction?.Invoke();

            private void SetAmount(int amount) => RishSetAmount(Mathf.Clamp(amount, 0, Props.maxAmount));
        }

        [RishValueType]
        public struct ItemAmountOverlayProps
        {
            public int maxAmount;
            public RishString title;

            [IgnoreComparison]
            public Action<int> submitAction;
            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct ItemAmountOverlayState
        {
            public int amount;
        }
    }
}