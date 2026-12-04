namespace BitCraft.Spacetime
{
    public partial class BuildingFunction
    {
        public bool HasInventory()
        {
            return CargoSlots > 0 || RefiningSlots > 0 || StorageSlots > 0 || RefiningCargoSlots > 0;
        }
    }
}
