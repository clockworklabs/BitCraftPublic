using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Global
{
    public partial class ClaimState
    {
        public string CensoredName => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Name) : Name;

        public static ClaimState Get(ulong entityId) => SpacetimeService.global.Db.ClaimState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ClaimState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}

namespace BitCraft.Spacetime
{
    public partial class ClaimState
    {
        public static IEnumerable<ClaimState> Enumerator => SpacetimeService.conn.Db.ClaimState.Iter();

        public static ClaimState Get(ulong entityId) => SpacetimeService.conn.Db.ClaimState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ClaimState result)
        {
            result = SpacetimeService.conn.Db.ClaimState.EntityId.Find(entityId);
            return result != null;
        }

        public static ClaimState GetByOwnerBuilding(ulong entityId) => SpacetimeService.conn.Db.ClaimState.OwnerBuildingEntityId.Find(entityId);
        public static bool TryGetByOwnerBuilding(ulong entityId, out ClaimState result)
        {
            result = GetByOwnerBuilding(entityId);
            return result != null;
        }

        public ClaimLocalState LocalState => SpacetimeService.conn.Db.ClaimLocalState.EntityId.Find(EntityId);

        public int MaxSupplies
        {
            get
            {
                return SpacetimeService.conn.Db.ClaimTechState.EntityId.Find(EntityId).MaxSupplies;
            }
        }

        public int MaxMembers
        {
            get
            {
                return SpacetimeService.conn.Db.ClaimTechState.EntityId.Find(EntityId).MaxMembers;
            }
        }

        public int MaxTiles
        {
            get
            {
                return SpacetimeService.conn.Db.ClaimTechState.EntityId.Find(EntityId).MaxTiles;
            }
        }

        public IEnumerable<ClaimMemberState> Members => SpacetimeService.conn.Db.ClaimMemberState.ClaimEntityId.Filter(EntityId);

        // Note: this needs to emulate Server's ClaimDescription::tiles_maintenance()
        public float TilesMaintenance => LocalState.TilesMaintenance;

        public float Maintenance => LocalState.Maintenance;

        public float Stability => LocalState.Stability;

        public float UpkeepMultiplier => LocalState.UpkeepMultiplier;

