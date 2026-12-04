using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ClaimTileState
    {
        public static Dictionary<SmallHexTile, ulong> ClaimLocationToClaimDescId = new Dictionary<SmallHexTile, ulong>(256); //DAB Note: I am Derek and I say we should remove this once we can querry stdb efficiently

        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.ClaimTileState.OnInsert += ClaimTileState_OnInsert;
            SpacetimeService.conn.Db.ClaimTileState.OnBeforeDelete += ClaimTileState_OnBeforeDelete;
        }

        private static void ClaimTileState_OnInsert(EventContext dbEvent, ClaimTileState obj)
        {
            var coord = SpacetimeService.conn.Db.LocationState.EntityId.Find(obj.EntityId).SmallHexTileCoordinates;
            ClaimLocationToClaimDescId[coord] = obj.ClaimId; // There are cases in production where the key already exists, so we don't use .Add()
        }

        private static void ClaimTileState_OnBeforeDelete(EventContext dbEvent, ClaimTileState obj)
        {
            var coord = SpacetimeService.conn.Db.LocationState.EntityId.Find(obj.EntityId).SmallHexTileCoordinates;
            ClaimLocationToClaimDescId.Remove(coord);
        }

        public static ClaimTileState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.ClaimTileState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ClaimTileState result)
        {
            result = SpacetimeService.conn.Db.ClaimTileState.EntityId.Find(EntityId);
            return result != null;
        }

        public static ulong TryGetClaimOnTile(SmallHexTile tile)
        {
            return ClaimLocationToClaimDescId.GetValueOrDefault(tile);
        }

        public static bool DoesHaveClaimsInRadius(SmallHexTile center, int radius, int neutralRadius, ulong claimIdToIgnore = 0)
        {
            foreach (var coord in SmallHexTile.CoordinatesInRadius(center, System.Math.Max(radius, neutralRadius)))
            {
                if (ClaimLocationToClaimDescId.TryGetValue(coord, out var claimId) && claimId != claimIdToIgnore)
                {
                    var isNeutral = ClaimState.Get(claimId)?.Neutral == true;
                    if (coord.DistanceTo(center) <= (isNeutral ? neutralRadius : radius))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool HasClaimOnNeighbor(SmallHexTile center, ulong claimId)
        {
            foreach (var coord in SmallHexTile.CoordinatesInRadius(center, 1))
            {
                if (ClaimLocationToClaimDescId.TryGetValue(coord, out var claim) && claimId == claim)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool WouldOrphan(SmallHexTile coord, ulong claimEntityId)
        {
            // Make sure that removing this claimed tile will not create two or more isolated areas (ex. having two areas with a single tile connecting the two and trying to remove that tile).
            // This works by checking if all neighboring tiles can reach claim building. The check is a flood-fill on claimed tiles.
            // Once a neighbor check succeedes, all the tiles that were involved in it will be added to validated_tiles vec.
            // Subsequent neighbors can use that vec for a faster check (ie. if you can reach one of those tiles then you can reach claim building)
            if (claimEntityId == 0)
            {
                return false;
            }

            var validatedTiles = new List<SmallHexTile>();
            var claimBuildingEntityId = ClaimState.Get(claimEntityId).OwnerBuildingEntityId;
            var claimCenter = GameState.Coordinates(claimBuildingEntityId); // This might fail if the claim is larger than 2 chunks
            validatedTiles.Add(claimCenter);
            var processedTiles = new List<SmallHexTile>();
            var pendingTiles = new List<SmallHexTile>();

            // Make sure removing this claim won't orphan an area
            var initialNeighbors = SmallHexTile.CoordinatesInRadius(coord, 1).Where(t =>
                ClaimState.GetClaimDescOnTile(t)?.EntityId == claimEntityId &&
                t != coord).ToList();

            // Flood-fill starting with each neighbor
            foreach (var initialTile in initialNeighbors)
            {
                pendingTiles.Add(initialTile);
                while (pendingTiles.Count > 0)
                {
                    var tile = pendingTiles[0];
                    pendingTiles.RemoveAt(0);
                    processedTiles.Add(tile);
                    // Early exit: if the tile tested against a "end path" tile, we add all the ongoing process into the "end path" as well.
                    if (validatedTiles.Contains(tile))
                    {
                        validatedTiles.AddRange(processedTiles);
                        validatedTiles.AddRange(pendingTiles);
                        processedTiles.Clear();
                        pendingTiles.Clear();
                        break;
                    }
                    // Expand the tile looking at the neighbors sharing the same claim
                    var neighbors = SmallHexTile.CoordinatesInRadius(tile, 1).Where(t =>
                        ClaimState.GetClaimDescOnTile(t)?.EntityId == claimEntityId &&
                        !pendingTiles.Contains(t) &&
                        !processedTiles.Contains(t) &&
                        t != tile &&
                        t != coord).ToList();
                    // If we hit a tile that is a validated tile, all the pending and processed tiles join the validated tiles.
                    // These are the "end path" - anytime a tile checks against a tile part of the "end path" the search is finished for that branch.
                    // Therefore all the pending neighbors and pending tiles and processed tiles are now considered goals.
                    pendingTiles.AddRange(neighbors);
                }

                // We ran out of neighbors before reaching a "end path" tile. Therefore this branch did not reach the totem, which means that we orphaned part of the claim.
                if (processedTiles.Count > 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
