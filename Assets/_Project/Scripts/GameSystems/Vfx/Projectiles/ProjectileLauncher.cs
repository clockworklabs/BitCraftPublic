using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft
{
    public class ProjectileLauncher : MonoBehaviour
    {
        private void Start()
        {
            AttackHandler.OnPlayerAttackLanded += OnPlayerAttack;
            SpacetimeService.OnConnect += OnConnect;
        }

        private void OnConnect(DbConnection connection, Identity identity, string arg3)
        {
            connection.Db.AttackImpactTimerMigrated.OnInsert += AttackImpactTimerMigrated_OnInsert;
        }

        private void OnPlayerAttack(EntityAttackRequest req)
        {
            HandleAttackRequest(req);
        }

        bool GetRangedAttackData(ulong attackerEntityId, ulong defenderEntityId, EntityType attackerType, EntityType defenderType, out float distance, out Transform attackTransform, out Transform targetTransform)
        {
            var vem = MainSceneController.Shared.VisibleEntityManager;
            attackTransform = null;
            targetTransform = null;
            distance = 0;

            SmallHexTile? attackerTile = null;
            if (attackerType == EntityType.Player &&
                vem.Players.TryGetValue(attackerEntityId, out var attackingPlayer))
            {
                attackerTile = attackingPlayer.SmallHexTileCoordinates;
                attackTransform = attackingPlayer.CharacterTransforms.RangedAttackOrigin != null
                    ? attackingPlayer.CharacterTransforms.RangedAttackOrigin
                    : attackingPlayer.transform;
            }

            if (attackerType == EntityType.Enemy &&
                vem.Enemies.TryGetValue(attackerEntityId, out var attackingEnemy))
            {
                attackerTile = attackingEnemy.SmallHexTileCoordinates;
                attackTransform = attackingEnemy.RangedAttackOrigin != null
                    ? attackingEnemy.RangedAttackOrigin
                    : attackingEnemy.transform;
            }

            SmallHexTile? defenderTile = null;
            if (defenderType == EntityType.Player &&
                vem.Players.TryGetValue(defenderEntityId, out var defendingPlayer))
            {
                defenderTile = defendingPlayer.SmallHexTileCoordinates;
                targetTransform = defendingPlayer.CharacterTransforms.TargetTransform != null
                    ? defendingPlayer.CharacterTransforms.TargetTransform
                    : defendingPlayer.transform;
            }

            if (defenderType == EntityType.Enemy &&
                vem.Enemies.TryGetValue(defenderEntityId, out var defendingEnemy))
            {
                defenderTile = defendingEnemy.SmallHexTileCoordinates;
                targetTransform = defendingEnemy.TargetTransform != null
                    ? defendingEnemy.TargetTransform
                    : defendingEnemy.transform;
            }

            if (!attackerTile.HasValue || !defenderTile.HasValue)
            {
                return false;
            }

            distance = attackerTile.Value.DistanceTo(defenderTile.Value);
            return true;
        }

        private void AttackImpactTimerMigrated_OnInsert(EventContext context, AttackImpactTimerMigrated row)
        {
            // Fire projectile if ranged attack.
            if (CombatActionDesc.TryGet(row.CombatActionId, out var combatAction)
                && combatAction.IsRangedAttack
                && !string.IsNullOrEmpty(combatAction.ProjectileVfx))
            {
                if (GetRangedAttackData(row.AttackerEntityId, row.DefenderEntityId, row.AttackerType, row.DefenderType, out float dist, out Transform attackTransform, out Transform targetTransform))
                {
                    var vfx = new VfxReference { key = combatAction.ProjectileVfx };
                    var projectileTime = dist / combatAction.ProjectileSpeed;
                    AttackProjectile.SpawnAndFire(vfx, attackTransform, targetTransform, projectileTime);
                }
            }
        }

        private void HandleAttackRequest(EntityAttackRequest request)
        {
            var attackerEntityId = request.AttackerEntityId;
            var combatActionId = request.CombatActionId;
            VfxEvents.RaiseCombatActionEvent(attackerEntityId, combatActionId, VfxEvents.ActionPhase.Launch);
        }
    }
}