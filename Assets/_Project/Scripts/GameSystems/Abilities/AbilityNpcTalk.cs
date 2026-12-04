using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Collections.Generic;

public class AbilityNpcTalk : AbilityBase
{
    public override string Title => $"Talk";

    private ulong NpcEntityId { get; set; }

    private NpcState NpcState => NpcState.Get(NpcEntityId);

    protected override float ActivationRange => 7f;

    protected override FloatHexTile Target => MobileEntityState.Get(NpcEntityId).Location;

    public AbilityNpcTalk(ulong npcEntityId)
    {
        NpcEntityId = npcEntityId;
    }

    public override bool IsEnabled()
    {
        if (NpcState == null)
        {
            // Not an npc
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        errorMessage = "";
        return true;
    }


    protected override void Execute()
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Npcs.TryGetValue(NpcEntityId, out var npc))
        {
            npc.ShowDialog();
        }
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }

    protected override void DeployablePathfinding(Action atDestination, float deployableRadius, MovementType deployableMovementType)
    {
        // Seems that within [7] tiles we can talk to the NPC, but if further ahead we need to come to 2.8 tile distance
        var path = deployableMovementType == MovementType.Water ?
            WorldPathFinder.ShortestNauticalPathToRange(Player.Local.LocalFloatCoordinates, Target.ParentSmallTile, new HashSet<SmallHexTile>() { Target.ParentSmallTile }, distanceFromTarget: 2.8f) :
            WorldPathFinder.ShortestPathToNeighbor(Player.Local.LocalFloatCoordinates, Target.ParentSmallTile, distanceFromTarget: 2.8f);
        LocalPlayerAction.FollowPath(path, atDestination);
    }

    protected override void PlayerPathfinding(Action atDestination)
    {
        // Seems that within [7] tiles we can talk to the NPC, but if further ahead we need to come to 2.8 tile distance
        var path = WorldPathFinder.ShortestPathToNeighbor(Player.Local.LocalFloatCoordinates, Target.ParentSmallTile, distanceFromTarget: 2.8f);
        LocalPlayerAction.FollowPath(path, atDestination);
    }
}