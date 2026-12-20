using BitCraft;
using BitCraft.Combat;
using BitCraft.Spacetime;
using System;
using System.Linq;
using UnityEngine;

public class AbilityCombatAction : AbilityBase
{
    public override string Title => CombatAction.Name;
    protected override bool EvaluateBeforePathfinding => true;

    protected override float ActivationRange
    {
        get
        {
            var range = (float)CombatAction.Range;
            var enemy = EnemyState.Get(TargetManager.TargetEntityId);
            if (enemy != null)
            {
                range += enemy.Description.Radius;
                range += 0.5f; // Player radius
            }

            return range;
        }
    }

    private bool Autocast { get; set; }

    protected override FloatHexTile Target
    {
        get
        {
            var vem = MainSceneController.Shared.VisibleEntityManager;
            if (vem.GetEntityPosition(TargetManager.TargetEntityId, out var pos))
            {
                return FloatHexTile.FromPosition(pos, Player.Local.FloatCoordinates.Dimension);
            }

            // No Target? For now return player's own position.
            return Player.Local.LocalFloatCoordinates;
        }
    }

    private int _combatActiondId;

    public int CombatActionId => Autocast ? ((AbilityType.CombatAction)AbilityState?.Ability)?.CombatAction_ ?? 0 : _combatActiondId;

    private ActionBarState ActionToolbarState
    {
        get
        {
            if (Autocast)
            {
                // Not on action bar
                return null;
            }

            return SpacetimeService.conn.Db.ActionBarState.PlayerEntityId.Filter(Player.LocalEntityId)
                .Where(a => a.Ability switch
                {
                    AbilityType.CombatAction ability => ability.CombatAction_ == CombatActionId,
                    _ => false
                }).FirstOrDefault();
        }
    }

    private CombatActionDesc CombatAction => CombatActionDesc.Get(CombatActionId);

    public AbilityState AbilityState
    {
        get
        {
            if (Autocast)
            {
                return AbilityState.GetAutocastForEnemy(TargetManager.TargetEntityId);
            }

            return AbilityState.Get(ActionToolbarState.AbilityEntityId);
        }
    }

    public AbilityCombatAction(int combatActionId, bool autocast = false)
    {
        Autocast = autocast;
        _combatActiondId = combatActionId;
    }

    public static AbilityCombatAction AutocastAction()
    {
        return new AbilityCombatAction(0, true);
    }

    public bool TryFollowTarget()
    {
        return CombatManager.CanAutomaticallyApproachTarget && Pathfind(null);
    }

    public override bool TryExecute(out string errorMessage, bool isAutomatic = false)
    {
        if (isAutomatic)
        {
            return CombatManager.CanAutomaticallyApproachTarget ? base.TryExecute(out errorMessage, true) : TryExecuteNoPathfinding(out errorMessage);
        }

        if (!EvaluateForPathfinding(out errorMessage))
        {
            return false;
        }

        CombatManager.AutomaticApproach = !WasdController.IsMoving;

        return CombatManager.CanAutomaticallyApproachTarget
            ? base.TryExecute(out errorMessage, isAutomatic)
            : TryExecuteNoPathfinding(out errorMessage);
    }

