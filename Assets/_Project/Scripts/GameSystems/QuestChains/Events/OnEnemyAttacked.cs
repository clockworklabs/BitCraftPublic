using BitCraft.Spacetime;
using UnityEngine;
using BitCraft.StaticData;
using SpacetimeDB;

namespace BitCraft.Onboarding.New
{
    public class OnEnemyAttacked : OnboardingEvent
    {
        [SerializeField]
        private EnemyType enemyType;

        public EnemyType Enemy => enemyType;

        [SerializeField]
        private int totalDamageTarget;

        [SerializeField]
        private CombatAction combatAction;

        private int totalDamage;

        public override string Description => "Triggers when the player hits an enemy. Leave Enemy Type as none for any enemy, " +
                                              "and leave Combat Action as null for any combat action.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.AttackEvent.OnInsert += OnAttack;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.AttackEvent.OnInsert -= OnAttack;
        }

        private void OnAttack(EventContext _, AttackEvent outcome)
        {
            var attackerEntityId = outcome.AttackerEntityId;
            var defenderEntityId = outcome.DefenderEntityId;

            if (attackerEntityId != Player.LocalEntityId)
            {
                return;
            }

            if (!EnemyState.TryGet(defenderEntityId, out var enemy))
            {
                return;
            }

            if (enemyType != EnemyType.None && enemyType != enemy.EnemyType)
            {
                return;
            }

            if (combatAction != null && outcome.CombatActionId != combatAction.id)
            {
                return;
            }

            totalDamage += outcome.Damage;
            if (totalDamage < totalDamageTarget)
            {
                return;
            }

            TriggerEvent();
        }
    }
}