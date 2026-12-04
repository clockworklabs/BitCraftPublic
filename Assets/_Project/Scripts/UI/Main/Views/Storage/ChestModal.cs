using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ChestModal : RishElement<ChestModalProps, ChestModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
        }

        void IPropsListener.PropsDidChange()
        {
            UIState.OpenDependency(ModalType.Inventory, Props.entityId);

            SetupPockets(InventoryState.GetByOwner(Props.entityId, 0));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            size: State.modalSize,
            title: "Chest",
            content: Grid.Create(
                gap: 1,
                children: State.pockets));

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.OwnerEntityId != Props.entityId) return;

            SetupPockets(newValue);
        }

        private void SetupPockets(InventoryState inventory)
        {
            var inventoryPockets = inventory.Pockets;
            using (ManagedContext.New())
            {
                var pockets = new Children();
                for (int i = 0, n = inventoryPockets.Count; i < n; i++)
                {
                    var pocket = inventoryPockets[i];
                    if (pocket.Contents == null)
                    {
                        continue;
                    }

                    pockets.Add(ChestPocket.Create(
                        key: (ulong)i,
                        inventoryEntityId: inventory.EntityId,
                        ownerId: Props.entityId,
                        index: i));
                }

                if (pockets.Count == 0)
                {
                    UIState.CloseInterior(Props.entityId);
                    return;
                }

                SetPockets(pockets);
            }
            SetModalSize(StorageUtils.GetModalSize(inventoryPockets.Count, false));
        }
    }

    [RishValueType]
    public struct ChestModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct ChestModalState
    {
        public int buildingId;
        public Children pockets;
        public Modal.Size modalSize;
    }
}