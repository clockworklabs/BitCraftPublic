using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class TeleportOverlay : RishElement<TeleportOverlayProps, TeleportOverlayState>, IMountingListener, IPropsListener
        {
            private WaystoneState Waystone { get; set; }
            
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate += OnTeleportationEnergyUpdate;
                
                Setup(TeleportationEnergyState.Get(Player.LocalEntityId));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate -= OnTeleportationEnergyUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Waystone = SharedState.GetWaystone(Props.entityId);
                Waystone.OnDirty += OnDirty;
                OnDirty();
            }
            void IPropsListener.PropsWillChange()
            {
                Waystone.OnDirty -= OnDirty;
            }

            protected override Element Render() => VStack.Create(
                gap: 3,
                children: new Children
                {
                    ExtraInfo.Create(entityId: Props.entityId),
                    HStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            SmallButton.Create(className: "flex-basis-50", action: Teleport, label: "Teleport", disabled: !State.canTeleport),
                            SmallButton.Create(className: "flex-basis-50", action: CloseOverlay, label: "Cancel", type: SmallButton.Type.Secondary)
                        })
                });

            private void Teleport()
            {
                CloseOverlay();
                Props.teleportAction?.Invoke();
            }
            private void CloseOverlay() => Props.closeOverlayAction?.Invoke();

            private void OnDirty()
            {
                SetEnergyCost(Waystone.TeleportCost);
            }
            
            private void OnTeleportationEnergyUpdate(EventContext ctx, TeleportationEnergyState oldValue, TeleportationEnergyState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }
            
            private void Setup(TeleportationEnergyState state) => SetPlayerEnergy(state?.Energy ?? 0);
        }

        [RishValueType]
        public struct TeleportOverlayProps
        {
            public ulong entityId;
            
            [IgnoreComparison]
            public Action teleportAction;
            [IgnoreComparison]
            public Action closeOverlayAction;
        }

        [RishValueType]
        public struct TeleportOverlayState
        {
            public int energyCost;
            public float playerEnergy;
            
            public bool canTeleport => energyCost < playerEnergy;
        }
    }
}