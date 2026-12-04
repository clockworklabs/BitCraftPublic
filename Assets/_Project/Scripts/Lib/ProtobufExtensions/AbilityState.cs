using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class AbilityState
    {
        public static long GlobalCooldownEndTimestamp { get; set; }
        public static long LocalGlobalCooldownTimestamp { get; set; }


        public static Dictionary<ulong, long> LocalTimestamp { get; private set; } = new Dictionary<ulong, long>();

        public static Dictionary<ulong, long> EndTimestamp { get; private set; } = new Dictionary<ulong, long>();


        public static AbilityState Get(ulong entityId) => SpacetimeService.conn.Db.AbilityState.EntityId.Find(entityId);

        public static AbilityState Get(AbilityType ability)
        {
            return SpacetimeService.conn.Db.AbilityState.Iter().FirstOrDefault(a => a.Ability == ability);
        }


        public static AbilityState GetAutocastForEnemy(ulong enemyEntityId)
        {
            var enemy = EnemyState.Get(enemyEntityId);
            if (enemy == null)
            {
                if (PlayerState.Get(enemyEntityId) == null)
                {
                    // No ability state for null target
                    return null;
                }
            }

            // Find default action
            var weapon = WeaponUtil.GetWeaponForEnemy(Player.Local.State, enemy);
            var autocastAction = SpacetimeService.conn.Db.CombatActionDesc.Iter().FirstOrDefault(a => a.AutoCast && a.WeaponTypeRequirements.Contains(weapon.WeaponType));
            if (autocastAction == null)
            {
                // For some reason this weapon has no default attack
                return null;
            }

            return GetForCombatActionId(autocastAction.Id);
        }

        public static AbilityState GetForCombatActionId(int combatActionId) => combatActionId <= 0 ? null : SpacetimeService.conn.Db.AbilityState.OwnerEntityId.Filter(Player.LocalEntityId).FirstOrDefault(a => a.Ability is AbilityType.CombatAction ability && ability.CombatAction_ == combatActionId);

        public float RemainingCooldownPercent(bool ignoreGlobalCooldown = false)
        {
            // For now, only using this for CombatActions (abilities)
            var actionId = Ability switch
            {
                AbilityType.CombatAction a => a.CombatAction_,
                _ => 0
            };

            if (actionId == 0)
            {
                // For now, only combat actions have cooldown and are affected by global cooldowns.
                // TODO: Tie-in to AbilityXXX
                return 0f;
            }

            var remainingGlobal = 0f;
            var remainingGlobalPct = 0f;

            if (!CombatActionDesc.Get(actionId).IgnoreGlobalCooldown)
            {
                if (ServerTime.CurrentTime < GlobalCooldownEndTimestamp)
                {
                    remainingGlobal = ServerTime.CurrentTime - LocalGlobalCooldownTimestamp;
                    remainingGlobalPct = 1f - remainingGlobal / (GlobalCooldownEndTimestamp - LocalGlobalCooldownTimestamp);
                }
            }

            // Action cooldown is over, return what's left of the global cooldown
            if (!ignoreGlobalCooldown && ServerTime.CurrentTime >= EndTimestamp[EntityId])
            {
                return remainingGlobalPct;
            }

            float remainingAction = (float)(ServerTime.CurrentTime - LocalTimestamp[EntityId]);
            if (!ignoreGlobalCooldown && remainingAction < remainingGlobal)
            {
                // Global timer is higher.
                return remainingGlobalPct;
            }

            float remainingActionPct = 1f - remainingAction / (EndTimestamp[EntityId] - LocalTimestamp[EntityId]);
            return remainingActionPct;
        }

        public static void Init()
        {
            // On boot, have an approximation of the start / end time for each ongoing ability
            foreach (var ability in SpacetimeService.conn.Db.AbilityState.OwnerEntityId.Filter(Player.LocalEntityId))
            {
                LocalTimestamp[ability.EntityId] = (long)ability.Cooldown.Timestamp;
                EndTimestamp[ability.EntityId] = LocalTimestamp[ability.EntityId] + (long)(ability.Cooldown.Cooldown * 1000);
            }

            SpacetimeService.conn.Db.AbilityState.OnInsert += AbilityState_OnInsert;
            SpacetimeService.conn.Db.AbilityState.OnUpdate += AbilityState_OnUpdate;
            SpacetimeService.conn.Db.CombatState.OnUpdate += CombatState_OnUpdate;
        }

        private static void CombatState_OnUpdate(Spacetime.EventContext context, Spacetime.CombatState oldRow, Spacetime.CombatState newRow)
        {
            if (newRow.EntityId == Player.LocalEntityId)
            {
                if (newRow.GlobalCooldown != oldRow.GlobalCooldown && newRow.GlobalCooldown != null)
                {
                    LocalGlobalCooldownTimestamp = ServerTime.CurrentTime;
                    GlobalCooldownEndTimestamp = LocalGlobalCooldownTimestamp + (long)(newRow.GlobalCooldown.Cooldown * 1000);
                }
            }
        }

        public void ApplyLocalTimestamps(float cooldown, float globalCooldown)
        {
            // Set a local approximation
            // Note: this is a problem if the transaction results in an error
            LocalTimestamp[EntityId] = ServerTime.CurrentTime;
            EndTimestamp[EntityId] = LocalTimestamp[EntityId] + (long)(cooldown * 1000);
            LocalGlobalCooldownTimestamp = ServerTime.CurrentTime;
            GlobalCooldownEndTimestamp = System.Math.Max(GlobalCooldownEndTimestamp, LocalGlobalCooldownTimestamp + (long)(globalCooldown * 1000));
        }

        private static void AbilityState_OnInsert(EventContext context, AbilityState row)
        {
            // Adjust start/end time based on current time
            LocalTimestamp[row.EntityId] = ServerTime.CurrentTime;
            EndTimestamp[row.EntityId] = LocalTimestamp[row.EntityId] + (long)(row.Cooldown.Cooldown * 1000);
        }

        private static void AbilityState_OnUpdate(EventContext context, AbilityState oldRow, AbilityState newRow)
        {
            // Adjust start/end time based on current time
            LocalTimestamp[newRow.EntityId] = ServerTime.CurrentTime;
            EndTimestamp[newRow.EntityId] = LocalTimestamp[newRow.EntityId] + (long)(newRow.Cooldown.Cooldown * 1000);
        }

    }
}