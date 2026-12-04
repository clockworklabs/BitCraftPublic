using BitCraft;
using BitCraft.Spacetime;
using System.Collections.Generic;

public interface IAttackableEntity
{
    public FloatHexTile LocalFloatCoordinates { get; }

    public float CombatRadius { get; }

    public int ToolbarIndex { get; }

    public EntityType EntityType { get; }

    public ulong EntityId { get; }

    public int Tier { get; }

    public bool Huntable { get; }

    void SetTargetedMarker(bool enabled);

    void SetAggressiveMarker(bool enabled);


    public static bool TryGet(ulong entityId, out IAttackableEntity attackableEntity, bool ignoreDuel = false)
    {
        attackableEntity = Get(entityId, ignoreDuel);
        return attackableEntity != null;
    }

    public static IAttackableEntity Get(ulong entityId, bool ignoreDuel = false)
    {
        if (ignoreDuel || DuelState.CanAttackPlayer(entityId))
        {
            if (MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(entityId, out var player))
            {
                return player;
            }
        }

        if (MainSceneController.Shared.VisibleEntityManager.Enemies.TryGetValue(entityId, out var enemy))
        {
            return enemy;
        }

        return null;
    }

    public static List<IAttackableEntity> GetInRadius(int count, float maxDistance, bool huntAction, ulong excludedEntityId)
    {
        Dictionary<IAttackableEntity, float> distances = new Dictionary<IAttackableEntity, float>();
        List<IAttackableEntity> targets = new List<IAttackableEntity>();

        foreach (var enemy in MainSceneController.Shared.VisibleEntityManager.Enemies.Values)
        {
            if (enemy.EntityId == excludedEntityId)
            {
                continue;
            }
            if (enemy.State.Description.Huntable == huntAction)
            {
                distances[enemy] = enemy.LocalFloatCoordinates.DistanceTo(Player.Local.FloatCoordinates);
            }
        }
        while (targets.Count < count && distances.Count > 0)
        {
            float minDistance = maxDistance;
            IAttackableEntity bestTarget = null;
            foreach (var (attackable, d) in distances)
            {
                if (d <= minDistance)
                {
                    minDistance = d;
                    bestTarget = attackable;
                }
            }
            if (bestTarget == null)
            {
                break;
            }
            targets.Add(bestTarget);
            distances.Remove(bestTarget);
        }
        return targets;
    }
}