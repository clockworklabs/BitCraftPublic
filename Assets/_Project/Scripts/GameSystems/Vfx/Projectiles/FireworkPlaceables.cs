using System.Collections.Generic;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.VFX
{
    /// <summary>
    /// Fireworks are ordinary placeables (Placeable_Firework), set down with the standard placeable placement UI.
    /// Their model shows the rocket with a burning fuse, and their growth timer (PlaceableGrowth_Firework, no outcome)
    /// makes the server remove them once the fuse has burned. When a firework placeable is removed, every nearby client
    /// plays the "&lt;PlaceableName&gt;Launch" vfx (Firework -> FireworkLaunch) on its tile: the rocket climbs and bursts.
    /// Any placeable whose name has a matching Launch vfx behaves this way, so new firework kinds need only data and a vfx.
    /// </summary>
    public static class FireworkPlaceables
    {
        /// <summary>Fireworks removed further than this from the local player play nothing.</summary>
        private const float MaxPlayDistance = 150f;

        /// <summary>Launch effect size; matches the root scale of the FireworkPlaceable prefab.</summary>
        private const float Scale = 3f;

        private struct Tracked
        {
            public SmallHexTile Tile;
            public HexDirection Direction;
            public string LaunchKey;
        }

        private static readonly Dictionary<ulong, Tracked> Fireworks = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SpacetimeService.OnConnect -= OnConnect;
            SpacetimeService.OnConnect += OnConnect;
        }

        private static void OnConnect(DbConnection connection, Identity identity, string token)
        {
            Fireworks.Clear();
            connection.Db.PlaceableState.OnInsert += OnPlaceableInsert;
            connection.Db.PlaceableState.OnDelete += OnPlaceableDelete;
        }

        public static string LaunchKey(PlaceableDesc desc) => desc == null ? null : desc.Name.Replace(" ", "") + "Launch";

        private static void OnPlaceableInsert(EventContext context, PlaceableState row)
        {
            var key = LaunchKey(row.Description);
            if (key == null || !Vfx.HasKey(key))
            {
                return;
            }

            // The location row arrives in the same transaction, and callbacks run once it has all been applied.
            var location = SpacetimeService.conn.Db.LocationState.EntityId.Find(row.EntityId);
            if (location == null)
            {
                return;
            }

            Fireworks[row.EntityId] = new Tracked
            {
                Tile = location.SmallHexTileCoordinates,
                Direction = row.Direction,
                LaunchKey = key,
            };
        }

        private static void OnPlaceableDelete(EventContext context, PlaceableState row)
        {
            if (!Fireworks.Remove(row.EntityId, out var firework))
            {
                return;
            }

            // Only a real removal (the fuse finishing) launches it, not the row leaving the client's subscription
            // because the player moved away or changed region.
            if (context?.Event is not (Event<Reducer>.Reducer or Event<Reducer>.Transaction))
            {
                return;
            }

            var position = firework.Tile.ToCenterPosition(TerrainChunks.GetElevation(firework.Tile));
            if (Player.Local == null || Vector3.Distance(Player.Local.transform.position, position) > MaxPlayDistance)
            {
                return;
            }

            Vfx.PlayOneShot(new VfxReference { key = firework.LaunchKey }, position,
                Quaternion.LookRotation(firework.Direction.Forward(), Vector3.up), Vector3.one * Scale);
        }
    }
}
