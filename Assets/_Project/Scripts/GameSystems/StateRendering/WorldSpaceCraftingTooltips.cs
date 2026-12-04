using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using System.Linq;

namespace BitCraft
{
    public static class WorldSpaceCraftingTooltips
    {
        public static void Init()
        {
            //Need to wait for game to load, otherwise we may have ProgressiveActionState without LocationState :/
            GameInitializer.OnFullyInitialized += GameInitializer_OnFullyInitialized;
        }

        private static void GameInitializer_OnFullyInitialized()
        {
            GameInitializer.OnFullyInitialized -= GameInitializer_OnFullyInitialized;

            //Active craft
            SpacetimeService.conn.Db.ProgressiveActionState.OnInsert += ProgressiveActionState_OnInsert;
            SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate +=  ProgressiveActionState_OnUpdate;
            SpacetimeService.conn.Db.ProgressiveActionState.OnDelete += ProgressiveActionState_OnDelete;
            foreach (var c in SpacetimeService.conn.Db.ProgressiveActionState.Iter())
            {
                ProgressiveActionState_OnInsert(null, c);
            }
            SharedGameObject.Instance.StartCoroutine(ActiveCraftTimeoutCoroutine());

            //Passive craft
            SpacetimeService.conn.Db.PassiveCraftState.OnInsert += PassiveCraftState_OnInsert;
            SpacetimeService.conn.Db.PassiveCraftState.OnUpdate +=  PassiveCraftState_OnUpdate;
            SpacetimeService.conn.Db.PassiveCraftState.OnDelete += PassiveCraftState_OnDelete;
            foreach (var c in SpacetimeService.conn.Db.PassiveCraftState.Iter())
            {
                PassiveCraftState_OnInsert(null, c);
            }
        }

        #region Active craft
        public class ActiveCraftTooltipData
        {
            public long UnlocksAtMs { get; private set; }
            public int CompletedCount { get; private set; }
            public int InactiveCount { get; private set; }

            public void SetUnlockTime(ulong unlockTime)
            {
                UnlocksAtMs = (long)unlockTime / 1000;
            }
            
            public void SetCompletedCount(int count)
            {
                CompletedCount = count;
            }

            public void SetInactiveCount(int count)
            {
                InactiveCount = count;
            }
        }

        private static Dictionary<ulong /* building entity id */, ActiveCraftTooltipData> YourActiveCrafts = new Dictionary<ulong, ActiveCraftTooltipData>();
        private static List<ulong> ScheduledActiveCraftBuildingUpdates = new List<ulong>(8);

        private static void ProgressiveActionState_OnInsert(EventContext dbEvent, ProgressiveActionState insertedValue)
        {
            if (insertedValue.OwnerEntityId == Player.LocalEntityId)
            {
                ScheduleUpdateBuildingActiveCrafts(insertedValue.BuildingEntityId);
            }
        }

        private static void ProgressiveActionState_OnUpdate(EventContext dbEvent, ProgressiveActionState oldValue, ProgressiveActionState newValue)
        {
            if (oldValue.OwnerEntityId == Player.LocalEntityId || newValue.OwnerEntityId == Player.LocalEntityId)
            {
                ScheduleUpdateBuildingActiveCrafts(newValue.BuildingEntityId);
            }
        }

        private static void ProgressiveActionState_OnDelete(EventContext dbEvent, ProgressiveActionState deletedValue)
        {
            if (deletedValue.OwnerEntityId == Player.LocalEntityId)
            {
                ScheduleUpdateBuildingActiveCrafts(deletedValue.BuildingEntityId);
            }
        }

        private static void ScheduleUpdateBuildingActiveCrafts(ulong buildingEntityId)
        {
            if (ScheduledActiveCraftBuildingUpdates.Count == 0)
            {
                SharedGameObject.Instance.StartCoroutine(UpdateScheduledActiveCrafts());
            }
            if (!ScheduledActiveCraftBuildingUpdates.Contains(buildingEntityId))
            {
                ScheduledActiveCraftBuildingUpdates.Add(buildingEntityId);
            }
        }

        private static IEnumerator UpdateScheduledActiveCrafts()
        {
            yield return null;

            foreach (var buildingEntityId in ScheduledActiveCraftBuildingUpdates)
            {
                UpdateActiveCraftNow(buildingEntityId);
            }
            ScheduledActiveCraftBuildingUpdates.Clear();
        }

        private static void UpdateActiveCraftNow(ulong buildingEntityId)
        {
            var serverTime = (ulong)ServerTime.CurrentTime * 1000;
            var orders = SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(buildingEntityId)
                .Where(c => c.OwnerEntityId == Player.LocalEntityId)
                .OrderBy(c => c.LockExpiration).ToList();

            if (!orders.Any())
            {
                if (YourActiveCrafts.Remove(buildingEntityId, out var removedProvider))
                {
                    RefreshBuildingTooltip(buildingEntityId);
                }
            }
            else
            {
                if (!YourActiveCrafts.TryGetValue(buildingEntityId, out var tooltipProvider))
                {
                    tooltipProvider = new ActiveCraftTooltipData();
                    YourActiveCrafts.Add(buildingEntityId, tooltipProvider);
                }

                var orderFirstExp = orders.FirstOrDefault(a =>
                    (ulong)a.LockExpiration.MicrosecondsSinceUnixEpoch > serverTime &&
                    a.GetStatus() == ProgressiveActionStatus.Active);
                
                tooltipProvider.SetUnlockTime(orderFirstExp?.LockExpiration != null ? (ulong)orderFirstExp?.LockExpiration.MicrosecondsSinceUnixEpoch : 0);
                tooltipProvider.SetCompletedCount(orders.Count(a => a.GetStatus() == ProgressiveActionStatus.Completed));
                tooltipProvider.SetInactiveCount(orders.Count(a => a.GetStatus() == ProgressiveActionStatus.Suspended));
                
                RefreshBuildingTooltip(buildingEntityId);
            }
        }

