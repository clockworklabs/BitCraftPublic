using BitCraft.Spacetime;
using RishUI;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class EncumbranceContainer : RishElement<NoProps, EncumbranceContainerState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;

                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.MainInventoryIndex));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
            }

            protected override Element Render() => SimpleTooltip.Create(
                content: SimpleContainer.Create(
                    className: new ClassName
                    {
                        "waystone-header-container",
                        "justify-content-center",
                        "align-items-start",
                        "px-3"
                    },
                    content: IconLabel.Create(icon: BasicIcons.Weight, iconSize: 3, label: $"{{0}}x|~{State.value:0.##}")),
                title: "Encumbrance",
                text: "Teleportation costs to other regions increase with the fullness of your inventory. Travel within your current region has no inventory surcharge.");

            private void InventoryState_OnUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void Setup(InventoryState state)
            {
                float value;
                if (state == null)
                {
                    value = 1;
                }
                else
                {
                    var allPockets = state.Pockets;
                    var filledPocketsCount = allPockets.Count(p => p.Contents != null && p.Contents.Quantity > 0);
                    var proportion = (float)filledPocketsCount / allPockets.Count;

                    var parameters = SpacetimeService.conn.Db.ParametersDesc.Version.Find(0);
                    var fullMultiplier = parameters.TeleportationFullInventoryMultiplier;

                    var cost = 1f + proportion * (fullMultiplier - 1f);

                    value = cost;
                }

                SetValue(value);
            }
        }

        [RishValueType]
        public struct EncumbranceContainerState
        {
            public float value;
        }
    }
}