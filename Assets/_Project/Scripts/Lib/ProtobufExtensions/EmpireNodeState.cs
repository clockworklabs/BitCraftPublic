using UnityEngine;
using Region = BitCraft.Spacetime;

namespace BitCraft.Global
{
    public partial class EmpireNodeState
    {
        /// In milliseconds
        public long EnergyDuration => GetEnergyDuration(Energy, Upkeep);

        /// In milliseconds
        public static long GetEnergyDuration(int energy, int upkeep)
        {
            if (energy == 0)
            {
                return 0;
            }

            var decayTickInterval = Region.ParametersDesc.Values.BuildingDecayTickMillis;
            var timeUntilNextDecayTick = ServerTime.NextTickFromMilliseconds(decayTickInterval);
            var totalTicks = Mathf.CeilToInt((float)energy / upkeep);

            return timeUntilNextDecayTick + (totalTicks - 1) * (long)decayTickInterval;
        }

        public static EmpireNodeState Get(ulong entityId) => SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out EmpireNodeState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}