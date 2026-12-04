namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource
{
    public struct X_ClumpResource
    {
        public int ResourceId;
        public int ClumpFootprintStartIndex;

        public X_ClumpResource(int resourceId, int clumpFootprintStartIndex)
        {
            ResourceId = resourceId;
            ClumpFootprintStartIndex = clumpFootprintStartIndex;
        }
    }
}