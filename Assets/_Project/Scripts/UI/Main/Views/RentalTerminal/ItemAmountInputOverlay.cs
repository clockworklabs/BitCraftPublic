using System;
using RishUI;
using Roots;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    // TODO: Copy-paste of old Claim ItemAmountInputOverlay. We need to refactor RentalTerminal.
    public partial class ItemAmountInputOverlay : RishElement<ItemAmountOverlayProps>
    {
        protected override Element Render()
        {
            return Modal.Overlay.Create(
                className: Props.overlayClassName,
                border: RTLDetails.Simple(),
                content: Content.Create(props: Props));
        }

        public partial class Content : RishElement<ItemAmountOverlayProps, ItemAmountOverlayState>,
                                       IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                ChangeAmount(Math.Min(Props.maxAmount, (int)Props.numericInputStep));
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var itemInstance = Props.hideItem ? Element.Null : Props.itemIsCargo
                    ? CargoInstance.Create(id: Props.itemId, quantity: State.amount)
                    : ItemInstance.Create(id: Props.itemId, quantity: State.amount);

                return VStack.Create(
                    gap: 3,
                    className: new ClassName(Props.viewClassName) { "align-items-stretch", "text-center", },
                    children: new Children
                    {
                        H4.Create(text: Props.title),
                        Props.hideSlider
                            ? Element.Null
                            : RTL.Create(details: Props.rtlDetails, size: RTL.Size.S400),
                        Props.hideSlider
                            ? Element.Null
                            : Div.Create(
                                className: "align-self-center",
                                children: itemInstance),
                        NumericInput.Create(
                            value: State.amount,
                            step: (int)Props.numericInputStep,
                            range: new Vector2Int(0, Props.maxAmount),
                            showSlider: !Props.hideSlider,
                            onChange: ChangeAmount),

                        VStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Primary,
                                    label: Props.confirmLabel,
                                    disabled: State.amount <= 0,
                                    action: () => Props.confirmAmountAction(State.amount)),
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: Props.cancelLabel,
                                    action: Props.cancelAmountAction)
                            })
                    });
            }

            private void ChangeAmount(int amount) => SetAmount(Mathf.Clamp(amount, 0, Props.maxAmount));
        }
    }

    [RishValueType]
    public struct ItemAmountOverlayProps
    {
        public uint numericInputStep;
        public ClassName overlayClassName;

        public int itemId;
        public int maxAmount;
        public bool itemIsCargo;

        public RishString title;
        public RishString confirmLabel;
        public RishString cancelLabel;
        public RTLDetails rtlDetails;

        public Action<int> confirmAmountAction;
        public Action cancelAmountAction;
        public ClassName viewClassName;

        public bool hideSlider;
        public bool hideItem;
    }

    [RishValueType]
    public struct ItemAmountOverlayState
    {
        public int amount;
    }
}