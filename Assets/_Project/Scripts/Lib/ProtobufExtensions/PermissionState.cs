using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class PermissionState
    {
        private static Permission? FoundPermission(ulong entityId, List<ulong> availableEntities)
        {
            var permissions = SpacetimeService.conn.Db.PermissionState.OrdainedEntityId.Filter(entityId).ToList();
            permissions.Sort((p1, p2) => p1.Group.CompareTo(p2.Group));
            var p = permissions.Find(p => p.Group == (int)PermissionGroup.Everyone || availableEntities.Contains(p.AllowedEntityId));
            if (p != null)
            {
                return (Permission)p.Rank;
            }
            return null;
        }

        public static Permission? GetPermissionForEntity(ulong entityId, ulong claimEntityId)
        {
            // `available_entities` is a list of `entity_id`s
            // for claims empires which the player `player_entity_id` is a member of,
            // plus the player's own `entity_id` (`player_entity_id`).
            var availableEntities = new List<ulong> { Player.LocalEntityId };

            // Get all the claims that `player_entity_id` is a member of.
            foreach (var claimMember in SpacetimeService.conn.Db.ClaimMemberState.PlayerEntityId.Filter(Player.LocalEntityId))
            {
                availableEntities.Add(claimMember.ClaimEntityId);
            }
            // Finally, add the empire which the player is a member of, if any.
            var playerData = SpacetimeService.conn.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
            if (playerData != null)
            {
                availableEntities.Add(playerData.EmpireEntityId);
            }

            // First find out what permissions apply to the entity
            var permission = FoundPermission(entityId, availableEntities);
            if (permission.HasValue)
            {
                if (permission.Value == Permission.OverrideNoAccess)
                {
                    return Permission.OverrideNoAccess;
                }
            }

            // Next find out what permissions apply to the interior
            var dimensionDescription = SpacetimeService.conn.Db.DimensionDescriptionState.DimensionId.Find(Player.Local.FloatCoordinates.Dimension);
            if (dimensionDescription != null)
            {
                var p = FoundPermission(dimensionDescription.EntityId, availableEntities);
                if (p.HasValue)
                {
                    if (p.Value == Permission.OverrideNoAccess)
                    {
                        return Permission.OverrideNoAccess;
                    }
                    if (!permission.HasValue)
                    {
                        permission = p;
                    }
                }
            }

            // Next find out what permissions apply to the claim
            if (claimEntityId != 0)
            {
                var p = FoundPermission(claimEntityId, availableEntities);
                if (p.HasValue)
                {
                    if (p.Value == Permission.OverrideNoAccess)
                    {
                        return Permission.OverrideNoAccess;
                    }
                    if (!permission.HasValue)
                    {
                        permission = p;
                    }
                }
            }
            return permission;
        }
    }
}