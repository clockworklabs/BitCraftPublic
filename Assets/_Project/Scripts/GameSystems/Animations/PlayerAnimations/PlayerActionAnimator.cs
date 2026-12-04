using System.Collections;
using System.Collections.Generic;
using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

public enum AnimatedPlayerAction
{
    None = 0,
    Move = 0, //Move is a special case

    Craft = 1,
    GatherKneeling = 2,
    HammeringTable = 3,
    Chopping = 4,
    Mining = 5,
    Sawing = 6,
    Scythe = 7,
    Whittle = 8,
    Shovel = 9,
    Fish = 10,
    Scissors = 11,
    RollingPin = 12,
    CookingPot = 13,
    HammeringWall = 14,
    Hoe = 15,
    Chisel = 16,
    Quill = 17,
    RoundKnife = 18,
    FilletKnife = 19,
    TuningFork = 20,

    Prospect = 100,

    Emote = 1000,
    Sleep = 1002,
    Combat = 1003,
    Death = 1004,
    Eat = 1005,
    Teleport = 1006,

    ClimbUpHoist1 = 2000,
    ClimbUpHoist2 = 2001,
    ClimbUpStartFromSwim = 2002,
    ClimbUpStart = 2003,
    ClimbUpEnd = 2004,

    ClimbDownDrop1 = 2100,
    ClimbDownDrop2 = 2101,
    ClimbDownStart = 2102,
    ClimbDownEnd = 2103,
    ClimbDownEndSwim = 2104,
    ClimbDownDrop1Swim = 2105,

    ClimbStepUp = 2500,
    ClimbHoistSwim = 2501,

    CartIdle = 3000,
    CartPull = 3001,
    DeployableSit = 3002,
    DeployableKneel = 3003,
    DeployableStand = 3004,
    HorseRidingIdle = 3005,
    HorseRidingMove = 3006,

    //These aren't hooked up in AnimationController, but are useful in code
    WalkSwimTransition = 9000,
}

public struct ProgressBarInfo
{
    public float seconds;
    public string description;
}

public abstract class AbstractPlayerActionAnimator
{
    //This is a temporary hack to avoid static data changes in this PR
    protected static Dictionary<string, AnimatedPlayerAction> ActionNameToId = new Dictionary<string, AnimatedPlayerAction>()
    {
        { "Craft-Start", AnimatedPlayerAction.Craft },
        { "Gather-Start", AnimatedPlayerAction.GatherKneeling },
        { "Item-Hammer-Table", AnimatedPlayerAction.HammeringTable },
        { "Chop-Horizontal", AnimatedPlayerAction.Chopping },
        { "Chop-Ground", AnimatedPlayerAction.Mining },
        { "Saw-Start", AnimatedPlayerAction.Sawing },
        { "Scythe-Start", AnimatedPlayerAction.Scythe },
        { "Whittle-Start", AnimatedPlayerAction.Whittle },
        { "Shovel-Start", AnimatedPlayerAction.Shovel },
        { "Fish-Start", AnimatedPlayerAction.Fish },
        { "Scissors-Start", AnimatedPlayerAction.Scissors },
        { "Rolling-Pin-Start", AnimatedPlayerAction.RollingPin },
        { "Cooking-Pot-Start", AnimatedPlayerAction.CookingPot },
        { "Item-Hammer-Wall", AnimatedPlayerAction.HammeringWall },
        { "Hoe-Start", AnimatedPlayerAction.Hoe },
        { "Chisel-Start", AnimatedPlayerAction.Chisel },
        { "Quill-Start", AnimatedPlayerAction.Quill },
        { "RoundKnife-Start", AnimatedPlayerAction.RoundKnife },
        { "Fillet-Start", AnimatedPlayerAction.FilletKnife },
        { "TuningFork-Start", AnimatedPlayerAction.TuningFork},

        { "ProspectGround", AnimatedPlayerAction.Prospect },

        { "Deployable-Idle", AnimatedPlayerAction.CartIdle },
        { "Deployable-Pull", AnimatedPlayerAction.CartPull },
        { "Deployable-Sit", AnimatedPlayerAction.DeployableSit },
        { "Kneeling", AnimatedPlayerAction.DeployableKneel },
        { "Standing", AnimatedPlayerAction.DeployableStand },
        { "HorseRiding-Idle", AnimatedPlayerAction.HorseRidingIdle },
        { "HorseRiding-Move", AnimatedPlayerAction.HorseRidingIdle },
        //{ "HorseRiding-Move", AnimatedAction.HorseRidingMove },
    };

    public static AnimatedPlayerAction GetActionForAnimationStateName(string animation)
    {
        ActionNameToId.TryGetValue(animation, out var r);
        return r;
    }

    public virtual bool IsLoopingAnimator => false; //When true animator won't get reset for subsequent actions of the same type

    public virtual bool Animates(ReducerEventContext ev) => false;
    public virtual bool Animates(Reducer reducer) => false;

    public abstract bool Animates(PlayerActionType playerActionType);

    public PlayerActionLayer Layer
    {
        get
        {
            _layer ??= GetLayer();
            return _layer.Value;
        }
    }
    private PlayerActionLayer? _layer;
    protected abstract PlayerActionLayer GetLayer();

    public virtual void OnEnd(Player player, Animator animator, bool completed)
    {
        player.EnableToolOverride(false, GetLayer());
    }

    public virtual bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        return false;
    }

    public virtual ProgressBarInfo? ProgressBar(Reducer reducer, Player player) => null;

    public virtual (AnimatedPlayerAction animation, float duration, Vector3? faceDirection, Vector3? vehicleFaceDirection) GetActionAnimation(Reducer reducer, Player player, Animator animator)
    {
        return default;
    }

    public virtual void BeforeAnimate(Reducer reducer, Player player, Animator animator) { }

    public virtual IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        var (animation, duration, face, vehicleFacing) = GetActionAnimation(reducer, player, animator);

        EnableToolOverride(reducer, player);

        if (duration <= 0.0001f)
        {
            yield return PlayerAnimationUtil.AnimateLoopingAction(this, player, animation, Layer, animator, face, vehicleFacing);
        }
        else
        {
            yield return PlayerAnimationUtil.AnimateAction(this, player, animation, Layer, duration, animator, face, vehicleFacing);
        }
    }

    public virtual void EnableToolOverride(EventContext ev, Player player)
    {
        player.EnableToolOverride(false, GetLayer());
    }

    public virtual void EnableToolOverride(Reducer reducer, Player player)
    {
        player.EnableToolOverride(false, GetLayer());
    }

}