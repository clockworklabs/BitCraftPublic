namespace BitCraft.Spacetime
{
    public partial class LocationState
    {
        public static LocationState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.LocationState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out LocationState result)
        {
            result = Get(EntityId);
            return result != null;
        }

        public HexCoordinates Coordinates
        {
            get => HexCoordinates.FromOffsetCoordinates(X, Z, Dimension);
            set
            {
                var coordinates = value.ToOffsetCoordinates();
                X = coordinates.X;
                Z = coordinates.Z;
                Dimension = coordinates.Dimension;
            }
        }

        public SmallHexTile SmallHexTileCoordinates
        {
            get => (SmallHexTile)Coordinates;
            set { Coordinates = value.Coordinates; }
        }
    }
}