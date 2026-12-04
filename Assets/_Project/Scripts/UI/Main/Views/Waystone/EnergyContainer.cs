using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class EnergyContainer : RishElement<NoProps, EnergyContainerState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate += OnTeleportationEnergyUpdate;

                Setup(TeleportationEnergyState.Get(Player.LocalEntityId));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate -= OnTeleportationEnergyUpdate;
            }

            protected override Element Render() => SimpleContainer.Create(
                className: new ClassName
                {
                    "waystone-header-container",
                    "justify-content-center",
                    "align-items-start",
                    "px-3"
                },
                content: IconLabel.Create(icon: BasicIcons.Teleport, iconSize: 3, label: $"{State.value}"));

            private void OnTeleportationEnergyUpdate(EventContext ctx, TeleportationEnergyState oldValue, TeleportationEnergyState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void Setup(TeleportationEnergyState state) => SetValue(Mathf.FloorToInt(state?.Energy ?? 0));
        }

        [RishValueType]
        public struct EnergyContainerState
        {
            public int value;
        }
    }
}