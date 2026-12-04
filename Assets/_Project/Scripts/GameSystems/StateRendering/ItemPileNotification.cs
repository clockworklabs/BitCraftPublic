using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft
{
    public static class DroppedInventoryNotification
    {
        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.OnSubscriptionsLoaded += Init;
        }

        private static void Init()
        {
            SpacetimeService.conn.Db.DroppedInventoryState.OnInsert += DroppedInventoryState_OnInsert;
            SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate += DroppedInventoryState_OnUpdate;
        }

        private static void DroppedInventoryState_OnUpdate(EventContext dbEvent, DroppedInventoryState oldValue, DroppedInventoryState newValue) => ShowNotification(dbEvent);

        private static void DroppedInventoryState_OnInsert(EventContext dbEvent, DroppedInventoryState insertedValue) => ShowNotification(dbEvent);

        private static void ShowNotification(EventContext dbEvent)
        {
            if (dbEvent != null && dbEvent.Event is Event<Reducer>.Reducer reducer
                && reducer.ReducerEvent.CallerIdentity == SpacetimeService.conn.Identity
                && reducer.ReducerEvent.Reducer is not Reducer.ItemPickUp
                && reducer.ReducerEvent.Reducer is not Reducer.ItemDrop
                && reducer.ReducerEvent.Reducer is not Reducer.PocketSwapContents
                && reducer.ReducerEvent.Reducer is not Reducer.BuildingDeconstruct
                && reducer.ReducerEvent.Reducer is not Reducer.DroppedInventoryRelease)
            {
                UIState.ShowBannerNotification("Some items couldn't fit in your inventory and were dropped on the ground", NotificationSeverity.Info);
            }
        }
    }
}