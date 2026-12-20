using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    // TODO: We should split this element in smaller files
    public partial class ShopStockView : RishElement<ShopStockViewProps>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
            AbilitySplitStack.OnAction += SplitStackOption_OnAction;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
            AbilitySplitStack.OnAction -= SplitStackOption_OnAction;
        }

        protected override Element Render()
        {
            return VStack.Create(
                gap: 2,
                children: new Children
                {
                    CreateStock(false),
                    CreateStock(true)
                });
        }

        [RequiresManagedContext]
        private Element CreateStockHeading(bool isCargo, int stockCount, int stockMaxCount)
        {
            var title = isCargo ? "Cargo" : "Items";

            return HStack.Create(
                gap: 3,
                className: new ClassName
                {
                    "align-items-center",
                    "p-2"
                },
                children: new Children
                {
                    H5.Create(
                        text: $"{{0}} ({{1}}/{{2}})|~{title}|~{stockCount}|~{stockMaxCount}",
                        className: new ClassName
                        {
                            "listings-title",
                            "text-middle-left",
                        }),
                });
        }

        [RequiresManagedContext]
        private Element CreateStock(bool isCargo)
        {
            var itemIndex = -1;
            var cargoIndex = -1;

            if (DeployableStateV2.TryGet(Props.shopEntityId, out var deployable))
            {
                var deployableDesc = SpacetimeService.conn.Db.DeployableDesc.Id.Find(deployable.DeployableDescriptionId);
                if (deployableDesc.Storage > 0)
                {
                    itemIndex = 0;
                }
                if (deployableDesc.Stockpile > 0)
                {
                    cargoIndex = 0;
                }
            }
            if (BuildingState.TryGet(Props.shopEntityId, out var building))
            {
                itemIndex = building.Description.ItemStorageIndex();
                cargoIndex = building.Description.CargoStorageIndex();

                if ((itemIndex < 0 && cargoIndex < 0) ||
                    (itemIndex == 0 && cargoIndex == 0))
                {
                    throw new UnityException("Storage not supported");
                }
            }

            var inventoryIndex = isCargo ? cargoIndex : itemIndex;
            var inventory = InventoryState.GetByOwner(Props.shopEntityId, inventoryIndex);
            var startingPocketIndex = isCargo ? inventory.CargoIndex : 0;

            var stockCount = isCargo
                ? inventory.GetCargoPockets().Count(pocket => (pocket?.Contents?.Quantity ?? 0) != 0)
                : inventory.GetItemPockets().Count(pocket => (pocket?.Contents?.Quantity ?? 0) != 0);
            var count = inventory.Size;
            var stockMaxCount = isCargo ? count - inventory.CargoIndex : inventory.CargoIndex;

            var pockets = new Children();
            for (var i = startingPocketIndex; i < startingPocketIndex + stockMaxCount; i++)
            {
                pockets.Add(StoragePocket.Create(
                    key: (ulong)i,
                    inventoryEntityId: inventory.EntityId,
                    ownerId: Props.shopEntityId,
                    index: i));
            }

            return VStack.Create(
                gap: 2,
                children: new Children
                {
                    CreateStockHeading(isCargo, stockCount, stockMaxCount),
                    Grid.Create(gap: 1, children: pockets)
                }
            );
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.OwnerEntityId != Props.shopEntityId)
            {
                return;
            }

            Dirty();
        }

        private void SplitStackOption_OnAction(UIPocketKey pocketKey)
        {
            if (pocketKey.ownerId == Props.shopEntityId)
            {
                using (ManagedContext.New())
                {
                    Props.onOverlay?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = InventorySplitStackInsetOverlay.Create(
                            pocket: pocketKey,
                            closeAction: CloseOverlay
                        )
                    });
                }
            }
        }

        private void CloseOverlay()
        {
            Props.onOverlay?.Invoke(Element.Null);
        }
    }

    [RishValueType]
    public struct ShopStockViewProps
    {
        public ulong shopEntityId;

        [IgnoreComparison]
        public Action<ModalOverlay> onOverlay;
    }
}