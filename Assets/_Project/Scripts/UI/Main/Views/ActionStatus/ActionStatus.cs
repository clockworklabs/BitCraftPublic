using BitCraft.Spacetime;
using Motion;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus : RishElement<NoProps, ActionHUDState>, IMountingListener
    {
        public enum IconSize { Wide, Square, Slim }

        private CountdownId ClearCountdown { get; set; }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate += OnPlayerActionUpdate;

            Setup(PlayerActionState.GetBaseLayer(Player.LocalEntityId));
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= OnPlayerActionUpdate;

            ClearCountdown.Stop();
        }

        protected override Element Render() => State.actionType switch
        {
            // PlayerActionType.DestroyPaving => expr, // TODO?
            PlayerActionType.Extract => ExtractProgressiveAction.Create(targetEntityId: State.targetEntityId, recipeId: State.recipeId, duration: State.duration),
            PlayerActionType.PaveTile => PavingTimedAction.Create(targetEntityId: State.targetEntityId, startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.Build => BuildProgressiveAction.Create(targetEntityId: State.targetEntityId, recipeId: State.recipeId, duration: State.duration),
            PlayerActionType.Deconstruct => DeconstructTimedAction.Create(recipeId: State.recipeId, startTimeMs: State.startTimeMs, duration: State.duration),
            // PlayerActionType.RepairBuilding => expr, // TODO Progressive
            PlayerActionType.ResupplyClaim => ResupplyClaimTimedAction.Create(targetEntityId: State.targetEntityId, startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.Terraform => TerraformProgressiveAction.Create(targetEntityId: State.targetEntityId, recipeId: State.recipeId, duration: State.duration),
            PlayerActionType.DeployDeployable => DeployableTimedAction.Create(startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.StoreDeployable => DeployableTimedAction.Create(startTimeMs: State.startTimeMs, duration: State.duration, action: DeployableTimedAction.Action.Store),
            PlayerActionType.Teleport => TeleportTimedAction.Create(startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.Death => DeathTimedAction.Create(startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.Craft => CraftProgressiveAction.Create(targetEntityId: State.targetEntityId, recipeId: State.recipeId, duration: State.duration),
            PlayerActionType.ConvertItems => ConvertItemsTimedAction.Create(recipeId: State.recipeId, startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.ResupplyEmpireNode => ResupplyEmpireNodeTimedAction.Create(targetEntityId: State.targetEntityId, startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.PlacePillarShaping => PillarShapingTimedAction.Create(targetEntityId: State.targetEntityId, startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.PlacePlaceable => PlaceablePlaceTimedAction.Create(recipeId: State.recipeId, startTimeMs: State.startTimeMs, duration: State.duration),
            PlayerActionType.InteractPlaceable => PlaceableInteractProgressiveAction.Create(targetEntityId: State.targetEntityId, recipeId: State.recipeId, duration: State.duration),
            // PlayerActionType.DestroyPillarShaping => expr, // TODO?
            _ => Element.Null
        };

        private void OnPlayerActionUpdate(EventContext ctx, PlayerActionState oldValue, PlayerActionState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId || newValue.Layer != PlayerActionLayer.Base) return;

            Setup(newValue);
        }

        private void Setup(PlayerActionState state)
        {
            if (State.actionType == PlayerActionType.Death)
            {
                if (ServerTime.CurrentTime < State.startTimeMs + (long)(State.duration * 1000))
                {
                    // Anything happening after death is ignored until the meter is spent.
                    return;
                }
            }

            ClearCountdown.Stop();

            if (state == null || state.LastActionResult == PlayerActionResult.Cancel || state.ClientCancel)
            {
                SetActionType(PlayerActionType.None);
                return;
            }

            SetActionType(state.ActionType);
            var duration = state.DurationFloat;
            if (duration > 0f && duration < 1f)
            {
                // This is an awfully short timer, lets take the current server time as the starting point to ignore latency and network fluctuation
                SetStartTimeMs(ServerTime.CurrentTime);
            }
            else
            {
                SetStartTimeMs((long)(state?.StartTime ?? 0));
            }
            SetDuration(duration);
            SetTargetEntityId(state.Target ?? 0);
            SetRecipeId(state.RecipeId ?? 0);

            if (duration > 0)
            {
                ClearCountdown = DoMotion.Countdown(duration + 1, ClearAction);
            }
        }

        private void ClearAction() => SetActionType(PlayerActionType.None);
    }

    [RishValueType]
    public struct ActionHUDState
    {
        public PlayerActionType actionType;
        public long startTimeMs;
        public float duration;
        public ulong targetEntityId;
        public int recipeId;
    }
}