    public override bool IsEnabled()
    {
        if (TargetManager.TargetEntityId == 0)
        {
            // No target
            return false;
        }

        if (CombatAction == null)
        {
            // Not a combat action
            return false;
        }

        if (!Autocast && ActionToolbarState == null)
        {
            // Not mapped on any action bar
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        return Evaluate(out errorMessage, checkExecutionReadiness: true);
    }

    protected override bool EvaluateForPathfinding(out string errorMessage)
    {
        return Evaluate(out errorMessage, checkExecutionReadiness: false);
    }

    private bool Evaluate(out string errorMessage, bool checkExecutionReadiness)
    {
        if (!IsEnabled())
        {
            errorMessage = "";
            return false;
        }

        var combatAction = new AbilityType.CombatAction(CombatActionId);
        if (!AbilityUnlockDesc.Evaluate(combatAction, out errorMessage))
        {
            return false;
        }

        var actionDesc = CombatAction;

        if (!WeaponUtil.MeetRequirements(Player.Local.State, actionDesc, out errorMessage))
        {
            return false;
        }

        if (EnemyState.TryGet(TargetManager.TargetEntityId, out var enemy))
        {
            var contributionLock = SpacetimeService.conn.Db.CrumbTrailContributionLockState.EntityId.Find(TargetManager.TargetEntityId);
            if (contributionLock != null)
            {
                var prospecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
                if (prospecting == null || prospecting.CrumbTrailEntityId != contributionLock.CrumbTrailEntityId)
                {
                    if (SpacetimeService.conn.Db.CrumbTrailContributionSpentState.PlayerAndCrumbEntityId.Filter((Player.LocalEntityId, contributionLock.CrumbTrailEntityId)).FirstOrDefault() != null)
                    {
                        errorMessage = "You've already interacted all you can with this target";
                    }
                    else
                    {
                        errorMessage = "You must have helped find this target to be able to interact with it";
                    }

                    return false;
                }
            }

            if (enemy.Description.Huntable)
            {
                var weapon = WeaponUtil.GetHuntingWeapon(Player.Local.State);
                if (weapon == null)
                {
                    errorMessage = "You need a hunting weapon to attack this type of enemy!!!";
                    return false;
                }

                if (!actionDesc.WeaponTypeRequirements.Contains(weapon.WeaponType))
                {
                    errorMessage = "You cannot use this action with your currently equipped hunting weapon!!!";
                    return false;
                }
            }
            else
            {
                var weapon = WeaponUtil.GetWeapon(Player.Local.State);
                if (weapon == null)
                {
                    errorMessage = "You need a different type of weapon to attack this enemy!!!";
                    return false;
                }

                if (!actionDesc.WeaponTypeRequirements.Contains(weapon.WeaponType))
                {
                    errorMessage = "You cannot use this action with your currently equipped weapon!!!";
                    return false;
                }
            }

            var immunity = SpacetimeService.conn.Db.CombatImmunityState.EntityId.Find(enemy.EntityId);
            if (immunity != null)
            {
                if (immunity.CrumbTrailEntityId.HasValue)
                {
                    var prospecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
                    if (prospecting == null)
                    {
                        errorMessage = "You need to participate to the prospecting to attack this enemy";
                        return false;
                    }

                    if (prospecting.CrumbTrailEntityId != immunity.CrumbTrailEntityId.Value)
                    {
                        errorMessage = "You did not participate in the right prospecting to hunt this quarry";
                        return false;
                    }

                    var immunityLeft = immunity.ImmunityEndTimestamp.MicrosecondsSinceUnixEpoch / 1000 - ServerTime.CurrentTime;
                    if (immunityLeft > 0)
                    {
                        immunityLeft /= 1000;
                        errorMessage = $"You have to wait {{0}} {{1}} before attacking this enemy|~{immunityLeft}|~{(immunityLeft > 1 ? "seconds" : "second")}";
                        return false;
                    }
                }
            }
        }

        // Start combat immediately for dynamic pathfinding even if ability is under cooldown or you're out of stamina
        CombatManager.Stage(this);

        if (!checkExecutionReadiness)
        {
            errorMessage = "";
            return true;
        }

        var underCooldown = AbilityState.RemainingCooldownPercent(CombatAction.IgnoreGlobalCooldown) > 0f;
        if (underCooldown)
        {
            // Silent error: Action is under cooldown
            errorMessage = "";
            return false;
        }

        // Don't allow selecting the action if out of stamina
        if (Player.Local.State.Stamina < CombatAction.StaminaUse)
        {
            // Silent error: Not enough stamina;
            errorMessage = "";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        var baseActionType = Player.Local.BaseActionState.ActionType;
        var attackActionDesc = SpacetimeService.conn.Db.PlayerActionDesc.ActionTypeId.Find((int)PlayerActionType.Attack);
        var canAttackDuringBaseAction = baseActionType == PlayerActionType.None ||
                                        attackActionDesc?.AllowedConcurrentActionIds.Contains((int)baseActionType) == true;
        if (!canAttackDuringBaseAction)
        {
            // Attacks run on the upper-body layer, so compatible base actions (such as movement)
            // should keep running. Incompatible actions still need to be cancelled before attacking.
            RequestManager.Shared.PlayerCancel();
        }

        // Dismount if needed
        if (Player.Local.Deployable != null)
        {
            if (!IAttackableEntity.TryGet(TargetManager.TargetEntityId, out var attackable) || !attackable.Huntable || !Player.Local.Deployable.Description.AllowHunting)
            {
                // No attacking from a deployable, dismount if needed
                RequestManager.Shared.DismountDeployable(Player.Local.Deployable.LocalFloatCoordinates, Player.Local.IsPassenger);
            }
        }

        // Update local timestamp with minimal values until we can get the updated value from the server
        // Note: we only receive the updated timetamps after the attack connects post lead-in, so we will wait slightly more before re-attempting an attack
        var paddedLeadIn = CombatAction.LeadInTime + 0.25f;
        AbilityState.ApplyLocalTimestamps(paddedLeadIn, Mathf.Min(paddedLeadIn, CombatAction.GlobalCooldown));

        // Stop moving for stationary attacks
        if (!CombatAction.CanMoveDuringLeadIn)
        {
            Player.Local.StopMove();
        }

        // Trigger attack
        RequestManager.Shared.Attack(CombatActionId, TargetManager.TargetEntityId);

        OnExecuted?.Invoke(this);
    }

    // No contextual for combat actions, they can only live in the action bar

    #region ActionBar

    public override void ActionBarData(out AbilityType abilityType, out string spriteAsset, out string iconAsset, out string actionIconAsset, out int quantity)
    {
        abilityType = new AbilityType.CombatAction(CombatActionId);
        spriteAsset = string.Empty;
        iconAsset = CombatAction.IconAssetName;
        actionIconAsset = string.Empty;
        quantity = 0;
    }

    #endregion
}