        private static IEnumerator ActiveCraftTimeoutCoroutine()
        {
            //There are no events for lock expiry, so we need to keep track of when they expire manually to hide tooltips
            const int MAX_UPDATE_FREQUENCY_MS = 5000;
            ulong[] keyBuffer = new ulong[16];
            while (true)
            {
                var refreshTime = MAX_UPDATE_FREQUENCY_MS;
                var now = ServerTime.CurrentTime;

                int c = YourActiveCrafts.Count;
                if (c > keyBuffer.Length)
                {
                    keyBuffer = new ulong[c * 2];
                }
                YourActiveCrafts.Keys.CopyTo(keyBuffer, 0);

                for (int i = 0; i < c; i++)
                {
                    var buildingEntityId = keyBuffer[i];
                    var expiry = YourActiveCrafts[buildingEntityId].UnlocksAtMs;
                    var diffMs = (int)(expiry - now);
                    if (diffMs <= 0) //Lock expired. There may be other locks
                    {
                        UpdateActiveCraftNow(buildingEntityId);
                    }
                    else
                    {
                        refreshTime = Mathf.Min(refreshTime, diffMs);
                    }
                }

                yield return new WaitForSeconds((refreshTime + 100f) / 1000f);
            }
        }

        #endregion



        #region Passive craft
        public class PassiveCraftTooltipData
        {
            public int Count { get; private set; }

            public void SetCount(int count)
            {
                Count = count;
            }

        }

        private static Dictionary<ulong /* building entity id */, PassiveCraftTooltipData> YourPassiveCrafts = new Dictionary<ulong, PassiveCraftTooltipData>();
        private static List<ulong> ScheduledPassiveCraftBuildingUpdates = new List<ulong>(8);

        private static void PassiveCraftState_OnInsert(EventContext dbEvent, PassiveCraftState insertedValue)
        {
            if (insertedValue.Status == PassiveCraftStatus.Complete && insertedValue.OwnerEntityId == Player.LocalEntityId)
            {
                ScheduleUpdateBuildingPassiveCrafts(insertedValue.BuildingEntityId);
            }
        }

        private static void PassiveCraftState_OnUpdate(EventContext dbEvent, PassiveCraftState oldValue, PassiveCraftState newValue)
        {
            if (newValue.Status == PassiveCraftStatus.Complete && newValue.OwnerEntityId == Player.LocalEntityId)
            {
                ScheduleUpdateBuildingPassiveCrafts(newValue.BuildingEntityId);
            }
        }

        private static void PassiveCraftState_OnDelete(EventContext dbEvent, PassiveCraftState deletedValue)
        {
            if (deletedValue.Status == PassiveCraftStatus.Complete && deletedValue.OwnerEntityId == Player.LocalEntityId)
            {
                ScheduleUpdateBuildingPassiveCrafts(deletedValue.BuildingEntityId);
            }
        }

        private static void ScheduleUpdateBuildingPassiveCrafts(ulong buildingEntityId)
        {
            if (ScheduledPassiveCraftBuildingUpdates.Count == 0)
            {
                SharedGameObject.Instance.StartCoroutine(UpdateScheduledPassiveCrafts());
            }
            if (!ScheduledPassiveCraftBuildingUpdates.Contains(buildingEntityId))
            {
                ScheduledPassiveCraftBuildingUpdates.Add(buildingEntityId);
            }
        }

        private static IEnumerator UpdateScheduledPassiveCrafts()
        {
            yield return null;

            var localPlayer = Player.LocalEntityId;
            foreach (var buildingEntityId in ScheduledPassiveCraftBuildingUpdates)
            {
                var orderCount = SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(buildingEntityId).Count(c => c.Status == PassiveCraftStatus.Complete & c.OwnerEntityId == localPlayer);
                if (orderCount == 0 && 
                    YourPassiveCrafts.Remove(buildingEntityId, out _))
                {
                    //do nothing
                }
                else if (orderCount > 0)
                {
                    if (!YourPassiveCrafts.TryGetValue(buildingEntityId, out var tooltipProvider))
                    {
                        tooltipProvider = new PassiveCraftTooltipData();
                        tooltipProvider.SetCount(orderCount);
                        YourPassiveCrafts.Add(buildingEntityId, tooltipProvider);
                    }
                    else
                    {
                        tooltipProvider.SetCount(orderCount);
                    }
                }
                
                RefreshBuildingTooltip(buildingEntityId);
            }
            ScheduledPassiveCraftBuildingUpdates.Clear();
        }


        #endregion

        public static bool GetActiveCraftingTooltipData(ulong entityId, out ActiveCraftTooltipData activeCraftTooltipData)
        {
            return YourActiveCrafts.TryGetValue(entityId, out activeCraftTooltipData);
        }
        
        public static bool GetPassiveCraftingTooltipData(ulong entityId, out PassiveCraftTooltipData activeCraftTooltipData)
        {
            return YourPassiveCrafts.TryGetValue(entityId, out activeCraftTooltipData);
        }
        
        private static void RefreshBuildingTooltip(ulong buildingEntityId)
        {
            if (!MainSceneController.Shared.VisibleEntityManager.Buildings.TryGetValue(buildingEntityId,
                    out var feature)) return;

            feature.Model.GetComponent<BuildingEntity>().RefreshTooltip();
        }
    }
}
