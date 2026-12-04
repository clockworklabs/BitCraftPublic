namespace BitCraft.Spacetime
{

    public partial class BuildingState
    {
        public BuildingDesc Description =>
            SpacetimeService.Connections.Values
                            .Select(a => a?.Db.BuildingDesc.Id.Find(BuildingDescriptionId))
                            .FirstOrDefault(a => a != null);

        public HexDirection Direction => DirectionIndex > 0 ? (HexDirection)DirectionIndex : HexDirection.Ne;
    }
}