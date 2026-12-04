using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ShopListing : RishElement<ShopListingProps>
    {
        public enum ButtonState { Normal, Hover, Pressed, Disabled, Loading }

        protected override Element Render()
        {
            var loading = !Props.requirementsContent.IsValid;
            if (loading)
            {
                return AbstractButton.Create(
                    isDisabled: true,
                    normal: Content.Create(state: ButtonState.Loading));
            }

            return AbstractButton.Create(
                isDisabled: Props.disabled,
                normal: Content.Create(
                    state: Props.selected ? ButtonState.Pressed : ButtonState.Normal,
                    isNPCStore: Props.isNPCStore,
                    shopStock: Props.shopStock,
                    shopTotal: Props.shopTotal,
                    offerName: Props.offerName,
                    offersContent: Props.offersContent,
                    requirementsContent: Props.requirementsContent,
                    extraRequirementsContent: Props.extraRequirementsContent),
                hovered: Content.Create(
                    state: Props.selected ? ButtonState.Pressed : ButtonState.Hover,
                    isNPCStore: Props.isNPCStore,
                    shopStock: Props.shopStock,
                    shopTotal: Props.shopTotal,
                    offerName: Props.offerName,
                    offersContent: Props.offersContent,
                    requirementsContent: Props.requirementsContent,
                    extraRequirementsContent: Props.extraRequirementsContent),
                pressed: Content.Create(
                    state: ButtonState.Pressed,
                    isNPCStore: Props.isNPCStore,
                    shopStock: Props.shopStock,
                    shopTotal: Props.shopTotal,
                    offerName: Props.offerName,
                    offersContent: Props.offersContent,
                    requirementsContent: Props.requirementsContent,
                    extraRequirementsContent: Props.extraRequirementsContent),
                disabled: Content.Create(
                    state: Props.renderDisabledAsNormal ? ButtonState.Normal : ButtonState.Disabled,
                    isNPCStore: Props.isNPCStore,
                    shopStock: Props.shopStock,
                    shopTotal: Props.shopTotal,
                    offerName: Props.offerName,
                    offersContent: Props.offersContent,
                    requirementsContent: Props.requirementsContent,
                    extraRequirementsContent: Props.extraRequirementsContent),
                action: OnAction);
        }

        private void OnAction() => Props.clickAction?.Invoke();
    }

    [RishValueType]
    public struct ShopListingProps
    {
        public bool disabled;
        public bool selected;
        public bool renderDisabledAsNormal;
        public RishString offerName;
        public Element requirementsContent;
        public Element offersContent;

        public bool isNPCStore;
        public int shopStock;
        public int shopTotal;
        public Element extraRequirementsContent;

        [IgnoreComparison]
        public Action clickAction;
    }
}