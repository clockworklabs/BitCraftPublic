namespace BitCraft.Spacetime
{
    public partial class ParametersDesc
    {
        public static ParametersDesc Values { get { return SpacetimeService.conn.Db.ParametersDesc.Version.Find(0); } }
    }
}