        public string CensoredName => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Name) : Name;

        // We need to know if a claim is neutral without having access to the building. A claim with no owning player is neutral by definition.
        public bool CanInteractWith(ClaimPermission permission)
        {
            // A claim without shield can be interacted with by anyone.
            if (LocalState.Supplies == 0)
            {
                return true;
            }

            if (Neutral && permission == ClaimPermission.Usage)
            {
                return true;
            }

            if (!Neutral && OwnerPlayerEntityId == 0)
            {
                return true;
            }

            var m = GetMemberEntry(Player.LocalEntityId);
            if (m != null)
            {
                switch (permission)
                {
                    case ClaimPermission.Build:
                        return m.BuildPermission;
                    case ClaimPermission.Inventory:
                        return m.InventoryPermission;
                    case ClaimPermission.Usage:
                        return true;
                    default:
                        UnityEngine.Debug.LogError($"Doesn't know how to handle permission type: {permission}");
                        break;
                }
            }

            return false;
        }

        public ClaimMemberState GetMemberEntry(ulong playerEntityId)
        {
            return SpacetimeService.conn.Db.ClaimMemberState.PlayerClaim.Filter((playerEntityId, EntityId)).FirstOrDefault();
        }

        // DAB Note: This might be better in a permission handler static class like it is on server
        public static bool CanInteractWithTile(SmallHexTile coord, ClaimPermission permission)
        {
            // Rented interiors go by rent permission
            if (coord.Dimension != Dimensions.OVERWORLD)
            {
                var network = DimensionNetworkState.Get(coord.Dimension);
                // network can be null if the coordinates is out of bounds
                if (network != null && network.RentEntityId != 0)
                {
                    var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(network.RentEntityId);
                    return rent.WhiteList.Contains(Player.LocalEntityId);
                }
            }

            // Proceed with normal claim permissions
            return GetClaimDescOnTile(coord)?.CanInteractWith(permission) ?? true;
        }

        // DAB Note: This might be better in a permission handler static class like it is on server
        public static bool CanInteractWithBuilding(BuildingState building, ClaimPermission permission)
        {
            if (building == null)
            {
                return false;
            }

            var buildingDescription = building.Description;
            var interactionLevel = permission == ClaimPermission.Usage ? buildingDescription.InteractPermission : buildingDescription.BuildPermission;

            if (PlayerHousingState.Current != null)
            {
                if (interactionLevel == BuildingInteractionLevel.All)
                {
                    return true;
                }
                if (interactionLevel == BuildingInteractionLevel.None)
                {
                    return false;
                }
                var targetPermission = permission switch
                {
                    ClaimPermission.Build => Permission.Build,
                    ClaimPermission.Usage => Permission.Usage,
                    ClaimPermission.Inventory => Permission.Inventory,
                };
                var entityPermission = PermissionState.GetPermissionForEntity(building.EntityId, building.ClaimEntityId);
                return entityPermission.HasValue && entityPermission.Value != Permission.OverrideNoAccess && entityPermission.Value >= targetPermission;
            }

            switch (interactionLevel)
            {
                case BuildingInteractionLevel.None:
                    return false;
                case BuildingInteractionLevel.All:
                    return true;
                case BuildingInteractionLevel.Empire:
                    {
                        var claim = SpacetimeService.conn.Db.ClaimState.EntityId.Find(building.ClaimEntityId);
                        if (claim == null)
                        {
                            // Empire buildings outside a claim should be accessible by everyone
                            return true;
                        }

                        if (buildingDescription.HasCategory(BuildingCategory.EmpireFoundry))
                        {
                            return Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState) &&
                                   Global.EmpireSettlementState.TryGet(claim.OwnerBuildingEntityId, out var empireSettlementState) &&
                                   empirePlayerDataState.EmpireEntityId == empireSettlementState.EmpireEntityId &&
                                   Global.EmpireRankState.TryGet(empirePlayerDataState.EmpireEntityId, empirePlayerDataState.Rank, out var empireRankState) &&
                                   (empireRankState.HasPermission(Global.EmpirePermission.CraftHexiteCapsule) ||
                                    empireRankState.HasPermission(Global.EmpirePermission.CollectHexiteCapsule));
                        }

                        var member = claim.GetMemberEntry(Player.LocalEntityId);
                        if (member != null && member.CoOwnerPermission)
                        {
                            // Empire Buildings are always accessible by Claim Owner(s)
                            return true;
                        }

                        var empireNode = SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(building.EntityId);
                        if (empireNode == null)
                        {
                            if (claim != null)
                            {
                                empireNode = SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(claim.OwnerBuildingEntityId);
                            }
                        }

                        if (empireNode != null)
                        {
                            var rank = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
                            // Always need to be part of an empire to interact with an empire building of any kind
                            if (permission == ClaimPermission.Usage && building.Description.HasCategory(BuildingCategory.Watchtower))
                            {
                                // Any empire can somehow interact with a watchtower (start a siege, help with the siege even if their empire is not part of the conflict)
                                // Non-affiliated players can interact with a watchtower as well to join the empire
                                return true;
                            }
                            if (rank == null)
                            {
                                return false;
                            }

                            if (permission == ClaimPermission.Build && empireNode.Energy == 0)
                            {
                                var chunk = SpacetimeService.global.Db.EmpireChunkState.ChunkIndex.Find(empireNode.ChunkIndex);
                                if (chunk != null && chunk.EmpireEntityId == rank.EmpireEntityId)
                                {
                                    // Depleted watchtowers on empire influence can be destroyed by anyone part of that empire
                                    return true;
                                }
                            }

                            // Need to be part of the building's empire to interact with it
                            return rank != null && empireNode.EmpireEntityId == rank.EmpireEntityId;
                        }

                        // Using Building Empire
                        if (permission != ClaimPermission.Build)
                        {
                            var empireSettlement = SpacetimeService.global.Db.EmpireSettlementState.BuildingEntityId.Find(building.EntityId);
                            if (empireSettlement == null)
                            {
                                if (claim != null)
                                {
                                    empireSettlement = SpacetimeService.global.Db.EmpireSettlementState.BuildingEntityId.Find(claim.OwnerBuildingEntityId);
                                }
                            }
                            if (empireSettlement != null)
                            {
                                var rank = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
                                if (rank == null || empireSettlement.EmpireEntityId != rank.EmpireEntityId)
                                {
                                    return false;
                                }

                                var rankPermissions = SpacetimeService.global.Db.EmpireRankState.EmpireRank.Filter((rank.EmpireEntityId, rank.Rank)).FirstOrDefault();

                                // This is the hexite reserve. Might need to add building categories if we end up having multiple empire storage buildings.
                                if (!buildingDescription.HasCategory(BuildingCategory.Storage))
                                {
                                    Debug.LogError("What kind of empire building is this? This is not a Hexite Capsule Reserve or a Watchtower");
                                }
                                return rankPermissions.HasPermission(Global.EmpirePermission.CollectHexiteCapsule);
                            }
                        }
                        return false;
                    }
                default:
                    {
                        if (building.IsPortalToWhiteListedInteriorOrOverworld())
                        {
                            return true;
                        }
                        var claim = GetClaimDescOnTile(GameState.Coordinates(building.EntityId));
                        if (claim != null && claim.Neutral && permission == ClaimPermission.Build)
                        {
                            return false;
                        }
                        if (claim?.LocalState.Supplies == 0f || claim?.OwnerPlayerEntityId == 0)
                        {
                            return true;
                        }
                        if (claim != null && claim.OwnerBuildingEntityId == building.EntityId && claim.OwnerPlayerEntityId != Player.LocalEntityId)
                        {
                            // Only owner can destroy the claim. All others can interact with the totem to apply to the claim.
                            return permission != ClaimPermission.Build;
                        }
                        return CanInteractWithTile(GameState.Coordinates(building.EntityId), permission);
                    }
            }
        }

        public static ClaimState GetClaimDescOnTile(SmallHexTile coord)
        {
            if (TryGetClaimDescIdOnTile(coord, out var claimId))
            {
                if (TryGet(claimId, out var claimDesc))
                {
                    return claimDesc;
                }
            }
            return null;
        }

        public static bool TryGetClaimDescOnTile(SmallHexTile coord, out ClaimState ClaimState)
        {
            ClaimState = GetClaimDescOnTile(coord);
            return ClaimState != null;
        }

        public static bool TryGetClaimDescIdOnTile(SmallHexTile tile, out ulong claimDescId)
        {
            return ClaimTileState.ClaimLocationToClaimDescId.TryGetValue(tile, out claimDescId);
        }
    }

    public partial class ClaimLocalState
    {
        public static ClaimLocalState Get(ulong entityId) => SpacetimeService.conn.Db.ClaimLocalState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ClaimLocalState result)
        {
            result = SpacetimeService.conn.Db.ClaimLocalState.EntityId.Find(entityId);
            return result != null;
        }

        public float TilesMaintenance
        {
            get
            {
                if (NumTiles <= 0)
                {
                    return 0f;
                }

                var maintenance = 0f;
                var bracketStart = 1;
                var costPerTile = 0.1f;

                foreach (var tileCost in SpacetimeService.conn.Db.ClaimTileCost.Iter().OrderBy(tileCost => tileCost.TileCount))
                {
                    var nextBracketStart = Mathf.Max(tileCost.TileCount, 1);
                    if (nextBracketStart > NumTiles)
                    {
                        break;
                    }

                    maintenance += (nextBracketStart - bracketStart) * costPerTile;
                    bracketStart = nextBracketStart;
                    costPerTile = tileCost.CostPerTile;
                }

                return maintenance + (NumTiles - bracketStart + 1) * costPerTile;
            }
        }

        public float Maintenance => TilesMaintenance * UpkeepMultiplier + BuildingMaintenance;

        // Display stability as a value between 0 and 1.
        public float Stability => 1f / UpkeepMultiplier;

        public double RawStability => NumTiles > 0 ? NumTileNeighbors / (double)NumTiles : 0d;

        public float UpkeepMultiplier
        {
            get
            {
                if (NumTiles <= 0) return 1f;

                // Hardcoded for now instead of the static-data ClaimStabilityParamM/B values.
                // Keep in sync with the server's ClaimLocalState::get_upkeep_multiplier.
                return (float)Math.Max(1d, Math.Exp(5.5d * (5.65d - RawStability)));
            }
        }
    }
}