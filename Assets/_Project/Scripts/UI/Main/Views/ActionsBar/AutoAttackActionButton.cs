using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class AutoAttackActionButton : RishElement<AutoAttackActionButtonProps, AutoAttackActionButtonState>, IMountingListener
        {
            private TweenAnimationId<float> HuntingCooldownCountdown { get; set; }
            private TweenAnimationId<float> CombatCooldownCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                UIState.OnPlayerTargetChanged += SetupTarget;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
                SpacetimeService.conn.Db.AbilityState.OnInsert += AbilityState_OnInsert;
                SpacetimeService.conn.Db.AbilityState.OnUpdate += AbilityState_OnUpdate;
                SpacetimeService.conn.Db.AbilityState.OnDelete += AbilityState_OnDelete;

                SetupTarget();
                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.ToolbeltInventoryIndex));
                SetupHunting(AbilityState.GetForCombatActionId(GameAction.AutoAttackAction.HuntingActionId));
            }
            void IMountingListener.ElementWillUnmount()
            {
                UIState.OnPlayerTargetChanged -= SetupTarget;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
                SpacetimeService.conn.Db.AbilityState.OnInsert -= AbilityState_OnInsert;
                SpacetimeService.conn.Db.AbilityState.OnUpdate -= AbilityState_OnUpdate;
                SpacetimeService.conn.Db.AbilityState.OnDelete -= AbilityState_OnDelete;

                HuntingCooldownCountdown.Stop();
                CombatCooldownCountdown.Stop();
            }

            protected override Element Render()
            {
                var hunting = State.targetType != EnemyType.None && EnemyDesc.TryGet(State.targetType, out var enemyDesc) && enemyDesc.Huntable;
                return CombatActionButton.Create(
                    desc: new AbilityDesc
                    {
                        type = AbilityTypeEnum.CombatAction,
                        targetId = hunting || State.combatActionId <= 0 ? GameAction.AutoAttackAction.HuntingActionId : State.combatActionId
                    },
                    cooldown: Mathf.Max(Props.cooldown, hunting || State.combatActionId <= 0 ? State.huntingCooldown : State.combatCooldown),
                    forceDisabled: State.combatActionId <= 0 && State.targetType != EnemyType.None && !hunting,
                    action: SappyProps.Action);
            }

            private void SetupTarget() => SetTargetType(EnemyState.TryGet(UIState.PlayerTarget, out var enemyState) ? enemyState.EnemyType : EnemyType.None);

            private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
            {
                if (newRow.OwnerEntityId != Player.LocalEntityId || newRow.InventoryIndex != Player.ToolbeltInventoryIndex) return;

                Setup(newRow);
            }

            private void AbilityState_OnInsert(EventContext context, AbilityState row)
            {
                if (row.EntityId == State.huntingAbilityEntityId)
                {
                    SetupHunting(row);
                }
                else if (row.EntityId == State.combatAbilityEntityId)
                {
                    SetupCombat(row);
                }
            }

            private void AbilityState_OnUpdate(EventContext context, AbilityState oldRow, AbilityState newRow)
            {
                if (newRow.EntityId == State.huntingAbilityEntityId)
                {
                    SetupHunting(newRow);
                }
                else if (newRow.EntityId == State.combatAbilityEntityId)
                {
                    SetupCombat(newRow);
                }
            }

            private void AbilityState_OnDelete(EventContext context, AbilityState row)
            {
                if (row.EntityId == State.huntingAbilityEntityId)
                {
                    SetupHunting(null);
                }
                else if (row.EntityId == State.combatAbilityEntityId)
                {
                    SetupCombat(null);
                }
            }

            private void Setup(InventoryState state)
            {
                var combatWeaponType = state != null && state.TryGetPocketContents(InventoryState.WeaponPocketIndex, out var combatPocket) && combatPocket.ItemType == ItemType.Item && WeaponDesc.TryGet(combatPocket.ItemId, out var combatWeapon) ? combatWeapon.WeaponType : 0;
                var combatActionDesc = combatWeaponType > 0 ? CombatActionDesc.Enumerator.FirstOrDefault(desc => desc.AutoCast && desc.WeaponTypeRequirements.FirstOrDefault() == combatWeaponType) : null;
                SetCombatActionId(combatActionDesc?.Id ?? 0);
            }

            private void SetCombatActionId(int value)
            {
                RishSetCombatActionId(value);

                SetupCombat(AbilityState.GetForCombatActionId(value));
            }

            private void SetupHunting(AbilityState state)
            {
                SetHuntingAbilityEntityId(state?.EntityId ?? 0);

                var cooldown = GetCooldown(state);
                HuntingCooldownCountdown.Stop();
                SetHuntingCooldown(cooldown);
                if (cooldown > 0)
                {
                    HuntingCooldownCountdown = DoMotion.Tween(Sappy.GetHuntingCooldown, SappyState.SetHuntingCooldown, 0, cooldown, Ease.Linear);
                }
            }
            private void SetupCombat(AbilityState state)
            {
                SetCombatAbilityEntityId(state?.EntityId ?? 0);

                var cooldown = GetCooldown(state);
                CombatCooldownCountdown.Stop();
                SetCombatCooldown(cooldown);
                if (cooldown > 0)
                {
                    CombatCooldownCountdown = DoMotion.Tween(Sappy.GetCombatCooldown, SappyState.SetCombatCooldown, 0, cooldown, Ease.Linear);
                }
            }

            private static float GetCooldown(AbilityState state)
            {
                float cooldown;
                if (state != null)
                {
                    var cooldownState = state.Cooldown;
                    cooldown = cooldownState.Cooldown - (ServerTime.CurrentTime - (long)cooldownState.Timestamp) * 0.001f;
                }
                else
                {
                    cooldown = 0;
                }
                return cooldown;
            }

            [SapTarget]
            private float GetHuntingCooldown() => State.huntingCooldown;
            [SapTarget]
            private float GetCombatCooldown() => State.combatCooldown;
        }

        [RishValueType]
        public struct AutoAttackActionButtonProps
        {
            public float cooldown;
            public Action action;
        }

        [RishValueType]
        public struct AutoAttackActionButtonState
        {
            public EnemyType targetType;
            public int combatActionId;
            public ulong huntingAbilityEntityId;
            public ulong combatAbilityEntityId;
            public float huntingCooldown;
            public float combatCooldown;
        }
    }
}