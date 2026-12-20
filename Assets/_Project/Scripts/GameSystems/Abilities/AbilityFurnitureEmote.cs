using System;
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;

// Walks to the emote location of a piece of furniture (e.g. a chair seat)
// and plays the furniture emote facing it. Intended for sitting on chairs,
// laying down on beds etc.
public class AbilityFurnitureEmote : AbilityBase
{
    // How far away (in small tiles) a furniture emote triggered without a target looks for furniture
    private const int NearestFurnitureMaxDistance = 10;

    // How close (in world units) another emoting player must be to the emote location for the furniture to count as occupied
    private const float OccupiedDistance = 0.5f;

    private readonly ulong _buildingEntityId;
    private readonly FurnitureEmoteDesc _furnitureEmote;

    private EmoteDesc EmoteDesc => EmoteDesc.Get(_furnitureEmote.EmoteId);

    private string ActionName => string.IsNullOrWhiteSpace(_furnitureEmote.ActionName) ? "do that" : _furnitureEmote.ActionName;
    private string FurnitureType => string.IsNullOrWhiteSpace(_furnitureEmote.FurnitureType) ? "furniture" : _furnitureEmote.FurnitureType;

    public override string Title => string.IsNullOrWhiteSpace(_furnitureEmote.ActionName)
        ? EmoteDesc?.Name ?? "Emote"
        : char.ToUpper(ActionName[0]) + ActionName.Substring(1);

    protected override bool EvaluateBeforePathfinding => true;
    protected override float ActivationRange => 0f;
    protected override FloatHexTile Target => FloatHexTile.FromPosition(EmoteLocation.position, Player.Local.Dimension);

    private Transform EmoteLocation => TryGetEmoteLocation(_buildingEntityId, _furnitureEmote, out var emoteLocation) ? emoteLocation : null;

    public AbilityFurnitureEmote(ulong buildingEntityId, FurnitureEmoteDesc furnitureEmote)
    {
        _buildingEntityId = buildingEntityId;
        _furnitureEmote = furnitureEmote;
    }

    // Plays the furniture emote on the nearest suitable furniture
    public static void TryExecuteOnNearest(FurnitureEmoteDesc furnitureEmote)
    {
        if (!TryFindNearestFurniture(furnitureEmote, out var buildingEntityId))
        {
            var ability = new AbilityFurnitureEmote(0, furnitureEmote);
            UIState.ShowBannerNotification($"No nearby {{0}} to {{1}}|~{ability.FurnitureType}|~{ability.ActionName}", NotificationSeverity.ActionDenied);
            return;
        }

        if (!new AbilityFurnitureEmote(buildingEntityId, furnitureEmote).TryExecute(out var errorMessage))
        {
            UIState.ShowBannerNotification(errorMessage, NotificationSeverity.ActionDenied);
        }
    }

    private static bool TryFindNearestFurniture(FurnitureEmoteDesc furnitureEmote, out ulong buildingEntityId)
    {
        buildingEntityId = 0;

        var vem = MainSceneController.Shared?.VisibleEntityManager;
        if (vem == null)
        {
            return false;
        }

        var playerTile = Player.Local.SmallHexTileCoordinates;
        var nearestDistance = NearestFurnitureMaxDistance;
        foreach (var entityId in vem.Buildings.Keys)
        {
            var location = LocationState.Get(entityId);
            if (location == null || location.SmallHexTileCoordinates.Dimension != playerTile.Dimension)
            {
                continue;
            }

            var distance = playerTile.DistanceTo(location.SmallHexTileCoordinates);
            if (distance >= nearestDistance || !TryGetEmoteLocation(entityId, furnitureEmote, out var emoteLocation) || IsOccupied(emoteLocation))
            {
                continue;
            }

            nearestDistance = distance;
            buildingEntityId = entityId;
        }

        return buildingEntityId != 0;
    }

    private static bool TryGetEmoteLocation(ulong buildingEntityId, FurnitureEmoteDesc furnitureEmote, out Transform emoteLocation)
    {
        emoteLocation = null;

        if (string.IsNullOrWhiteSpace(furnitureEmote.EmoteLocationObjectName))
        {
            return false;
        }

        var vem = MainSceneController.Shared?.VisibleEntityManager;
        if (vem == null || !vem.Buildings.TryGetValue(buildingEntityId, out var feature) || feature?.Model == null)
        {
            return false;
        }

        emoteLocation = feature.Model.transform.Find(furnitureEmote.EmoteLocationObjectName);
        return emoteLocation != null;
    }

    // Client side only, it's fine if players manage to share a seat
    private static bool IsOccupied(Transform emoteLocation)
    {
        var vem = MainSceneController.Shared?.VisibleEntityManager;
        if (vem == null)
        {
            return false;
        }

        var seat = emoteLocation.position;
        foreach (var player in vem.Players.Values)
        {
            if (player == null || Player.IsLocal(player.EntityId) || player.BaseActionState?.ActionType != PlayerActionType.StationaryEmote)
            {
                continue;
            }

            var offset = player.transform.position - seat;
            offset.y = 0f;
            if (offset.sqrMagnitude <= OccupiedDistance * OccupiedDistance)
            {
                return true;
            }
        }

        return false;
    }

    public override bool IsEnabled()
    {
        if (EmoteDesc == null || VaultState.Get(Player.LocalEntityId).GetCollectibleWithId(EmoteDesc.EnabledByCollectibleId) == null)
        {
            // Unknown to player
            return false;
        }

        return EmoteLocation != null;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        if (Player.Local.Deployable != null)
        {
            errorMessage = "You can't do this while mounted";
            return false;
        }

        if (Player.Local.IsSwimming)
        {
            errorMessage = $"You can't {{0}} while swimming|~{ActionName}";
            return false;
        }

        if (IsOccupied(EmoteLocation))
        {
            errorMessage = $"This {{0}} is occupied|~{FurnitureType}";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void PlayerPathfinding(Action atDestination)
    {
        // Unlike the default behavior, don't emote where we stand if the furniture can't be reached
        if (!LocalPlayerAction.FollowPathTo(Target, atDestination))
        {
            UIState.ShowBannerNotification($"Can't reach the {{0}}|~{FurnitureType}", NotificationSeverity.ActionDenied);
        }
    }

    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();

        // Face the furniture, so all clients orient the emote the same way
        var face = LocationState.Get(_buildingEntityId).Coordinates;
        RequestManager.Shared.Emote(_furnitureEmote.EmoteId, face, atFurniture: true);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(showErrorBanner: true, priority: 1000);
    }
}
