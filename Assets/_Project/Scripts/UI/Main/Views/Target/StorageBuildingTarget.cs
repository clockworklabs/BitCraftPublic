using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class StorageBuildingTarget : RishElement<StorageBuildingTargetProps, StorageBuildingTargetState>, IMountingListener, IPropsListener<StorageBuildingTargetProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            void IPropsListener<StorageBuildingTargetProps>.PropsDidChange(StorageBuildingTargetProps? prev)
            {
                if (!prev.HasValue || Props.entityId != prev.Value.entityId)
                {
                    SetupInventory(InventoryState.Get(Props.entityId));
                }
            }
            void IPropsListener<StorageBuildingTargetProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var iconsText = State.itemsTotalVolume > 0 ? $"{{0}}/{{1}} Items ({{2}}%)|~{State.itemsPockets}|~{State.itemsTotalPockets}|~{Mathf.FloorToInt(State.itemsVolume / (float)State.itemsTotalVolume * 100)}" : string.Empty;
                var cargosText = State.cargosTotalVolume > 0 ? $"{{0}}/{{1}} Cargos ({{2}}%)|~{State.cargosPockets}|~{State.cargosTotalPockets}|~{Mathf.FloorToInt(State.cargosVolume / (float)State.cargosTotalVolume * 100)}" : string.Empty;
                var div = State is { itemsTotalVolume: > 0, cargosTotalVolume: > 0 } ? " | " : string.Empty;

                var secondaryInfo = new PropertyProps
                {
                    text = $"{{0}}{{1}}{{2}}|~{iconsText}|~{div}|~{cargosText}",
                    icon = BasicIcons.Store
                };

                return AbstractTarget.Create(
                    entityId: Props.entityId,
                    portrait: Props.portrait,
                    name: Props.name,
                    progressBar: Props.healthBar,
                    primaryInfo: Props.primaryInfo,
                    secondaryInfo1: secondaryInfo);
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != 1) return;

                SetupInventory(newValue);
            }

            private void SetupInventory(InventoryState state)
            {
                int itemsTotalVolume = 0, itemsVolume = 0, itemsTotalPockets = 0, itemsPockets = 0, cargosTotalVolume = 0, cargosVolume = 0, cargosTotalPockets = 0, cargosPockets = 0;
                if (state != null)
                {
                    var pockets = state.Pockets;
                    var cargoIndex = state.CargoIndex;
                    for (int i = 0, n = pockets.Count; i < n; i++)
                    {
                        var pocket = pockets[i];
                        var totalVolume = pocket.Volume;
                        var contents = pocket.Contents;
                        var volume = contents?.Volume ?? 0;
                        if (cargoIndex >= 0 && i >= cargoIndex)
                        {
                            cargosTotalVolume += totalVolume;
                            cargosVolume += volume;
                            cargosTotalPockets += 1;
                            if (contents != null)
                            {
                                cargosPockets += 1;
                            }
                        }
                        else
                        {
                            itemsTotalVolume += totalVolume;
                            itemsVolume += volume;
                            itemsTotalPockets += 1;
                            if (contents != null)
                            {
                                itemsPockets += 1;
                            }
                        }
                    }
                }

                SetItemsTotalVolume(itemsTotalVolume);
                SetItemsVolume(itemsVolume);
                SetItemsTotalPockets(itemsTotalPockets);
                SetItemsPockets(itemsPockets);
                SetCargosTotalVolume(cargosTotalVolume);
                SetCargosVolume(cargosVolume);
                SetCargosTotalPockets(cargosTotalPockets);
                SetCargosPockets(cargosPockets);
            }
        }

        [RishValueType]
        public struct StorageBuildingTargetProps
        {
            public ulong entityId;
            public Element portrait;
            public RishString name;
            public RishString primaryInfo;
            public Element healthBar;
        }

        [RishValueType]
        public struct StorageBuildingTargetState
        {
            public int itemsTotalVolume;
            public int itemsVolume;
            public int itemsTotalPockets;
            public int itemsPockets;
            public int cargosTotalVolume;
            public int cargosVolume;
            public int cargosTotalPockets;
            public int cargosPockets;
        }
    }
}