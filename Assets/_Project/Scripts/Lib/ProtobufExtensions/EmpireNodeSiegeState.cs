using System.Collections.Generic;
using System.Linq;
using Region = BitCraft.Spacetime;

namespace BitCraft.Global
{
    public partial class EmpireNodeSiegeState
    {
        public static IEnumerable<EmpireNodeSiegeState> Enumerator => SpacetimeService.global.Db.EmpireNodeSiegeState.Iter();

        public static EmpireNodeSiegeState Get(ulong entityId) => SpacetimeService.global.Db.EmpireNodeSiegeState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out EmpireNodeSiegeState result)
        {
            result = Get(entityId);
            return result != null;
        }

        /// In milliseconds
        public static long GetEnergyDuration(int energy, ulong startTimestamp)
        {
            var remainingEnergy = energy;
            var decayTickInterval = Region.ParametersDesc.Values.EmpireSiegeTickMillis;
            var now = ServerTime.CurrentTime;
            var nextTick = now + decayTickInterval - now % decayTickInterval;

            while (remainingEnergy >= 0)
            {
                // Evaluate each charge at its scheduled time, including free delay ticks.
                var energyCost = GetBattleCost(GetBattlesCountAt(startTimestamp, nextTick));
                if (energyCost > remainingEnergy)
                {
                    return nextTick - now;
                }
                remainingEnergy -= energyCost;
                nextTick += decayTickInterval;
            }

            return 0;
        }

        public int GetBattlesCount() => GetBattlesCount(StartTimestamp != null ? (ulong)StartTimestamp.Value.MicrosecondsSinceUnixEpoch : (ulong)(ServerTime.CurrentTime * 1000));

        public static int GetBattlesCount(ulong startTimestamp, long offset = 0)
        {
            return GetBattlesCountAt(startTimestamp, ServerTime.CurrentTime + offset);
        }

        public static int GetBattlesCountAt(ulong startTimestamp, long timestampMillis)
        {
            // Preserve the start timestamp's sub-millisecond precision at tick boundaries.
            var secs = (timestampMillis * 1000 - (long)startTimestamp) / 1000000;
            return (int)(secs / (Region.ParametersDesc.Values.EmpireSiegeTickMillis / 1000));
        }

        public static long GetNextChargeTimestampMillis(ulong startTimestamp, long nowMillis)
        {
            var parameters = Region.ParametersDesc.Values;
            var tickInterval = parameters.EmpireSiegeTickMillis;
            var nextTick = nowMillis + tickInterval - nowMillis % tickInterval;

            // Match the server's whole-second cycle length without truncating the start timestamp.
            var delayMicros = (long)parameters.EmpireSiegeDelayTicks * (tickInterval / 1000) * 1000000;
            var firstChargeMicros = (long)startTimestamp + delayMicros;
            var tickMicros = tickInterval * 1000L;
            var firstChargeTick = ((firstChargeMicros + tickMicros - 1) / tickMicros) * tickInterval;

            return System.Math.Max(nextTick, firstChargeTick);
        }

        public static int GetBattleCost(int battleIndex)
        {
            var delayTicks = Region.ParametersDesc.Values.EmpireSiegeDelayTicks;
            if (battleIndex < delayTicks)
            {
                return 0;
            }

            // Match Rust's rounding, including halfway values (Unity rounds them to even).
            return (int)System.Math.Round(
                Region.ParametersDesc.Values.EmpireSiegeRaisePct * (battleIndex - delayTicks + 1),
                System.MidpointRounding.AwayFromZero);
        }

        public static EmpireNodeSiegeState Get(ulong buildingEntityId, ulong empireEntityId)
        {
            var sieges = SpacetimeService.global.Db.EmpireNodeSiegeState.BuildingEntityId.Filter(buildingEntityId);
            return sieges.FirstOrDefault(s => s.EmpireEntityId == empireEntityId);
        }

        public static bool TryGet(ulong buildingEntityId, ulong empireEntityId, out EmpireNodeSiegeState result)
        {
            result = Get(buildingEntityId, empireEntityId);
            return result != null;
        }

        public static EmpireNodeSiegeState GetActiveDefenderSiege(ulong buildingEntityId)
        {
            var empireNode = SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(buildingEntityId);
            if (empireNode != null)
            {
                return Get(buildingEntityId, empireNode.EmpireEntityId);
            }

            return null;
        }
        public static bool TryGetActiveDefenderSiege(ulong buildingEntityId, out EmpireNodeSiegeState result)
        {
            result = GetActiveDefenderSiege(buildingEntityId);
            return result != null;
        }

        public static EmpireNodeSiegeState GetActiveAttackerSiege(ulong buildingEntityId)
        {
            var empireNode = SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(buildingEntityId);
            if (empireNode != null)
            {
                var sieges = SpacetimeService.global.Db.EmpireNodeSiegeState.BuildingEntityId.Filter(buildingEntityId);
                return sieges.FirstOrDefault(s => s.EmpireEntityId != empireNode.EmpireEntityId && s.StartTimestamp.HasValue);
            }

            return null;
        }
        public static bool TryGetActiveAttackerSiege(ulong buildingEntityId, out EmpireNodeSiegeState result)
        {
            result = GetActiveAttackerSiege(buildingEntityId);
            return result != null;
        }
    }
}