namespace BitCraft.Spacetime
{
    public partial class ParametersDesc
    {
        public static ParametersDesc Values { get { return SpacetimeRegionService.Conn.Db.ParametersDesc.Version.Find(0); } }
    }
}

