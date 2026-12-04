using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;

public class PlaceableInteractHandler : TransactionHandler<PlayerPlaceableInteractRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlaceableInteract += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerPlaceableInteractRequest request)
    {
        if (!Player.IsLocal(actorId) ||
            !PlaceableInteractionDesc.TryGet(request.InteractionId, out var interaction) ||
            !HealthState.TryGet(request.TargetEntityId, out var healthState) ||
            healthState.Health <= 0f)
        {
            return;
        }

        var ability = new AbilityPlaceableInteract(request.TargetEntityId, interaction);
        if (ability.Evaluate(out _))
        {
            RequestManager.Shared.PlaceableInteract(request.TargetEntityId, interaction, request.Timestamp);
            return;
        }

        Player.Local?.Animator.EndRequest(PlayerActionType.InteractPlaceable);
        UIState.HideActionProgress();
    }
}