using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;

public class ProspectAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => false;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Prospect;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.ProspectStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Prospect.GetLayer();
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        if (!(reducer is Reducer.ProspectStart))
        {
            return null;
        }

        var prospectingId = ((Reducer.ProspectStart)reducer).ProspectingId;
        var prospectingDesc = SpacetimeService.conn.Db.ProspectingDesc.Id.Find(prospectingId);
        return new ProgressBarInfo
        {
            seconds = prospectingDesc.ProspectingDuration,
            description = $"Prospecting"
        };
    }


    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        base.OnEnd(player, animator, completed);
        // If we're on a boat and fishing, re-enter our deployable animation
        if (player.Deployable != null)
        {
            player.Animator.SetDeployableAnimatorValues(player, player.Deployable);
            player.IKManager.EnableHandIK(true);
        }
    }

    public override (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(
        Reducer reducer, Player player, Animator animator)
    {

        var prospectingId = ((Reducer.ProspectStart)reducer).ProspectingId;
        var prospectingDesc = SpacetimeService.conn.Db.ProspectingDesc.Id.Find(prospectingId);

        return (AnimatedPlayerAction.Prospect, prospectingDesc.ProspectingDuration, null, null);
    }
}