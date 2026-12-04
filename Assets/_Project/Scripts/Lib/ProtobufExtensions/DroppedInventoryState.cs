using SpacetimeDB;

namespace BitCraft.Spacetime
{
    public partial class DroppedInventoryState
    {
        public static DroppedInventoryState Get(ulong entityId)
        {
            return SpacetimeService.conn.Db.DroppedInventoryState.EntityId.Find(entityId);
        }

        public static bool TryGet(ulong EntityId, out DroppedInventoryState result)
        {
            result = SpacetimeService.conn.Db.DroppedInventoryState.EntityId.Find(EntityId);
            return result != null;
        }

        public InventoryState Inventory() => SpacetimeService.conn.Db.InventoryState.EntityId.Find(EntityId);

        public float SecondsLeft()
        {
            if (OwnerEntityId == 0)
            {
                var despawnTimer = SpacetimeService.conn.Db.DroppedInventoryDespawnTimer.ScheduledId.Find(ActiveTimerId);
                return despawnTimer?.ScheduledAt.SecondsLeft() ?? 0;
            }

            var ownershipTimer = SpacetimeService.conn.Db.DroppedInventoryOwnershipTimer.ScheduledId.Find(ActiveTimerId);
            return ownershipTimer?.ScheduledAt.SecondsLeft() ?? 0;
        }

        public (long, float) StartMsAndTotalDurationSec()
        {
            Timestamp start;
            ScheduleAt schedule;
            if (OwnerEntityId > 0)
            {
                var ownershipTimer = SpacetimeService.conn.Db.DroppedInventoryOwnershipTimer.ScheduledId.Find(ActiveTimerId);
                if (ownershipTimer == null)
                {
                    UnityEngine.Debug.LogError("Ownership timer not found");
                    return (0, 0f);
                }

                start = ownershipTimer.StartedAt;
                schedule = ownershipTimer.ScheduledAt;
            }
            else
            {
                var despawnTimer = SpacetimeService.conn.Db.DroppedInventoryDespawnTimer.ScheduledId.Find(ActiveTimerId);
                if (despawnTimer == null)
                {
                    UnityEngine.Debug.LogError("Despawn timer not found");
                    return (0, 0f);
                }

                start = despawnTimer.StartedAt;
                schedule = despawnTimer.ScheduledAt;
            }

            var startMicroseconds = start.MicrosecondsSinceUnixEpoch;
            var duration = (schedule.EndTime() - startMicroseconds / 1000) * 0.001f;

            return (ServerTime.TimestampToCurrentTime((ulong)startMicroseconds), duration);
        }

        public string GetCargoModel()
        {
            foreach (var pocket in Inventory().Pockets)
            {
                var itemStack = pocket.Contents;
                if (itemStack != null)
                {
                    if (itemStack.ItemType == ItemType.Cargo)
                    {
                        return SpacetimeService.conn.Db.CargoDesc.Id.Find(itemStack.ItemId).ModelAssetName;
                    }
                }
            }
            return null;
        }
    }
}