using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using System;
using UnityEngine;
using System.Collections;
using BitCraft.StaticData;

namespace BitCraft.Combat
{
    public static class CombatManager
    {
        public static event Action<AbilityBase> OnStagedActionChange;
        public static event Action<int> OnOngoingStagedActionChange;
        public static event Action<bool> OnCombat;

        private static EnemyEntity Enemy
        {
            get
            {
                if (MainSceneController.Shared.VisibleEntityManager.Enemies.TryGetValue(TargetManager.TargetEntityId, out var enemy))
                {
                    return enemy;
                }

                return null;
            }
        }

        private static AbilityCombatAction AutocastAbility { get; set; }

        private static uint _timerId;

        public static bool? AutomaticApproach { get; set; }
        private static bool _lastAttackCanMoveDuringLeadIn = true;

        public static bool IsMovementBlockedDuringLeadIn => !_lastAttackCanMoveDuringLeadIn && RequestManager.Shared.IsQueued(PlayerActionType.Attack);

        public static bool CanAutomaticallyApproachTarget => !WasdController.IsMoving && (AutomaticApproach ?? !WasdController.IsControlScheme);

        private static uint TimerId
        {
            get => _timerId;
            set
            {
                if (_timerId == value) return;
                _timerId = value;
                OnCombat?.Invoke(_timerId != 0);
            }
        }

        private static int ongoingStagedAction;

        public static bool IsInCombat => TimerId != 0;

        private static AbilityBase _stagedAbility;

        public static AbilityBase StagedAbility
        {
            get => _stagedAbility;
            private set
            {
                if (_stagedAbility == value) return;
                _stagedAbility = value;
                OnStagedActionChange?.Invoke(value);
            }
        }

        public static bool Start()
        {
            if (TimerId != 0)
            {
                // Already started
                return false;
            }

            if (Enemy == null || Enemy.State == null)
            {
                if (!DuelState.CanAttackPlayer(TargetManager.TargetEntityId))
                {
                    return false;
                }
            }

            SetAutoAttackAbility();

            SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= PlayerActionState_OnUpdate;
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionState_OnUpdate;

            LocalPlayerAction.OnPlayerInitiatedMove -= OnPlayerInitiatedMove;
            LocalPlayerAction.OnPlayerInitiatedMove += OnPlayerInitiatedMove;

            UIState.OnPlayerTargetChanged -= UIState_OnPlayerTargetChanged;
            UIState.OnPlayerTargetChanged += UIState_OnPlayerTargetChanged;

            AbilityBase.OnExecuted -= OnExecutedAction;
            AbilityBase.OnExecuted += OnExecutedAction;

            TimerId = Timer.SetInterval(Interval.HundredMs, new TimerCallbacks { OnTick = _ => Update() });
            return true;
        }

        private static void PlayerActionState_OnUpdate(EventContext context, PlayerActionState oldRow, PlayerActionState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId)
            {
                return;
            }
            if (StagedAbility == null)
            {
                return;
            }

            if (newRow.ActionType == PlayerActionType.PlayerMove || newRow.ActionType == PlayerActionType.DeployableMove)
            {
                // ignore move outcomes to affect combat
                return;
            }

            if (newRow.LastActionResult == PlayerActionResult.Success)
            {
                if (oldRow.ActionType != PlayerActionType.Attack || newRow.RecipeId != ongoingStagedAction)
                {
                    return;
                }
                // Unstage after lead-in
                if (StagedAbility is AbilityCombatAction a && a.CombatActionId == ongoingStagedAction)
                {
                    // Keep the ongoing action until it is auto-unstaged
                    var desc = CombatActionDesc.Get(a.CombatActionId);
                    Zilean.StartRoutine(UnstageIn(a.CombatActionId, desc.LeadInTime));
                }
                else
                {
                    // This is no longer the staged action, therefore we're not waiting after this action anymore
                    SetOngoingStagedAction(0);
                }
            }
            else
            {
                // Re-attempt action
                SetOngoingStagedAction(0);
            }
        }

        static IEnumerator UnstageIn(int combatActionId, float time)
        {
            yield return new WaitForSeconds(time);
            if (StagedAbility is AbilityCombatAction a)
            {
                if (a.CombatActionId == combatActionId)
                {
                    StagedAbility = null;
                }
                if (ongoingStagedAction == combatActionId)
                {
                    SetOngoingStagedAction(0);
                }
            }
        }

