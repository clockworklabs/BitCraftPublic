using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ShopInventoryOverlay : RishElement<ShopInventoryProps>
    {
        protected override Element Render()
        {
            return Modal.Overlay.Create(
                className: "m-n4",
                border: RTLDetails.Simple(),
                content: ShopInventoryView.Create(props: Props));
        }
    }

    [RishValueType]
    public struct ShopInventoryProps
    {
        public ulong orderEntityId;
        public ShopInventoryContext context;

        public Action cancelAction;
        public Action<int> addActionItem;
        public Action<int> addActionCargo;
        public Action<int> itemSelected;
        public Action<int> cargoSelected;
    }

    public enum ShopInventoryContext
    {
        Offer = 1,
        Required = 2,
    }
}