using UnityEngine;
using BitCraft;
using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class CombatState
    {
        public static CombatState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.CombatState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out CombatState result)
        {
            result = SpacetimeService.conn.Db.CombatState.EntityId.Find(EntityId);
            return result != null;
        }

        public long LocalLastAttackTimestamp { get; set; }

        /*
        public Dictionary<ulong, long> LocalActionTimestamp { get; set; }
        public long LocalGlobalTimestamp { get; set; }
        private float ActionCooldownRemaining(int index)
        {
            if (LocalActionTimestamp[index] == 0)
            {
                return 0f;
            }

            var timestampMs = LocalActionTimestamp[index];
            var durationMs = (long)(AttackCooldown[index].Cooldown * 1000);
            var cooldownEnd = timestampMs + durationMs;
            return Mathf.Max(0, (cooldownEnd - ServerTime.CurrentTime) / 1000f);
        }

        private float GlobalCooldownRemaining()
        {
            if (LocalGlobalTimestamp == 0)
            {
                return 0f;
            }

            var timestampMs = LocalGlobalTimestamp;
            var durationMs = (long)(GlobalCooldown.Cooldown * 1000);
            var cooldownEnd = timestampMs + durationMs;
            return Mathf.Max(0, (cooldownEnd - ServerTime.CurrentTime) / 1000f);
        }

        public (float, float) CooldownRemaining(int actionIndex)
        {
            float global = GlobalCooldownRemaining();
            float action = ActionCooldownRemaining(actionIndex);

            if (global > action)
            {
                return (global / GlobalCooldown.Cooldown, global);
            }
            return (action / AttackCooldown[actionIndex].Cooldown, action);
        }
        */
    }
}

