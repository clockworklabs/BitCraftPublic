using System.Collections.Generic;
using System.Linq;


namespace BitCraft.Spacetime
{

    public partial class BuildingState
    {
        public static BuildingState Get(ulong entityId) => SpacetimeService.conn.Db.BuildingState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out BuildingState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static ulong GetBuildingEntityId(SmallHexTile coord, bool hitBoxOnly = false)
        {
            if (FootprintTileState.TryGetFootprintsOnLocation(coord, out var footprints))
            {
                var hitBox = footprints.FirstOrDefault(a => a.FootprintType == FootprintType.Hitbox);
                if (hitBox != null)
                {
                    return hitBox.OwnerEntityId;
                }

                if (!hitBoxOnly)
                {
                    var walkable = footprints.FirstOrDefault(a => a.FootprintType == FootprintType.Walkable);
                    if (walkable != null)
                    {
                        return walkable.OwnerEntityId;
                    }
                }
            }
            return 0;
        }

        public static BuildingState GetBuildingState(SmallHexTile coord, bool hitBoxOnly = false)
        {
            var entityId = GetBuildingEntityId(coord, hitBoxOnly);
            TryGet(entityId, out var state);
            return state;
        }

        public int GetFunctionIdByTab(int tabIndex, ulong buildingEntityId)
        {
            if (tabIndex >= Description.Functions.Count || tabIndex < 0)
            {
                return -1;
            }
            return Description.Functions[tabIndex].FunctionType;
        }

        public BuildingDesc Description => BuildingDesc.Get(BuildingDescriptionId);

        // cache footprint, and corresponding building center and direction of when it was computed
        private (SmallHexTile center, int direction, bool inited) _position = (default, 0, false);
        private List<(SmallHexTile, FootprintType)> _footprint;
        public List<(SmallHexTile, FootprintType)> Footprint(SmallHexTile center)
        {
            // This doesn't return the footprint from the GameState but rather recomputes it based on static data.
            // This isn't exactly correct, but unfortunately using the GameState Footprint breaks the "PseudoBuildings"
            // that we use to preview a new building when it's being placed
            if (!_position.inited || _position.center != center || _position.direction != DirectionIndex)
            {
                _position = (center, DirectionIndex, true);
                _footprint = Description.Footprint
                    .Select(footprintTile =>
                    {
                        return (new SmallHexTile(center.Coordinates.X + footprintTile.X, center.Coordinates.Z + footprintTile.Z, center.Dimension).RotateAround(
                            center, DirectionIndex / 2), (FootprintType)footprintTile.FootprintType);
                    }).ToList();
            }

            return _footprint;
        }

        public HexDirection Direction => DirectionIndex > 0 ? (HexDirection)DirectionIndex : HexDirection.Ne;

        public BuildingFunction InventoryIndexToBuildingFunction(int inventoryIndex)
        {
            var left = inventoryIndex;
            foreach (var f in Description.Functions)
            {
                if (f.HasInventory())
                {
                    if (--left < 0)
                    {
                        return f;
                    }
                }
            }
            return null;
        }

        public int BuildingFunctionToInventoryIndex(int functionType)
        {
            var index = 0;
            foreach (var f in Description.Functions)
            {
                if (f.HasInventory())
                {
                    if (functionType == f.FunctionType)
                    {
                        return index;
                    }
                    index++;
                }
            }
            return -1;
        }

        public bool IsPortalToWhiteListedInteriorOrOverworld()
        {
            // Tenants can interact with portals.
            if (Description.HasCategory(BuildingCategory.Portal))
            {
                var relatedNetwork = SpacetimeService.conn.Db.DimensionNetworkState.BuildingId.Find(EntityId);
                if (relatedNetwork != null)
                {
                    var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(relatedNetwork.RentEntityId);
                    return rent != null && rent.WhiteList.Contains(Player.LocalEntityId);
                }
            }
            return false;
        }

        public bool IsHome()
        {
            return Description.HasCategory(BuildingCategory.Residential);
        }
    }
    public partial class BuildingNicknameState
    {
        public string CensoredNickname => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Nickname) : Nickname;
        public int BuildingDescriptionId => BuildingState.Get(EntityId).BuildingDescriptionId;

        public static BuildingNicknameState Get(ulong entityId) => SpacetimeService.conn.Db.BuildingNicknameState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out BuildingNicknameState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}

namespace BitCraft.Global
{
    public partial class BuildingNicknameState
    {
        public string CensoredNickname => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Nickname) : Nickname;
    }
}