using System.Collections;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

public class SetHomeAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.SetHome;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.SetHome;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.SetHome.GetLayer();
    }

    /// <summary>
    /// Note: copied from <see cref="EmoteAnimator"/> as a temporary animation solution
    /// </summary>
    /// <param name="ev"></param>
    /// <param name="player"></param>
    /// <param name="animator"></param>
    /// <returns></returns>
    public override IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        var request = ((Reducer.SetHome)reducer).Request;
        var start = ServerTime.CurrentTime;
        var end = start;

        // var args = (SetHomeArgsStruct)ev.Args;
        // var request = args.Request;
        var emote = SpacetimeService.conn.Db.EmoteDesc.Iter().Where(e => e.Name == "Salute").FirstOrDefault();
        if (emote != null)
        {
            var animation = emote.Animation;

            // if (UserPrefs.EmoteTargetsCursor)
            // {
            //     if (request.Face != null)
            //     {
            //         var face = ((SmallHexTile)request.Face).Coordinates.ToCenterPosition();
            //         yield return AnimationUtil.TurnToFace(face, player.transform, animator);
            //     }
            // }

            player.Animator.PlayActionAnimation(AnimatedPlayerAction.Emote, Layer);
            animator.CrossFade(animation, 0.1f);
            if (emote.Duration <= 0f)
            {
                yield return new WaitForSeconds(float.MaxValue);
            }
            else
            {
                yield return new WaitForSeconds(emote.Duration);
            }
        }
    }
}