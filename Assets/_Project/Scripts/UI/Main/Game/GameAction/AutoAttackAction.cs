using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class AutoAttackAction : RishElement<AutoAttackActionProps, AutoAttackActionState>, IMountingListener
        {
            public static int HuntingActionId { get; } = CombatActionDesc.HuntingActionDesc?.Id ?? 0;
            private static string HuntingActionSpriteAddress { get; } = CombatActionDesc.HuntingActionDesc?.IconAssetName;

            void IMountingListener.ElementDidMount()
            {
                UIState.OnPlayerTargetChanged += SetupTarget;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;

                SetupTarget();
                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.ToolbeltInventoryIndex));
            }
            void IMountingListener.ElementWillUnmount()
            {
                UIState.OnPlayerTargetChanged -= SetupTarget;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
            }

            protected override Element Render()
            {
                var hunting = State.huntingTarget || State.combatActionId <= 0;
                var actionId = hunting ? HuntingActionId : State.combatActionId;
                var actionSpriteAddress = hunting ? (RishString)HuntingActionSpriteAddress : State.combatActionSpriteAddress;

                var content = Content.Create(
                    visualState: Props.visualState,
                    spriteAddress: actionSpriteAddress,
                    blockRaycast: Props.interactable,
                    active: Props.active,
                    error: Props.error,
                    cooldown: Props.cooldown,
                    globalCooldown: Props.globalCooldown);

                if (Props.interactable)
                {
                    return CombatTooltip.Create(id: actionId, showFinalValues: Props.visualState != VisualState.Display, content: content);
                }

                return content;
            }

            private void SetupTarget() =>
                SetHuntingTarget(EnemyState.TryGet(UIState.PlayerTarget, out var enemyState) && EnemyDesc.TryGet(enemyState.EnemyType, out var enemyDesc) && enemyDesc.Huntable);

            private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
            {
                if (newRow.OwnerEntityId != Player.LocalEntityId || newRow.InventoryIndex != Player.ToolbeltInventoryIndex) return;

                Setup(newRow);
            }

            private void Setup(InventoryState state)
            {
                int combatWeaponId;
                int combatActionId;
                string combatActionIcon;
                if (state == null)
                {
                    combatWeaponId = 0;
                    combatActionId = 0;
                    combatActionIcon = null;
                }
                else
                {
                    if (state.TryGetPocketContents(InventoryState.WeaponPocketIndex, out var combatPocket) && combatPocket.ItemType == ItemType.Item && WeaponDesc.TryGet(combatPocket.ItemId, out var combatWeapon))
                    {
                        combatWeaponId = combatWeapon.ItemId;
                        var combatActionDesc = CombatActionDesc.Enumerator.FirstOrDefault(desc => desc.AutoCast && desc.WeaponTypeRequirements.FirstOrDefault() == combatWeapon.WeaponType);
                        combatActionId = combatActionDesc?.Id ?? 0;
                        combatActionIcon = combatActionDesc?.IconAssetName;
                    }
                    else
                    {
                        combatWeaponId = 0;
                        combatActionId = 0;
                        combatActionIcon = null;
                    }

                }

                SetCombatWeaponId(combatWeaponId);
                SetCombatActionId(combatActionId);
                SetCombatActionSpriteAddress(combatActionIcon);
            }
        }

        [RishValueType]
        public struct AutoAttackActionProps
        {
            public VisualState visualState;
            public bool interactable;
            public bool active;
            public ErrorType error;
            public float cooldown;
            public float globalCooldown;
        }

        [RishValueType]
        public struct AutoAttackActionState
        {
            public int combatWeaponId;
            public bool huntingTarget;
            public int combatActionId;
            public RishString combatActionSpriteAddress;
        }
    }
}