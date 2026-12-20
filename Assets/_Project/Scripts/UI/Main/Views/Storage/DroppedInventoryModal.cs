using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class DroppedInventoryModal : RishElement<DroppedInventoryModalProps, DroppedInventoryModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate += OnDroppedInventoryUpdate;
            SpacetimeService.conn.Db.DroppedInventoryState.OnDelete += OnDroppedInventoryDelete;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate -= OnDroppedInventoryUpdate;
            SpacetimeService.conn.Db.DroppedInventoryState.OnDelete -= OnDroppedInventoryDelete;
        }

        void IPropsListener.PropsDidChange()
        {
            UIState.OpenDependency(ModalType.Inventory, Props.entityId);

            Setup(DroppedInventoryState.Get(Props.entityId));
            // Discover contents
            if (Discovery.CanDiscoverEntity(Props.entityId))
            {
                Discovery.RequestDiscovery(Props.entityId);
            }
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            maxDistance: 4,
            size: StorageUtils.GetModalSize(State.pockets.Count, false),
            title: "Item Pouch",
            doNotPersistPosition: true,
            content: VStack.Create(
                gap: 2,
                children: new Children
                {
                    Grid.Create(gap: 1, children: State.pockets),
                    SmallButton.Create(label: "Claim All", action: () => PickUpAll(), type: SmallButton.Type.Secondary),
                    SmallButton.Create(label: State.ownerEntityId > 0 ? "Release" : "Destroy", action: () => Release(), irreversible: true),
                    TimerBar.Create(startTimeMs: State.startTimeMs, duration: State.duration),
                    Div.Create(
                        className: "align-self-center",
                        children: State.ownerEntityId > 0
                            ? IconLabel.Create(icon: BasicIcons.Lock, label: $"Owned by {{0}}|~{State.ownerUsername}")
                            : IconLabel.Create(icon: BasicIcons.Exclaim, label: "Soon to be despawned"))
                }));

        private void OnDroppedInventoryDelete(EventContext dbEvent, DroppedInventoryState deletedValue)
        {
            if (deletedValue.EntityId == Props.entityId)
            {
                UIState.CloseInterior(Props.entityId);
            }
        }

        private void OnDroppedInventoryUpdate(EventContext dbEvent, DroppedInventoryState oldValue, DroppedInventoryState newValue)
        {
            if (newValue.EntityId != Props.entityId)
            {
                return;
            }

            Setup(newValue);
        }

        private static void PickUp(int pocketIndex, int itemId, ulong droppedInventoryEntityId) => LocalPlayerAction.PickUpItems(pocketIndex, itemId, droppedInventoryEntityId, true);

        private void PickUpAll()
        {
            var entityId = Props.entityId;

            if (!DroppedInventoryState.TryGet(entityId, out var droppedInventory))
            {
                throw new UnityException("Not dropped inventory");
            }

            var pockets = droppedInventory.Inventory().Pockets;
            var pocketCount = pockets.Count;

            for (var i = 0; i < pocketCount; i++)
            {
                var itemStack = pockets[i].Contents;
                if (itemStack != null && itemStack.Quantity > 0)
                {
                    PickUp(i, itemStack.ItemId, Props.entityId);
                }
            }
        }

        private void Release()
        {
            if (State.ownerEntityId > 0)
            {
                // Release
                SpacetimeService.conn.Reducers.DroppedInventoryRelease(Props.entityId);
            }
            else
            {
                // Destroy
                SpacetimeService.conn.Reducers.DroppedInventoryDestroy(Props.entityId);
            }
        }

        private async void Setup(DroppedInventoryState droppedInventory)
        {
            var ownerEntityId = droppedInventory.OwnerEntityId;
            SetOwnerEntityId(ownerEntityId);
            SetupPockets(droppedInventory);
            var (startMs, duration) = droppedInventory.StartMsAndTotalDurationSec();
            SetStartTimeMs(startMs);
            SetDuration(duration);

            if (ownerEntityId > 0)
            {
                string username = null;
                if (PlayerUsernameState.TryGet(ownerEntityId, out var usernameState))
                {
                    username = usernameState.Username;
                }
                else
                {
                    var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {ownerEntityId}");
                    if (results.Length > 0)
                    {
                        username = results[0].Username;
                    }
                    else
                    {
                        Debug.LogError($"Did not find PlayerState with id {ownerEntityId}");
                    }
                }

                SetOwnerUsername(username);
            }
        }

        private void SetupPockets(DroppedInventoryState droppedInventory)
        {
            var pockets = droppedInventory.Inventory().Pockets;
            var pocketCount = pockets.Count;

            using (ManagedContext.New())
            {
                var contents = new Children();
                for (var i = 0; i < pocketCount; i++)
                {
                    var itemStack = pockets[i].Contents;
                    if (itemStack != null && itemStack.Quantity > 0)
                    {
                        contents.Add(DroppedPocket.Create(
                            key: (ulong)i,
                            entityId: droppedInventory.EntityId,
                            itemId: itemStack.ItemId,
                            pocketIndex: i,
                            isCargo: itemStack.ItemType == ItemType.Cargo,
                            quantity: itemStack.Quantity,
                            durability: itemStack.Durability));
                    }
                }

                SetPockets(contents);
            }
        }
    }

    [RishValueType]
    public struct DroppedInventoryModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct DroppedInventoryModalState
    {
        public long startTimeMs;
        public float duration;
        public Children pockets;
        public ulong ownerEntityId;
        public RishString ownerUsername;
    }
}