        public static void UnstageCurrent()
        {
            SetAutoAttackAbility();
            if (ongoingStagedAction != 0)
            {
                if (StagedAbility != null && StagedAbility is AbilityCombatAction)
                {
                    var combatAbility = (AbilityCombatAction)StagedAbility;
                    if (combatAbility.AbilityState != null && combatAbility.CombatActionId == ongoingStagedAction)
                    {
                        RequestManager.Shared.PlayerCancel();
                        SetOngoingStagedAction(0);
                    }
                }
            }

            if (StagedAbility != null)
            {
                StagedAbility = null;
            }
        }

        public static void Stage(AbilityBase ability)
        {
            SetAutoAttackAbility();
            if (ability?.Title == AutocastAbility?.Title)
            {
                Start();
                return;
            }

            if (StagedAbility != ability)
            {
                StagedAbility = ability;
            }

            Start();
        }

        public static void Stop()
        {
            UnstageCurrent();

            if (TimerId != 0)
            {
                Timer.ClearInterval(TimerId);
                TimerId = 0;
            }

            SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= PlayerActionState_OnUpdate;
            UIState.OnPlayerTargetChanged -= UIState_OnPlayerTargetChanged;
            LocalPlayerAction.OnPlayerInitiatedMove -= OnPlayerInitiatedMove;
            AbilityBase.OnExecuted -= OnExecutedAction;
            AutomaticApproach = null;
        }

        private static void OnPlayerInitiatedMove(FloatHexTile destination) => Stop();

        private static void UIState_OnPlayerTargetChanged()
        {
            if (Enemy == null || Enemy.State == null)
            {
                if (!DuelState.CanAttackPlayer(TargetManager.TargetEntityId))
                {
                    Stop();
                    return;
                }
            }

            if (!SetAutoAttackAbility())
            {
                Stop();
            }
        }

        private static void OnExecutedAction(AbilityBase action)
        {
            if (action is AbilityCombatAction combatAction)
            {
                _lastAttackCanMoveDuringLeadIn = CombatActionDesc.Get(combatAction.CombatActionId).CanMoveDuringLeadIn;
            }

            if (action == StagedAbility)
            {
                if (action is AbilityCombatAction a)
                {
                    SetOngoingStagedAction(a.CombatActionId);
                }
                else
                {
                    StagedAbility = null;
                }
            }
        }

        private static bool SetAutoAttackAbility()
        {
            AutocastAbility = AbilityCombatAction.AutocastAction();
            return AutocastAbility != null;
        }

        private static void SetOngoingStagedAction(int actionId)
        {
            if (ongoingStagedAction != actionId)
            {
                ongoingStagedAction = actionId;
                OnOngoingStagedActionChange?.Invoke(actionId);
            }
        }

        private static void Update()
        {
            if (ongoingStagedAction != 0)
            {
                if (StagedAbility is AbilityCombatAction combatAbility)
                {
                    var action = CombatActionDesc.Get(combatAbility.CombatActionId);
                    var isMoving = Player.Local.Deployable != null
                        ? Player.Local.Deployable.IsMoving
                        : Player.Local.IsMoving;
                    if (action != null && action.CanMoveDuringLeadIn && CanAutomaticallyApproachTarget && !isMoving)
                    {
                        // Keep following mobile targets during the shot without evaluating the ability
                        // again, which would risk submitting a duplicate attack.
                        combatAbility.TryFollowTarget();
                    }
                }
                return;
            }

            if (StagedAbility != null)
            {
                if (!CanAutomaticallyApproachTarget)
                {
                    StagedAbility.TryExecuteNoPathfinding(out _);
                }
                else
                {
                    StagedAbility.TryExecute(out _, isAutomatic: true);
                }
                return;
            }

            // This can only happen while duelling and have the target become illegal (duel end) without changing it.
            if (AutocastAbility.AbilityState == null)
            {
                Stop();
                return;
            }

            if (!CanAutomaticallyApproachTarget)
            {
                AutocastAbility.TryExecuteNoPathfinding(out _);
            }
            else
            {
                AutocastAbility.TryExecute(out _, isAutomatic: true);
            }
        }
    }
}