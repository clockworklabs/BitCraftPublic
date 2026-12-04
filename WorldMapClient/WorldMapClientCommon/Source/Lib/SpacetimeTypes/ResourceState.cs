using WorldMapClient.Source.Lib.Utils;

namespace BitCraft.Spacetime
{
    public partial class ResourceState
    {
        public ResourceDesc Resource => SpacetimeService.Connections.Values
                                                        .Select(a => a?.Db.ResourceDesc.Id.Find(ResourceId))
                                                        .FirstOrDefault(a => a != null);

        public static SmallHexTile? GetLocation(ulong entityId)
        {
            return LocationState.TryGet(entityId, out var locationState) ? locationState?.SmallHexTileCoordinates : null;
        }

        public static bool TryGetResource(ulong entityId, out ResourceState resourceState)
        {
            foreach (var conn in SpacetimeService.Connections.Values)
            {
                var rs = conn.Db.ResourceState.EntityId.Find(entityId);
                if (rs == null) continue;
                resourceState = rs;
                
                // Logger.Info($"Found resource {entityId}");
                return true;
            }

            resourceState = null;
            return false;
        }
    }
}



