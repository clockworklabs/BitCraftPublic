using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class PassiveCraftState
    {
        public static IEnumerable<PassiveCraftState> Enumerator => SpacetimeService.conn.Db.PassiveCraftState.Iter();

        public static PassiveCraftState Get(ulong entityId) => SpacetimeService.conn.Db.PassiveCraftState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out PassiveCraftState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public float GetRemaining()
        {
            if (Status == PassiveCraftStatus.Complete)
            {
                return 0;
            }
            var duration = CraftingRecipeDesc.Get(RecipeId)?.TimeRequirement ?? 0;
            if (Status == PassiveCraftStatus.Queued)
            {
                return duration;
            }
            var startTime = (long)Timestamp.MicrosecondsSinceUnixEpoch / 1000000;
            var elapsed = ServerTime.CurrentTime / 1000 - startTime;
            return Mathf.Max(duration - elapsed, 0);
        }


        public static float GetQueueTime(ulong buildingEntityId)
        {
            GetQueueAndCompletionTime(buildingEntityId, 0, 1, out var queueTime, out var completionTime);
            return queueTime;
        }

        private class TimeRemaining
        {
            public ulong entityId;
            public float timeRemaining;
        }

        public static void GetQueueAndCompletionTime(ulong buildingEntityId, int recipeId, int count, out float queueTime, out float completionTime)
        {
            var incompleteCrafts = SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(buildingEntityId).Where(c => c.Status != PassiveCraftStatus.Complete).ToList();
            var buildingDesc = SpacetimeService.conn.Db.BuildingState.EntityId.Find(buildingEntityId).Description;
            var maxPlayerConcurrentCrafts = buildingDesc.ConcurrentSlots();
            var maxProcessingSlots = buildingDesc.RefiningSlots();
            var timePerCraft = SpacetimeService.conn.Db.CraftingRecipeDesc.Id.Find(recipeId)?.TimeRequirement ?? 0;
            incompleteCrafts.Sort((a, b) => a.Timestamp > b.Timestamp ? 1 : -1);

            // list (Owner, time required)
            var craftTimes = incompleteCrafts.Select(c => new TimeRemaining() { entityId = c.OwnerEntityId, timeRemaining = c.GetRemaining() }).ToList();


            var simulatedProcessing = new List<TimeRemaining>(maxProcessingSlots);
            var craftsLeft = count;
            var playerConcurrentCrafts = 0;

            var currentTime = 0f;
            queueTime = -1f;
            completionTime = 0f;

            if (maxProcessingSlots == 0)
            {
                return;
            }

            while (craftsLeft > 0 || craftTimes.Count > 0)
            {
                // Fill the processing table as much as possible from the craft times table
                var i = 0;
                while (simulatedProcessing.Count < maxProcessingSlots)
                {
                    if (i >= craftTimes.Count)
                    {
                        break;
                    }

                    var userCraft = craftTimes[i].entityId == Player.LocalEntityId;
                    if (userCraft && playerConcurrentCrafts >= maxPlayerConcurrentCrafts)
                    {
                        i++;
                        continue;
                    }
                    playerConcurrentCrafts += userCraft ? 1 : 0;
                    for (int j = 0; j <= simulatedProcessing.Count; j++)
                    {
                        if (j == simulatedProcessing.Count)
                        {
                            simulatedProcessing.Add(craftTimes[i]);
                            break;
                        }
                        if (craftTimes[i].timeRemaining < simulatedProcessing[j].timeRemaining)
                        {
                            simulatedProcessing.Insert(j, craftTimes[i]);
                            break;
                        }
                    }
                    craftTimes.RemoveAt(i);
                }

                // Attempt to add as many player orders as possible
                if (simulatedProcessing.Count < maxProcessingSlots && playerConcurrentCrafts < maxPlayerConcurrentCrafts)
                {
                    // We are able to queue a player craft at this point in time
                    if (queueTime < 0f)
                    {
                        if (incompleteCrafts.Count < maxProcessingSlots)
                        {
                            // Don't consider your own personal limit for queue time, therefore there can only be a queue if all processing slots are busy
                            queueTime = 0;
                        }
                        else
                        {
                            // The first time we can queue a player craft is the queue time
                            queueTime = currentTime;
                        }
                    }
                    // Start as many player crafts as possible
                    while (craftsLeft > 0 && playerConcurrentCrafts < maxPlayerConcurrentCrafts && simulatedProcessing.Count < maxProcessingSlots)
                    {
                        craftsLeft--;
                        playerConcurrentCrafts++;

                        var newProcessing = new TimeRemaining { entityId = Player.LocalEntityId, timeRemaining = currentTime + timePerCraft };
                        for (int j = 0; j <= simulatedProcessing.Count; j++)
                        {
                            if (j == simulatedProcessing.Count)
                            {
                                simulatedProcessing.Add(newProcessing);
                                break;
                            }
                            if (newProcessing.timeRemaining < simulatedProcessing[j].timeRemaining)
                            {
                                simulatedProcessing.Insert(j, newProcessing);
                                break;
                            }
                        }
                    }
                    if (craftsLeft == 0 && simulatedProcessing.Count > 0)
                    {
                        // We were able to schedule the last player craft
                        completionTime = simulatedProcessing[simulatedProcessing.Count - 1].timeRemaining;
                        return;
                    }
                }

                // There are still players crafts needing to be done, so dequeue the first completed order
                if (simulatedProcessing.Count > 0)
                {
                    var finishedOrder = simulatedProcessing[0];
                    simulatedProcessing.RemoveAt(0);
                    if (finishedOrder.entityId == Player.LocalEntityId)
                    {
                        playerConcurrentCrafts--;
                    }
                    currentTime = Mathf.Max(currentTime, finishedOrder.timeRemaining);
                }
            }

            if (queueTime < 0f)
            {
                queueTime = 0f;
            }
        }
    }
}