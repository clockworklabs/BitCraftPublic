namespace BitCraft.Spacetime
{
    public partial class PlaceableState
    {
        public static PlaceableState Get(ulong entityId) => SpacetimeService.conn.Db.PlaceableState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out PlaceableState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static PlaceableState GetAtLocation(SmallHexTile coordinates)
        {
            TryGetAtLocation(coordinates, out var result);
            return result;
        }

        public static bool TryGetAtLocation(SmallHexTile coordinates, out PlaceableState result)
        {
            PlaceableState firstVisible = null;
            foreach (var entityId in LocationState.EntityIdsOnTile(coordinates))
            {
                if (!TryGet(entityId, out var placeable) || !IsVisibleToLocalPlayer(placeable))
                {
                    continue;
                }

                if (placeable.OwnerEntityId == Player.LocalEntityId)
                {
                    result = placeable;
                    return true;
                }

                firstVisible ??= placeable;
            }

            result = firstVisible;
            return result != null;
        }

        public static bool IsVisibleToLocalPlayer(PlaceableState placeable)
        {
            var desc = placeable?.Description;
            return placeable != null && desc != null &&
                   (placeable.OwnerEntityId == Player.LocalEntityId || desc.VisibleToOthers);
        }

        public PlaceableDesc Description => SpacetimeService.conn.Db.PlaceableDesc.Id.Find(PlaceableId);

        public HexDirection Direction => DirectionIndex > 0 ? (HexDirection)DirectionIndex : HexDirection.Ne;
    }
}