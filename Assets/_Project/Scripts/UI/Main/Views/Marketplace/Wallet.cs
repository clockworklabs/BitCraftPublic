using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class Wallet : RishElement<NoProps, WalletState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;

                Setup(InventoryState.GetByOwner(Player.LocalEntityId, 2));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            protected override Element Render() => SimpleContainer.Create(
                className: "marketplace-wallet",
                content: Div.Create(
                    className: new ClassName
                    {
                        "py-2",
                        "px-3"
                    },
                    children: HexcoinLabel.Create(value: State.value, labelHierarchy: HexcoinLabel.LabelHierarchy.H6)));

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != 2) return;

                Setup(newValue);
            }

            private void Setup(InventoryState state) => SetValue(state.QuantityOfItem(1));
        }

        [RishValueType]
        public struct WalletState
        {
            public int value;
        }
    }
}