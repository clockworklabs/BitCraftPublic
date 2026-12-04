using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;

namespace BitCraft.Spacetime
{
    public partial class ResourceState
    {
        //DAB Note: custom index
        private static Dictionary<SmallHexTile, ResourceState> LocationToResourceIndex = new Dictionary<SmallHexTile, ResourceState>(512);

        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.ResourceState.OnInsert += (dbEvent, item) =>
            {
                // This needs to be a slow FindByEntityId since we can't guarantee insert order and location might be added after the resource
                var location = SpacetimeService.conn.Db.LocationState.EntityId.Find(item.EntityId);

                // This should never be null. In principle the resource state is inserted in the same 
                // transaction as its location and we should be receiving the two updates together.
                // By the time this insert is called the location should also be in the local cache.
                if (location == null)
                {
                    Log.Warning($"ResourceState {item.EntityId} inserted with no LocationState in cache; not indexed by location.");
                    return;
                }
                LocationToResourceIndex.TryAdd(location.SmallHexTileCoordinates, item);
            };

            SpacetimeService.conn.Db.ResourceState.OnBeforeDelete += (dbEvent, item) =>
            {
                //Also should not happen, we always expect location and resource states
                // to be present together in our local cache as they are created and deleted
                // in the same transaction.
                var location = SpacetimeService.conn.Db.LocationState.EntityId.Find(item.EntityId);
                if (location == null)
                {
                    Log.Warning($"ResourceState {item.EntityId} deleted with no LocationState in cache; location index may keep a stale entry.");
                    return;
                }
                LocationToResourceIndex.Remove(location.SmallHexTileCoordinates);
            };
        }

        public static ResourceState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.ResourceState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ResourceState result)
        {
            result = SpacetimeService.conn.Db.ResourceState.EntityId.Find(EntityId);
            return result != null;
        }

        public static ResourceState GetComponentAtLocation(SmallHexTile coords)
        {
            TryGetComponentAtLocation(coords, out var component);
            return component;
        }

        public static bool TryGetComponentAtLocation(SmallHexTile coords, out ResourceState component)
        {
            return LocationToResourceIndex.TryGetValue(coords, out component);
        }


        public static SmallHexTile? GetLocation(ulong entityId)
        {
            LocationState locationState = LocationState.Get(entityId);
            if (locationState != null)
            {
                return locationState.SmallHexTileCoordinates;
            }
            return null;
        }

        public ResourceDesc Resource => ResourceDesc.Get(ResourceId);

        public SmallHexTile VemCoordinates { get { return GetLocation(EntityId).Value; } }

        // cache footprint, and corresponding resource center and direction of when it was computed
        private (SmallHexTile center, int direction, bool inited) _position = (default, 0, false);
        private List<(SmallHexTile, FootprintType)> _footprint;
        public List<(SmallHexTile, FootprintType)> Footprint(SmallHexTile center)
        {
            // This doesn't return the footprint from the GameState but rather recomputes it based on static data.
            // This isn't exactly correct, but unfortunately using the GameState Footprint breaks the "PseudoBuildings"
            // that we use to preview a new building when it's being placed
            if (Resource.Footprint != null && Resource.Footprint.Any())
            {
                if (!_position.inited || _position.center != center || _position.direction != DirectionIndex)
                {
                    _position = (center, DirectionIndex, true);
                    _footprint = Resource.Footprint
                        .Select(footprintTile =>
                        {
                            return (new SmallHexTile(center.Coordinates.X + footprintTile.X, center.Coordinates.Z + footprintTile.Z, center.Dimension).RotateAround(
                                center, DirectionIndex / 2), (FootprintType)footprintTile.FootprintType);
                        }).ToList();
                }
                return _footprint;
            }

            return null;
        }
    }
}