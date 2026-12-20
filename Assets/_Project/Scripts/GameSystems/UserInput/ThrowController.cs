using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI;
using BitCraft.UI.Randy;
using BitCraft.VFX;
using SpacetimeDB;
using UnityEngine;

/// <summary>
/// Throwing for throwable foods (e.g. Snowball), built only on existing reducers:
/// 1. "Throw" on the item (or its action bar button) throws at once toward the mouse cursor, clamped to range.
/// 2. That sends <c>eat</c> (the server takes one item) followed by the item's throw emote with the aimed tile as its
///    <c>face</c>. The emote's deed is the food's output, so the first throw also unlocks it.
/// 3. Every client receives <c>emote_start_event</c> with that tile and throws the projectile toward it. The local
///    player predicts its own throw instantly and ignores its echo. The projectile bursts on the first thing it hits.
/// Range is only enforced here, on the client; the throw is purely cosmetic.
/// </summary>
public static class ThrowController
{
    /// <summary>
    /// Many buildings (e.g. ruin walls and pillars) have no physics colliders, so their hitbox footprint tiles count as
    /// solid up to this height above the terrain. A rough estimate of a wall's height.
    /// </summary>
    private const float FootprintSolidHeight = 4f;

    /// <summary>Snowballs leave the hand at least this high above the thrower's feet.</summary>
    private const float MinReleaseHeight = 1.3f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SpacetimeService.OnConnect -= OnConnect;
        SpacetimeService.OnConnect += OnConnect;
    }

    private static void OnConnect(DbConnection connection, Identity identity, string token)
    {
        connection.Db.EmoteStartEvent.OnInsert += OnEmoteStart;
    }

    #region Throwing

    /// <summary>Throws one <paramref name="itemId"/> toward the mouse cursor.</summary>
    public static void ThrowAtCursor(int itemId)
    {
        var player = Player.Local;
        if (player == null || !FoodDesc.TryGetThrowEmote(itemId, out var emote))
        {
            return;
        }

        var pocketIndex = player.State.Inventory.PocketIndexOf(new ItemStack(itemId, 1, ItemType.Item));
        if (pocketIndex < 0)
        {
            return;
        }

        // The eat goes out before the emote, so anything that would stop the emote must be caught here, or the item is
        // used up without anyone else seeing the throw.
        if (!CanThrow(player, emote, out var reason))
        {
            UIState.ShowBannerNotification(reason, NotificationSeverity.ActionDenied);
            return;
        }

        var feet = player.transform.position;
        var aimPoint = ThrowVisuals.ClampToRange(feet, CursorPoint(feet, player.transform));
        var tile = (SmallHexTile)HexCoordinates.FromPosition(aimPoint, Dimensions.CurrentDimensionId);

        // Order matters: eat first so the emote deed it outputs unlocks the emote before the emote is validated.
        RequestManager.Shared.PlayerEat(pocketIndex);
        RequestManager.Shared.Emote(emote.Id, tile.Coordinates);

        PlayThrow(player, itemId, aimPoint);
    }

    /// <summary>The emote rules RequestManager.Emote enforces before it sends anything.</summary>
    private static bool CanThrow(Player player, EmoteDesc emote, out string reason)
    {
        reason = null;
        if (player.State.Incapacitated)
        {
            reason = "Cannot throw right now";
        }
        else if (player.Animator.TraversalAnimator.IsClimbing)
        {
            reason = "Cannot throw while climbing";
        }
        else if (MountingState.TryGet(Player.LocalEntityId, out _))
        {
            if (!emote.AllowWhileMounted)
            {
                reason = "Cannot throw while mounted";
            }
        }
        else if (player._mobileEntityBehavior.IsSwimming)
        {
            reason = "Cannot throw while swimming";
        }

        return reason == null;
    }

    /// <summary>
    /// The first thing under the cursor: a wall, lamp, building, tree or person (not the thrower), else the terrain;
    /// if it points at the sky, straight ahead at the thrower's height.
    /// </summary>
    private static Vector3 CursorPoint(Vector3 feet, Transform thrower)
    {
        var camera = Camera.main;
        if (camera == null)
        {
            return feet;
        }

        var ray = camera.ScreenPointToRay(Input.mousePosition);
        var best = float.MaxValue;
        var point = feet;
        if (MainSceneController.Shared != null && MainSceneController.Shared.Raycast(ray, out var result))
        {
            best = Vector3.Distance(ray.origin, result.HitPoint);
            point = result.HitPoint;
        }

        NearestHit(Physics.RaycastAll(ray, 1000f, ThrownProjectile.SolidMask, QueryTriggerInteraction.Ignore), thrower, ref best, ref point);
        NearestHit(Physics.RaycastAll(ray, 1000f, ThrownProjectile.BodyMask, QueryTriggerInteraction.Collide), thrower, ref best, ref point);

        if (best < float.MaxValue)
        {
            return point;
        }

        return new Plane(Vector3.up, feet).Raycast(ray, out var distance) ? ray.GetPoint(distance) : feet + ray.direction * 100f;
    }

    private static void NearestHit(RaycastHit[] hits, Transform thrower, ref float best, ref Vector3 point)
    {
        foreach (var hit in hits)
        {
            if (hit.distance < best && !hit.collider.transform.IsChildOf(thrower))
            {
                best = hit.distance;
                point = hit.point;
            }
        }
    }

    #endregion

    #region Visuals

    private static void OnEmoteStart(EventContext context, EmoteStartEvent row)
    {
        if (row.ActorId == Player.LocalEntityId || row.Request.Face == null)
        {
            return; // Local throws are predicted when thrown.
        }

        if (!FoodDesc.TryGetThrowableForEmote(row.Request.EmoteId, out var food))
        {
            return;
        }

        var vem = MainSceneController.Shared != null ? MainSceneController.Shared.VisibleEntityManager : null;
        if (vem == null || !vem.Players.TryGetValue(row.ActorId, out var thrower))
        {
            return;
        }

        var tile = (SmallHexTile)row.Request.Face;
        PlayThrow(thrower, food.ItemId, tile.ToCenterPosition(TerrainChunks.GetElevation(tile.ParentLargeTile)));
    }

    private static void PlayThrow(Player thrower, int itemId, Vector3 aimPoint)
    {
        if (thrower == null || !ItemDesc.TryGet(itemId, out var item))
        {
            return;
        }

        var throwerTile = thrower.SmallHexTileCoordinates;
        ThrowVisuals.Play(item.Name, ReleasePoint(thrower, aimPoint), aimPoint, thrower.transform, p => SolidHeight(p, throwerTile));
    }

    /// <summary>Height of whatever is solid under <paramref name="position"/>: the terrain or water, raised on building tiles.</summary>
    private static float SolidHeight(Vector3 position, SmallHexTile throwerTile)
    {
        var ground = HexTerrainUtil.GetElevationOrWaterLevel(position);
        var tile = (SmallHexTile)HexCoordinates.FromPosition(position, Dimensions.CurrentDimensionId);
        if (!tile.Coordinates.Equals(throwerTile.Coordinates) && FootprintTileState.IsHitbox(tile))
        {
            ground += FootprintSolidHeight;
        }

        return ground;
    }

    /// <summary>
    /// Where the snowball leaves the thrower: the ranged-attack origin (where arrows leave a bow), else the chest,
    /// kept at least <see cref="MinReleaseHeight"/> up and nudged toward the target so it doesn't start inside the body.
    /// </summary>
    private static Vector3 ReleasePoint(Player thrower, Vector3 target)
    {
        var transforms = thrower.CharacterTransforms;
        var feet = thrower.transform.position;
        var origin = transforms.RangedAttackOrigin != null ? transforms.RangedAttackOrigin.position
            : transforms.Chest != null ? transforms.Chest.position
            : feet + Vector3.up * MinReleaseHeight;

        origin.y = Mathf.Max(origin.y, feet.y + MinReleaseHeight);

        var toward = target - feet;
        toward.y = 0f;
        if (toward.sqrMagnitude > 0.0001f)
        {
            origin += toward.normalized * 0.3f;
        }

        return origin;
    }

    #endregion
}