using System.Collections.Generic;
using System.Linq;
using Amazon.S3.Model;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class LostItemsModal : RishElement<LostItemsModalProps, LostItemsModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnUpdate;
            SpacetimeService.conn.Db.LostItemsState.OnDelete += OnDelete;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnUpdate;
            SpacetimeService.conn.Db.LostItemsState.OnDelete -= OnDelete;
        }

        void IPropsListener.PropsDidChange()
        {
            UIState.OpenDependency(ModalType.Inventory, Props.buildingEntityId);

            Setup(Props.buildingEntityId);
            // Discover contents
            if (Discovery.CanDiscoverEntity(Props.buildingEntityId))
            {
                Discovery.RequestDiscovery(Props.buildingEntityId);
            }

        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var itemsGrid = Grid.Create(gap: 1, children: State.pockets);

            var size = StorageUtils.GetModalSize(State.pockets.Count, false);

            return InteriorModal.Create(
                entityId: Props.buildingEntityId,
                size: size,
                title: "Lost Items",
                positioningKey: "LostItems",
                content: VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        itemsGrid,
                        SmallButton.Create(
                            label: "Claim All",
                            action: ClaimAll)
                    }));
        }

        private void OnDelete(EventContext dbEvent, LostItemsState deletedValue)
        {
            Setup(Props.buildingEntityId);
        }

        private void OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.OwnerEntityId == Player.LocalEntityId && newValue.InventoryIndex == -1)
            {
                Setup(Props.buildingEntityId);
            }
        }

        private void ClaimAll()
        {
            for (int i = 0; i < State.itemId.Count; i++)
            {
                LocalPlayerAction.RetrieveLostItem(Props.buildingEntityId, State.itemId[i], State.isCargo[i], State.durability[i]);
            }
        }

        private Dictionary<(int, ItemType), List<ItemStack>> CachedAllItems { get; } = new();
        private void Setup(ulong buildingEntityId)
        {
            // Inventory is the concatenation of all lost items inventories found within <ParametersDescV2.Values.ItemRecoveryRange> tiles.

            if (!LocationState.TryGet(buildingEntityId, out var location)) return;

            using (ManagedContext.New())
            {
                var durability = new RishList<int>();
                var isCargo = new RishList<bool>();
                var itemId = new RishList<int>();

                var chestCoord = location.SmallHexTileCoordinates;
                CachedAllItems.Clear();

                foreach (var lostItems in SpacetimeService.conn.Db.LostItemsState.OwnerEntityId.Filter(Player.LocalEntityId))
                {
                    var lostItemsCoord = lostItems.Location.Coordinates;
                    if (lostItemsCoord.DistanceTo(chestCoord) <= ParametersDesc.Values.ItemRecoveryRange)
                    {
                        var inv = SpacetimeService.conn.Db.InventoryState.EntityId.Find(lostItems.InventoryEntityId);
                        if (inv == null)
                        {
                            // This shouldn't be needed as both Inventory and LostItemsState should be deleted by the time we receive "OnDelete",
                            // but it turns out that it is still "alive" at the moment of the OnDelete.
                            // This is a bug on spacetimeDB; the secondary indexes aren't deleted yet at the moment of the OnDelete
                            continue;
                        }

                        foreach (var pocket in inv.Pockets)
                        {
                            if (pocket.Contents != null && pocket.Contents.Quantity > 0)
                            {
                                var key = (pocket.Contents.ItemId, pocket.Contents.ItemType);
                                if (!CachedAllItems.ContainsKey((pocket.Contents.ItemId, pocket.Contents.ItemType)))
                                {
                                    CachedAllItems[key] = new List<ItemStack>();
                                }

                                // Durability items are each separate, non-durability items are stacked
                                if (CachedAllItems[key].Count == 0 || (pocket.Contents.ItemType == ItemType.Item &&
                                                                       pocket.Contents.Item.Durability != 0))
                                {
                                    CachedAllItems[key].Add(pocket.Contents);
                                }
                                else
                                {
                                    CachedAllItems[key][0].Quantity += pocket.Contents.Quantity;
                                }
                            }
                        }
                    }
                }

                var contents = new Children();
                var pocketIndex = 0;
                foreach (var items in CachedAllItems.Values)
                {
                    foreach (var item in items)
                    {
                        contents.Add(LostItemPocket.Create(
                            key: (ulong)contents.Count + 1,
                            buildingEntityId: Props.buildingEntityId,
                            itemId: item.ItemId,
                            pocketIndex: pocketIndex++,
                            isCargo: item.ItemType == ItemType.Cargo,
                            quantity: item.Quantity,
                            durability: item.Durability));
                        durability.Add(item.Durability ?? 0);
                        itemId.Add(item.ItemId);
                        isCargo.Add(item.ItemType == ItemType.Cargo);
                    }
                }

                SetItemId(itemId);
                SetIsCargo(isCargo);
                SetDurability(durability);

                SetPockets(contents);
            }
        }
    }

    [RishValueType]
    public struct LostItemsModalProps
    {
        public ulong buildingEntityId;
    }

    [RishValueType]
    public struct LostItemsModalState
    {
        public Children pockets;
        public RishList<int> durability;
        public RishList<int> itemId;
        public RishList<bool> isCargo;
        public RishString lockedBy;
    }
}