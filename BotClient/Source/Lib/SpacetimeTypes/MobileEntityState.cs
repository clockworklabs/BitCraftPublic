namespace BitCraft.Spacetime
{
    public partial class MobileEntityState
    {
        public FloatHexTile Location => new FloatHexTile(LocationX, LocationZ, Dimension);
        public FloatHexTile Destination => new FloatHexTile(DestinationX, DestinationZ, Dimension);
    }
}