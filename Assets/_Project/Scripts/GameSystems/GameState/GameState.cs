using BitCraft.Spacetime;
using BitCraft;

internal static class GameState
{
    public static SmallHexTile Coordinates(ulong entityId)
    {
        LocationState.TryGet(entityId, out LocationState loc);
        return loc?.SmallHexTileCoordinates ?? default;
    }

    public static FloatHexTile CoordinatesFloat(ulong entityId)
    {
        MobileEntityState.TryGet(entityId, out var loc);
        return loc?.Location ?? default;
    }
}