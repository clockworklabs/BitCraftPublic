using System;
using System.Linq;
using BitCraft.Combat;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class CombatActionButton : RishElement<CombatActionButtonProps, CombatActionButtonState>, IMountingListener, IPropsListener<CombatActionButtonProps>
        {
            private CountdownId ActivationCountdown { get; set; }
            private TweenAnimationId<float> GlobalCooldownCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.CombatState.OnUpdate += CombatState_OnUpdate;
                SpacetimeService.conn.Db.StaminaState.OnUpdate += StaminaState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
                CombatManager.OnCombat += OnCombat;
                CombatManager.OnStagedActionChange += OnStagedActionChange;
                CombatManager.OnOngoingStagedActionChange += SetOngoingId;

                OnCombat(CombatManager.IsInCombat);
                Setup(CombatState.Get(Player.LocalEntityId));
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.CombatState.OnUpdate -= CombatState_OnUpdate;
                SpacetimeService.conn.Db.StaminaState.OnUpdate -= StaminaState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
                CombatManager.OnCombat -= OnCombat;
                CombatManager.OnStagedActionChange -= OnStagedActionChange;
                CombatManager.OnOngoingStagedActionChange -= SetOngoingId;

                ActivationCountdown.Stop();
                GlobalCooldownCountdown.Stop();
            }

            void IPropsListener<CombatActionButtonProps>.PropsDidChange(CombatActionButtonProps? prev)
            {
                if (prev.HasValue && prev.Value.desc.targetId == Props.desc.targetId) return;

                var combatActionDesc = CombatActionDesc.Get(Props.desc.targetId);
                SetUsesGlobalCooldown(!combatActionDesc.IgnoreGlobalCooldown);
                SetStaminaRequirement(combatActionDesc.StaminaUse);
                SetIsAutoAttack(combatActionDesc.AutoCast);
                var weaponTypeRequirement = combatActionDesc.WeaponTypeRequirements.FirstOrDefault();
                SetWeaponTypeRequirement(weaponTypeRequirement);
                SetIsHunting(WeaponTypeDesc.Get(weaponTypeRequirement)?.Hunting ?? false);
                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.ToolbeltInventoryIndex));
                Setup(StaminaState.Get(Player.LocalEntityId));
                OnStagedActionChange(CombatManager.StagedAbility);
            }
            void IPropsListener<CombatActionButtonProps>.PropsWillChange() { }

            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                isDisabled: Props.forceDisabled || Props.cooldown > 0 || State.globalCooldownT > 0 || !State.weaponEquipped || !State.hasStamina,
                normal: CreateContent(GameAction.VisualState.Normal),
                hovered: CreateContent(GameAction.VisualState.Hovered),
                pressed: CreateContent(GameAction.VisualState.Pressed),
                disabled: CreateContent(State.weaponEquipped && !Props.forceDisabled ? GameAction.VisualState.Normal : GameAction.VisualState.Disabled));

            [RequiresManagedContext]
            private Element CreateContent(GameAction.VisualState visualState)
            {
                var cooldown = Mathf.Max(Props.cooldown, 0);
                var globalCooldown = State.usesGlobalCooldown ? State.globalCooldown * State.globalCooldownT : 0;
                var showGlobalCooldown = globalCooldown > cooldown;

                return GameAction.Create(
                    visualState: visualState,
                    interactable: true,
                    active: State.activated || (State.stagedId <= 0 ? State.isAutoAttack && State.inCombat : State.stagedId == Props.desc.targetId),
                    ongoing: State.ongoingId == Props.desc.targetId,
                    desc: Props.desc,
                    error: State.hasStamina ? GameAction.ErrorType.None : GameAction.ErrorType.NotEnoughStamina,
                    cooldown: showGlobalCooldown ? 0 : cooldown,
                    globalCooldown: showGlobalCooldown ? State.globalCooldownT : 0);
            }

            private void CombatState_OnUpdate(EventContext context, CombatState oldRow, CombatState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void StaminaState_OnUpdate(EventContext context, StaminaState oldRow, StaminaState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
            {
                if (newRow.OwnerEntityId != Player.LocalEntityId || newRow.InventoryIndex != Player.ToolbeltInventoryIndex) return;

                Setup(newRow);
            }

            private void OnCombat(bool value) => SetInCombat(value);

            private void OnStagedActionChange(AbilityBase ability)
            {
                var id = ability is AbilityCombatAction abilityCombatAction
                    ? abilityCombatAction.CombatActionId
                    : 0;
                SetStagedId(id);

                var activated = id == Props.desc.targetId;
                SetActivated(activated);
            }

            private void SetActivated(bool value) => SetActivated(value, false);
            private void SetActivated(bool value, bool forceOverride)
            {
                if (!value && !forceOverride) return;

                RishSetActivated(value);

                ActivationCountdown.Stop();
                if (value)
                {
                    ActivationCountdown = DoMotion.Countdown(0.2f, Sappy.ClearActivated);
                }
            }
            [SapTarget]
            private void ClearActivated() => SetActivated(false, true);

            private void Setup(CombatState state)
            {
                float globalCooldown;
                if (state?.GlobalCooldown == null)
                {
                    globalCooldown = 0;
                }
                else
                {
                    var cooldownState = state.GlobalCooldown;
                    globalCooldown = cooldownState.Cooldown - (ServerTime.CurrentTime - (long)cooldownState.Timestamp) * 0.001f;
                }

                GlobalCooldownCountdown.Stop();
                SetGlobalCooldown(globalCooldown);
                if (globalCooldown > 0)
                {
                    SetGlobalCooldownT(1);
                    GlobalCooldownCountdown = DoMotion.Tween(Sappy.GetGlobalCooldownT, SappyState.SetGlobalCooldownT, 0, globalCooldown, Ease.Linear);
                }
                else
                {
                    SetGlobalCooldownT(0);
                }
            }

            private void Setup(StaminaState state) => SetHasStamina((state?.Stamina ?? 0) >= State.staminaRequirement * (State.weaponEquipped ? State.weaponStaminaMultiplier : 1));

            private void Setup(InventoryState state)
            {
                var pocketContents = state?.GetPocketContents(State.isHunting ? InventoryState.HuntingToolPocketIndex : InventoryState.WeaponPocketIndex);
                bool weaponEquipped;
                float weaponStaminaMultiplier;
                if (pocketContents != null && pocketContents.ItemType == ItemType.Item)
                {
                    if (WeaponDesc.TryGet(pocketContents.ItemId, out var weaponDesc) && weaponDesc.WeaponType == State.weaponTypeRequirement)
                    {
                        weaponEquipped = true;
                        weaponStaminaMultiplier = weaponDesc.StaminaUseMultiplier;
                    }
                    else
                    {
                        weaponEquipped = false;
                        weaponStaminaMultiplier = 0;
                    }
                }
                else
                {
                    weaponEquipped = false;
                    weaponStaminaMultiplier = 0;
                }

                SetWeaponEquipped(weaponEquipped);
                SetWeaponStaminaMultiplier(weaponStaminaMultiplier);
            }

            [SapTarget]
            private float GetGlobalCooldownT() => State.globalCooldownT;
        }

        [RishValueType]
        public struct CombatActionButtonProps
        {
            public AbilityDesc desc;
            public float cooldown;
            public bool forceDisabled;
            public Action action;
        }

        [RishValueType]
        public struct CombatActionButtonState
        {
            public bool inCombat;
            public bool usesGlobalCooldown;
            public float staminaRequirement;
            public bool isAutoAttack;
            public int weaponTypeRequirement;
            public bool isHunting;
            public bool hasStamina;
            public bool weaponEquipped;
            public float weaponStaminaMultiplier;
            public float globalCooldown;
            public float globalCooldownT;
            public int stagedId;
            public bool activated;
            public int ongoingId;
        }
    }
}