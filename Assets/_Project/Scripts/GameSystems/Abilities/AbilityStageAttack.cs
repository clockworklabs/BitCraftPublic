using BitCraft.Combat;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityStageAttack : AbilityBase
{
    public override string Title => $"Attack {{0}}|~{TargetName}";

    private ulong EnemyEntityId => TargetEntityId == 0 ? TargetManager.TargetEntityId : TargetEntityId;
    private string TargetName => EnemyState?.Description.Name ?? PlayerState.Get(EnemyEntityId)?.Username ?? "Target";
    private EnemyState EnemyState => EnemyState.Get(EnemyEntityId);

    private ulong TargetEntityId;

    public AbilityStageAttack(ulong selectedEntityId = 0)
    {
        TargetEntityId = selectedEntityId;
    }

    public override bool IsEnabled()
    {
        if (EnemyState == null)
        {
            if (!DuelState.CanAttackPlayer(TargetEntityId == 0 ? TargetManager.TargetEntityId : TargetEntityId))
            {
                // Not an enemy
                return false;
            }
        }

        if (HealthState.Get(EnemyEntityId).Health <= 0)
        {
            // Already dead
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "";
            return false;
        }

        var weapon = WeaponUtil.GetWeaponForEnemy(Player.Local.State, EnemyState);
        if (weapon == null)
        {
            errorMessage = "You don't have the right weapon for this target";
            return false;
        }

        errorMessage = "";
        return true;
    }


    protected override void Execute()
    {
        var baseActionType = Player.Local.BaseActionState.ActionType;
        if (baseActionType != PlayerActionType.None &&
            !BitCraft.WasdController.IsMoving && (baseActionType == PlayerActionType.PlayerMove || baseActionType == PlayerActionType.DeployableMove))
        {
            RequestManager.Shared.PlayerCancel();
        }

        CombatManager.UnstageCurrent();
        CombatManager.AutomaticApproach = !BitCraft.WasdController.IsMoving;
        CombatManager.Start();
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: !BitCraft.WasdController.IsMoving, priority: 1000);
    }

    #region ActionBar

    public override void ActionBarData(out AbilityType abilityType, out string spriteAsset, out string iconAsset, out string actionIconAsset, out int quantity)
    {
        abilityType = new AbilityType.AutoAttack(new SpacetimeDB.Unit());
        spriteAsset = string.Empty;
        actionIconAsset = string.Empty;
        quantity = 0;

        WeaponDesc weapon = WeaponUtil.GetWeapon(Player.Local.State);

        if (EnemyState != null && EnemyState.Description.Huntable)
        {
            var huntingWeapon = WeaponUtil.GetHuntingWeapon(Player.Local.State);
            if (huntingWeapon != null)
            {
                weapon = huntingWeapon;
            }
        }

        if (weapon == null)
        {
            // No bow, no weapon equipped.
            iconAsset = string.Empty;
        }
        else
        {
            // Find autocast icon
            var action = SpacetimeService.conn.Db.CombatActionDesc.Iter().FirstOrDefault(a => a.AutoCast && a.WeaponTypeRequirements.Contains(weapon.WeaponType));
            iconAsset = action.IconAssetName;
        }
    }

    public override void RegisterUICallbacks(System.Action refresh)
    {
        base.RegisterUICallbacks(refresh);
        SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
        UIState.OnPlayerTargetChanged += UIState_OnPlayerTargetChanged;
    }

    public override void UnregisterUICallbacks()
    {
        base.UnregisterUICallbacks();
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
        UIState.OnPlayerTargetChanged -= UIState_OnPlayerTargetChanged;
    }

    private void UIState_OnPlayerTargetChanged()
    {
        RefreshUI?.Invoke();
    }

    private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
    {
        if (newRow.EntityId == Player.Local.Toolbelt.EntityId)
        {
            // Weapon possibly changed, refresh icon for auto-attack
            RefreshUI?.Invoke();
        }
    }

    #endregion

}